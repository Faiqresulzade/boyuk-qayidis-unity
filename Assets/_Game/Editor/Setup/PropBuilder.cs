// T3.5 — the old maps' props rebuilt from data/export/maps/<id>/props.json (tools/export/props.js): every piece the old
// builder made except houses (HouseBuilder) and house interiors, at its exact old place and shape, in PBR materials picked
// by batch / colour / kind (Poly Haven CC0 textures, world-space UVs); sandbags as real bag meshes in hessian; real models
// where we have them (Poly Haven CC0: crates, concrete barriers, barrels, jerry cans, tyres, rocks). Collision stays the old
// boxes: invisible BoxColliders grouped by surface (stone / wood / dirt / metal) for impacts and footsteps later.
// Meshes are merged per material and per 64 m chunk (culling), saved as one asset per map.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BQ.EditorTools
{
    public static class PropBuilder
    {
        public const string MatDir = "Assets/_Game/Art/Materials/Props";
        const float Chunk = 64f;

        static Vector3 U(double x, double y, double z) => new Vector3((float)x, (float)y, (float)-z);
        static float F(JToken t, float d = 0) => t == null || t.Type == JTokenType.Null ? d : (float)t;

        // ------------------------------------------------------------------ transform of one old batch add
        // world = T + R · (S ∘ local), R = three.js Euler 'XYZ' (Rx·Ry·Rz), in old coordinates; Unity = (x, y, −z)
        struct Xf
        {
            public Vector3 T, S; public Matrix4x4 R;

            public static Xf Of(JObject r)
            {
                float x = F(r["rx"]), y = F(r["ry"]), z = F(r["rz"]);
                float a = Mathf.Cos(x), b = Mathf.Sin(x), c = Mathf.Cos(y), d = Mathf.Sin(y), e = Mathf.Cos(z), f = Mathf.Sin(z);
                float ae = a * e, af = a * f, be = b * e, bf = b * f;
                var m = Matrix4x4.identity;
                m.m00 = c * e; m.m01 = -c * f; m.m02 = d;
                m.m10 = af + be * d; m.m11 = ae - bf * d; m.m12 = -b * c;
                m.m20 = bf - ae * d; m.m21 = be + af * d; m.m22 = a * c;
                return new Xf { T = new Vector3(F(r["x"]), F(r["y"]), F(r["z"])), S = new Vector3(F(r["sx"], 1), F(r["sy"], 1), F(r["sz"], 1)), R = m };
            }

            public Vector3 Old(Vector3 l) => T + R.MultiplyVector(Vector3.Scale(S, l));
            public Vector3 P(Vector3 l) { var o = Old(l); return new Vector3(o.x, o.y, -o.z); }
            public Vector3 N(Vector3 l)
            {
                var n = R.MultiplyVector(new Vector3(l.x / Nz(S.x), l.y / Nz(S.y), l.z / Nz(S.z)));
                return new Vector3(n.x, n.y, -n.z).normalized;
            }
            static float Nz(float v) => Mathf.Abs(v) < 1e-5f ? 1e-5f : v;
            public float MeanScale => (Mathf.Abs(S.x) + Mathf.Abs(S.y) + Mathf.Abs(S.z)) / 3f;
        }

        // ------------------------------------------------------------------ materials
        sealed class Spec { public string Tex; public Color Col; public float Smooth = 0.2f, Metal, Tile = 2.5f, TintK = 0.55f; }

        static Color Hex(string s) => ColorUtility.TryParseHtmlString(s ?? "", out var c) ? c : new Color(0.6f, 0.6f, 0.6f);

        static Spec SpecFor(string b, string k, string g, Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            float l = (Mathf.Max(c.r, c.g, c.b) + Mathf.Min(c.r, c.g, c.b)) / 2f;
            switch (b)
            {
                // the old bags: Lambert, vertex colour × a dark seam texture × a .3 vertical gradient → ~.72 of the colour
                case "bag": return new Spec { Tex = "hessian_230", Col = c * 0.72f, Tile = 0.45f, TintK = 1f };
                case "brick": return new Spec { Tex = "red_brick_03", Col = Color.white, Tile = 1.6f, TintK = 0f };
                case "facade": case "plasterD":
                    return new Spec { Tex = k == "ruin" ? "castle_brick_broken_06" : "damaged_plaster", Col = c, Tile = 3f, TintK = 0.8f };
                case "roof":
                    if (g == "BoxGeometry") return new Spec { Tex = "rusty_corrugated_iron", Col = c, Tile = 2f, TintK = 0.4f };
                    if (g == "ConeGeometry" || g == "SphereGeometry") return new Spec { Col = c, Smooth = 0.45f, Metal = 0.55f };
                    return new Spec { Tex = "worn_corrugated_iron", Col = c, Tile = 2f, TintK = 0.6f };
                case "stone":
                    string t = k == "ruin" ? "rough_block_wall" : k == "lowWall" ? "stone_brick_wall_001"
                        : l >= 0.8f ? "white_sandstone_bricks" : l >= 0.62f ? "large_sandstone_blocks_01" : "stone_brick_wall_001";
                    return new Spec { Tex = t, Col = c, Tile = 2.5f, TintK = k == "lowWall" ? 1f : 0.85f };
            }
            // plain / soft: flat-coloured pieces in the old game — read the colour
            if (v < 0.13f && s < 0.4f) return new Spec { Col = c, Smooth = 0.25f };                                     // rubber, black
            if (h > 0.09f && h < 0.17f && s > 0.45f && v > 0.5f) return new Spec { Col = c, Smooth = 0.65f, Metal = 0.9f }; // gold finials
            if ((h < 0.04f || h > 0.96f) && s > 0.5f || s < 0.15f && v > 0.82f) return new Spec { Col = c, Smooth = 0.45f }; // paint
            if (k == "car" || k == "truck" || k == "z7") return new Spec { Col = c, Smooth = 0.38f, Metal = 0.2f };          // painted bodies, as the old flat colours
            // landmarks and other buildings: grey pieces are masonry, not metal
            if (Building(k) && s < 0.14f) return new Spec { Tex = v >= 0.45f ? "white_sandstone_bricks" : "stone_brick_wall_001", Col = c, Tile = 2.5f, TintK = 0.85f };
            if (h > 0.04f && h < 0.15f && s >= 0.16f && v <= 0.6f) return new Spec { Tex = "weathered_brown_planks", Col = c, Tile = 1.6f, TintK = 0.6f };
            if (s < 0.12f) return v >= 0.3f ? new Spec { Tex = "cracked_concrete_wall", Col = c, Tile = 3f }
                                            : new Spec { Tex = "rusty_metal_02", Col = c, Tile = 2f, TintK = 0.75f };
            return new Spec { Col = c, Smooth = 0.25f };
        }

        static bool Building(string k) => k == "map" || k == "minaret" || k == "mausoleum" || k == "mosqueHall" || k == "caravanserai" ||
                                          k == "fortRuin" || k == "bridge" || k == "ruin" || k == "block" || k == "townGrid";

        static readonly Dictionary<string, Color> AvgCache = new Dictionary<string, Color>();
        static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

        /// <summary>Average albedo (sRGB) of a material's base map, read from the image file.</summary>
        static Color Avg(Material m)
        {
            var tex = m.GetTexture("_BaseMap"); string p = tex != null ? AssetDatabase.GetAssetPath(tex) : null;
            if (string.IsNullOrEmpty(p) || !File.Exists(p)) return new Color(0.5f, 0.5f, 0.5f);
            if (AvgCache.TryGetValue(p, out var c)) return c;
            var t = new Texture2D(2, 2);
            Color acc = Color.black;
            if (t.LoadImage(File.ReadAllBytes(p)))
            {
                int n = 0, st = Math.Max(1, t.width / 64);
                for (int y = 0; y < t.height; y += st) for (int x = 0; x < t.width; x += st) { acc += t.GetPixel(x, y); n++; }
                acc /= Math.Max(1, n);
            }
            UnityEngine.Object.DestroyImmediate(t);
            return AvgCache[p] = acc.maxColorComponent > 0.01f ? acc : new Color(0.5f, 0.5f, 0.5f);
        }

        static float Q(float v, float step = 1f / 16f) => Mathf.Round(v / step) * step;

        /// <summary>Material key + material for a spec: textured (Poly Haven, tinted toward the old colour) or plain.</summary>
        static string Resolve(Spec sp, out Material mat, out float tile)
        {
            var baseMat = sp.Tex != null ? PolyHavenSetup.Mat(sp.Tex) : null;
            tile = sp.Tile;
            string key; Color col;
            if (baseMat != null)
            {
                var avg = Avg(baseMat);
                col = Color.white;
                for (int i = 0; i < 3; i++) col[i] = Q(Mathf.Clamp(Mathf.Lerp(1f, sp.Col[i] / Mathf.Max(0.04f, avg[i]), sp.TintK), 0.3f, 1.6f));
                key = $"{sp.Tex}__{ColorKey(col)}";
            }
            else
            {
                col = new Color(Q(sp.Col.r, 1f / 32f), Q(sp.Col.g, 1f / 32f), Q(sp.Col.b, 1f / 32f));
                key = $"plain__{ColorUtility.ToHtmlStringRGB(col)}_{Mathf.RoundToInt(sp.Smooth * 10)}{Mathf.RoundToInt(sp.Metal * 10)}";
                tile = 2f;
            }
            if (!MatCache.TryGetValue(key, out mat) || mat == null)
            {
                Directory.CreateDirectory(MatDir);
                string path = $"{MatDir}/{key}.mat";
                mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat, path);
                }
                else if (baseMat != null) mat.CopyPropertiesFromMaterial(baseMat);
                mat.SetColor("_BaseColor", col);
                if (baseMat == null) { mat.SetFloat("_Smoothness", sp.Smooth); mat.SetFloat("_Metallic", sp.Metal); }
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                MatCache[key] = mat;
            }
            return key;
        }

        static string ColorKey(Color c) => $"{Mathf.RoundToInt(c.r * 16):X2}{Mathf.RoundToInt(c.g * 16):X2}{Mathf.RoundToInt(c.b * 16):X2}";

        // ------------------------------------------------------------------ mesh accumulation per material per chunk
        sealed class Acc
        {
            public readonly Dictionary<(string, int, int), MeshAcc> M = new Dictionary<(string, int, int), MeshAcc>();
            public readonly Dictionary<string, Material> Mat = new Dictionary<string, Material>();
            public MeshAcc Get(string key, float tile, Vector3 at)
            {
                var k = (key, Mathf.FloorToInt(at.x / Chunk), Mathf.FloorToInt(at.z / Chunk));
                if (!M.TryGetValue(k, out var a)) M[k] = a = new MeshAcc(tile);
                return a;
            }
        }

        // ------------------------------------------------------------------ primitives (three.js conventions, old local space)
        static void Box(MeshAcc a, Xf x, float w, float h, float d)
        {
            Vector3 hx = new Vector3(w / 2, 0, 0), hy = new Vector3(0, h / 2, 0), hz = new Vector3(0, 0, d / 2);
            void Face(Vector3 n, Vector3 u, Vector3 v)
            {
                var o = n; // face centre offset == half extent along the normal
                a.Poly(new[] { x.P(o - u - v), x.P(o - u + v), x.P(o + u + v), x.P(o + u - v) }, x.N(n.normalized));
            }
            Face(hz, hx, hy); Face(-hz, hx, hy); Face(hx, hz, hy); Face(-hx, hz, hy); Face(hy, hx, hz); Face(-hy, hx, hz);
        }

        static void Cylinder(MeshAcc a, Xf x, float rt, float rb, float h, int seg, bool open, float th0, float thL)
        {
            float rmax = Mathf.Max(rt, rb) * x.MeanScale;
            int n = Mathf.Clamp(Mathf.RoundToInt(2 * Mathf.PI * rmax / 0.22f * thL / (2 * Mathf.PI)), Math.Max(3, seg), 48);
            float slope = (rb - rt) / Mathf.Max(1e-4f, h), ravg = (rt + rb) / 2 * x.MeanScale;
            var top = new Vector3[n + 1]; var bot = new Vector3[n + 1]; var nrm = new Vector3[n + 1]; var th = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                th[i] = th0 + (float)i / n * thL;
                float sn = Mathf.Sin(th[i]), cs = Mathf.Cos(th[i]);
                top[i] = new Vector3(rt * sn, h / 2, rt * cs); bot[i] = new Vector3(rb * sn, -h / 2, rb * cs);
                nrm[i] = x.N(new Vector3(sn, slope, cs).normalized);
            }
            float vy = h * Mathf.Abs(x.S.y);
            for (int i = 0; i < n; i++)
            {
                Vector3 t0 = x.P(top[i]), t1 = x.P(top[i + 1]), b0 = x.P(bot[i]), b1 = x.P(bot[i + 1]);
                Vector2 ut0 = new Vector2(th[i] * ravg, vy), ut1 = new Vector2(th[i + 1] * ravg, vy), ub0 = new Vector2(th[i] * ravg, 0), ub1 = new Vector2(th[i + 1] * ravg, 0);
                if (rt > 1e-4f && rb > 1e-4f)
                {
                    a.Tri(t0, b0, t1, nrm[i], nrm[i], nrm[i + 1], ut0, ub0, ut1);
                    a.Tri(t1, b0, b1, nrm[i + 1], nrm[i], nrm[i + 1], ut1, ub0, ub1);
                }
                else if (rt <= 1e-4f) a.Tri(t0, b0, b1, nrm[i], nrm[i], nrm[i + 1], ut0, ub0, ub1);   // cone: apex on top
                else a.Tri(t0, b0, t1, nrm[i], nrm[i], nrm[i + 1], ut0, ub0, ut1);                      // apex below
            }
            if (open) return;
            void Cap(float r, float y, Vector3 nl)
            {
                if (r <= 1e-4f) return;
                var pts = new List<Vector3> { x.P(new Vector3(0, y, 0)) };
                for (int i = 0; i <= n; i++) pts.Add(x.P(new Vector3(r * Mathf.Sin(th[i]), y, r * Mathf.Cos(th[i]))));
                a.Poly(pts, x.N(nl));   // a fan from the centre; the ring's last point closes it
            }
            Cap(rt, h / 2, Vector3.up); Cap(rb, -h / 2, Vector3.down);
        }

        static void Sphere(MeshAcc a, Xf x, float r, int ws, int hs, float ph0, float phL, float th0, float thL)
        {
            float rr = r * x.MeanScale;
            int nw = Mathf.Clamp(Mathf.RoundToInt(2 * Mathf.PI * rr / 0.25f * phL / (2 * Mathf.PI)), Math.Max(6, ws), 48);
            int nh = Mathf.Clamp(Mathf.RoundToInt(Mathf.PI * rr / 0.25f * thL / Mathf.PI), Math.Max(4, hs), 32);
            var p = new Vector3[nw + 1, nh + 1]; var nr = new Vector3[nw + 1, nh + 1]; var uv = new Vector2[nw + 1, nh + 1];
            for (int j = 0; j <= nh; j++)
                for (int i = 0; i <= nw; i++)
                {
                    float u = (float)i / nw, v = (float)j / nh, phi = ph0 + u * phL, the = th0 + v * thL;
                    var l = new Vector3(-Mathf.Cos(phi) * Mathf.Sin(the), Mathf.Cos(the), Mathf.Sin(phi) * Mathf.Sin(the));
                    p[i, j] = x.P(l * r); nr[i, j] = x.N(l); uv[i, j] = new Vector2(u * phL * rr, (1 - v) * thL * rr);
                }
            for (int j = 0; j < nh; j++)
                for (int i = 0; i < nw; i++)
                {
                    if (j != 0 || th0 > 0) a.Tri(p[i, j], p[i, j + 1], p[i + 1, j], nr[i, j], nr[i, j + 1], nr[i + 1, j], uv[i, j], uv[i, j + 1], uv[i + 1, j]);
                    if (j != nh - 1 || th0 + thL < Mathf.PI - 1e-3f) a.Tri(p[i + 1, j], p[i, j + 1], p[i + 1, j + 1], nr[i + 1, j], nr[i, j + 1], nr[i + 1, j + 1], uv[i + 1, j], uv[i, j + 1], uv[i + 1, j + 1]);
                }
        }

        static void Torus(MeshAcc a, Xf x, float R, float tube, int rs, int ts, float arc)
        {
            int nr = Math.Max(rs, 10), nt = Mathf.Clamp(Mathf.RoundToInt(arc * R * x.MeanScale / 0.3f), Math.Max(ts, 8), 64);
            var p = new Vector3[nt + 1, nr + 1]; var n = new Vector3[nt + 1, nr + 1]; var uv = new Vector2[nt + 1, nr + 1];
            for (int j = 0; j <= nr; j++)
                for (int i = 0; i <= nt; i++)
                {
                    float u = (float)i / nt * arc, v = (float)j / nr * Mathf.PI * 2;
                    var l = new Vector3((R + tube * Mathf.Cos(v)) * Mathf.Cos(u), (R + tube * Mathf.Cos(v)) * Mathf.Sin(u), tube * Mathf.Sin(v));
                    var c = new Vector3(R * Mathf.Cos(u), R * Mathf.Sin(u), 0);
                    p[i, j] = x.P(l); n[i, j] = x.N((l - c).normalized); uv[i, j] = new Vector2(u * R * x.MeanScale, v * tube * x.MeanScale);
                }
            for (int j = 0; j < nr; j++)
                for (int i = 0; i < nt; i++)
                {
                    a.Tri(p[i, j], p[i + 1, j], p[i, j + 1], n[i, j], n[i + 1, j], n[i, j + 1], uv[i, j], uv[i + 1, j], uv[i, j + 1]);
                    a.Tri(p[i + 1, j], p[i + 1, j + 1], p[i, j + 1], n[i + 1, j], n[i + 1, j + 1], n[i, j + 1], uv[i + 1, j], uv[i + 1, j + 1], uv[i, j + 1]);
                }
        }

        /// <summary>Exact old geometry (local positions, optional index): flat triangles, outward normal from the old winding.</summary>
        static void Raw(MeshAcc a, Xf x, JArray v, JArray ix)
        {
            int nv = v.Count / 3;
            Vector3 L(int i) => new Vector3((float)v[i * 3], (float)v[i * 3 + 1], (float)v[i * 3 + 2]);
            int nt = ix != null ? ix.Count / 3 : nv / 3;
            for (int t = 0; t < nt; t++)
            {
                int i0 = ix != null ? (int)ix[t * 3] : t * 3, i1 = ix != null ? (int)ix[t * 3 + 1] : t * 3 + 1, i2 = ix != null ? (int)ix[t * 3 + 2] : t * 3 + 2;
                Vector3 A = x.Old(L(i0)), B = x.Old(L(i1)), C = x.Old(L(i2));
                var no = Vector3.Cross(B - A, C - A);                     // three.js: counter-clockwise = front (right-handed)
                if (no.sqrMagnitude < 1e-12f) continue;
                no.Normalize();
                a.Poly(new[] { new Vector3(A.x, A.y, -A.z), new Vector3(B.x, B.y, -B.z), new Vector3(C.x, C.y, -C.z) }, new Vector3(no.x, no.y, -no.z));
            }
        }

        // ------------------------------------------------------------------ sandbag: the old pillow shape (__bagGeo), finer
        static Mesh bagMesh;
        static Mesh BagMesh()
        {
            if (bagMesh != null) return bagMesh;
            int W = 16, H = 10;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int j = 0; j <= H; j++)
                for (int i = 0; i <= W; i++)
                {
                    float u = (float)i / W, w = (float)j / H, phi = u * Mathf.PI * 2, the = w * Mathf.PI;
                    float a = -Mathf.Cos(phi) * Mathf.Sin(the), o = Mathf.Cos(the), l = Mathf.Sin(phi) * Mathf.Sin(the);
                    float Sp(float q, float e) => Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), e);
                    float c = Sp(a, .42f), hh = Sp(l, .5f), d = o < 0 ? Sp(o, .3f) : Sp(o, .62f), f = Mathf.Pow(Mathf.Abs(c), 5);
                    float wob = 1 + .035f * Mathf.Sin(a * 9 + l * 7) * Mathf.Max(0, 1 - Mathf.Abs(o));
                    v.Add(new Vector3(c * .5f, d * .5f * (1 - .32f * f) * wob - (o < 0 ? 0 : .02f * f), hh * .5f * (1 - .22f * f)));
                    uv.Add(new Vector2(u, 1 - w));
                }
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int a0 = j * (W + 1) + i, a1 = a0 + 1, b0 = a0 + W + 1, b1 = b0 + 1;
                    if (j != 0) tri.AddRange(new[] { a0, b0, a1 });
                    if (j != H - 1) tri.AddRange(new[] { a1, b0, b1 });
                }
            bagMesh = new Mesh();
            bagMesh.SetVertices(v); bagMesh.SetUVs(0, uv); bagMesh.SetTriangles(tri, 0);
            bagMesh.RecalculateNormals();   // smooth over the deformed shape (seams stay soft enough at bag scale)
            return bagMesh;
        }

        static void Bag(MeshAcc a, Xf x)
        {
            var m = BagMesh(); var v = m.vertices; var n = m.normals; var uv = m.uv; var t = m.triangles;
            // hessian at its real weave size: around the bag (perimeter, whole repeats so the seam meets) × over it
            float per = Mathf.PI * (Mathf.Abs(x.S.x) + Mathf.Abs(x.S.z)) / 2f, over = Mathf.Abs(x.S.y) * 1.7f;
            float ru = Mathf.Max(1, Mathf.Round(per / a.Tile)) * a.Tile;
            var P = v.Select(x.P).ToArray(); var N = n.Select(x.N).ToArray();
            var UVm = uv.Select(q => new Vector2(q.x * ru, q.y * over)).ToArray();
            for (int i = 0; i < t.Length; i += 3)
                a.Tri(P[t[i]], P[t[i + 1]], P[t[i + 2]], N[t[i]], N[t[i + 1]], N[t[i + 2]], UVm[t[i]], UVm[t[i + 1]], UVm[t[i + 2]]);
        }

        // ------------------------------------------------------------------ models (Poly Haven CC0)
        static readonly Dictionary<string, string> MdlModel = new Dictionary<string, string>
        {
            { "barrel", "Barrel_01" }, { "barrel2", "barrel_03" }, { "jerry", "metal_jerrycan_green" }, { "crate", "old_military_crate" },
            { "tyre", "old_tyre" }, { "barrier", "concrete_road_barrier" }
        };
        static readonly string[] Rocks = { "rock_07", "rock_09", "boulder_01", "stone_01" };

        /// <summary>Place a model so its mesh bounds sit on (x, ground, z) with size ≈ want (axes in Unity space after yaw).</summary>
        static GameObject Place(GameObject pf, Transform parent, Vector3 baseCentre, float yawDeg, Vector3 want, bool uniform, bool centreY = false)
        {
            var b = MapImporter.PrefabBounds(pf);
            if (b.size.sqrMagnitude < 1e-6f) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, parent);
            Vector3 sc;
            if (uniform)
            {
                float k = want.y > 0 ? want.y / Mathf.Max(1e-3f, b.size.y) : Mathf.Max(want.x, want.z) / Mathf.Max(1e-3f, Mathf.Max(b.size.x, b.size.z));
                sc = Vector3.one * k;
            }
            else sc = new Vector3(want.x / Mathf.Max(1e-3f, b.size.x), want.y / Mathf.Max(1e-3f, b.size.y), want.z / Mathf.Max(1e-3f, b.size.z));
            var rot = Quaternion.Euler(0, yawDeg, 0);
            go.transform.localScale = sc; go.transform.rotation = rot;
            var anchor = new Vector3(b.center.x, centreY ? b.center.y : b.min.y, b.center.z);
            go.transform.position = baseCentre - rot * Vector3.Scale(sc, anchor);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static uint Hash(float x, float z) { unchecked { uint h = (uint)Mathf.RoundToInt(x * 37) * 73856093u ^ (uint)Mathf.RoundToInt(z * 41) * 19349663u; h ^= h >> 13; h *= 0x5bd1e995; return h ^ (h >> 15); } }

        // ------------------------------------------------------------------ water (rivers, ponds): opaque, glossy, the old colour
        static void Water(Transform parent, JObject r)
        {
            float x0 = F(r["x"]), z0 = F(r["z"]), x1 = F(r["x1"]), z1 = F(r["z1"]), y = F(r["y"]);
            string path = $"{MatDir}/Water.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { Directory.CreateDirectory(MatDir); mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
            var c = Hex((string)r["col"]);
            mat.SetColor("_BaseColor", new Color(c.r * 0.55f, c.g * 0.62f, c.b * 0.66f)); mat.SetFloat("_Smoothness", 0.93f); mat.SetFloat("_Metallic", 0.05f);
            EditorUtility.SetDirty(mat);
            var go = new GameObject("Water");
            go.transform.SetParent(parent, false);
            var m = new Mesh { name = "Water" };
            m.SetVertices(new[] { U(x0, y, z0), U(x1, y, z0), U(x1, y, z1), U(x0, y, z1) });
            m.SetUVs(0, new[] { new Vector2(x0, z0) / 8f, new Vector2(x1, z0) / 8f, new Vector2(x1, z1) / 8f, new Vector2(x0, z1) / 8f });
            m.SetNormals(Enumerable.Repeat(Vector3.up, 4).ToList());
            var up = Vector3.Cross(U(x1, y, z0) - U(x0, y, z0), U(x0, y, z1) - U(x0, y, z0)).y > 0;
            m.SetTriangles(up ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 }, 0);
            m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            pendingMeshes.Add(m);
        }
        static readonly List<Mesh> pendingMeshes = new List<Mesh>();

        // ------------------------------------------------------------------ build
        static readonly HashSet<string> MissionKinds = new HashSet<string> { "buildStaging", "showCrate", "build" };

        /// <summary>Builds props + colliders for a map. Returns false when the map has no props.json (old box path stays).</summary>
        public static bool Build(string id, string src, JObject world, Terrain terrain, Transform root, string meshAssetPath)
        {
            string pj = Path.Combine(src, "props.json");
            if (!File.Exists(pj)) { Debug.LogWarning($"[BQ] {id}: props.json yoxdur (tools/export/props.js) — köhnə qutular göstərilir"); return false; }
            var t0 = DateTime.Now;
            var P = JObject.Parse(File.ReadAllText(pj));
            var boxes = (JArray)world["boxes"]; var pboxes = (JArray)P["boxes"]; var props = (JArray)P["props"];
            if (pboxes.Count != boxes.Count) { Debug.LogWarning($"[BQ] {id}: props.json qutu sayı uyğun deyil ({pboxes.Count} ≠ {boxes.Count}) — yenidən export et"); return false; }
            var mdlSizes = (JObject)P["mdl"] ?? new JObject();
            var acc = new Acc();
            var propsGo = new GameObject("Props"); propsGo.transform.SetParent(root, false);
            var modelsGo = new GameObject("Models"); modelsGo.transform.SetParent(propsGo.transform, false);
            float Ground(float x, float z) => terrain.SampleHeight(U(x, 0, z)) + terrain.transform.position.y;
            var crate = PolyHavenSetup.Model("old_military_crate"); var barrier = PolyHavenSetup.Model("concrete_road_barrier");
            var rocks = Rocks.Select(PolyHavenSetup.Model).Where(m => m != null).ToList();
            var skipKinds = new HashSet<string>();                                 // houses: HouseBuilder, except below
            if (crate != null) skipKinds.Add("crate");                             // crates / concrete blocks: real models below
            if (barrier != null) skipKinds.Add("concrete");
            int nPieces = 0, nBags = 0, nModels = 0, nRaw = 0, nWater = 0;
            var counts = new Dictionary<string, int>();

            // ---- pieces
            foreach (JObject r in props)
            {
                string b = (string)r["b"], k = (string)r["k"], g = (string)r["g"];
                if (b == "water") { Water(propsGo.transform, r); nWater++; continue; }
                if (b == "inner" || skipKinds.Contains(k) || MissionKinds.Contains(k)) continue;
                // houses are HouseBuilder's; from the old house builder only the stone socles (the foundation below the ground
                // floor on slopes), door steps and the brick chimneys are taken — trims and frames would double HouseBuilder's
                if (k == "house" && b != "stone" && b != "brick") continue;
                var x = Xf.Of(r);
                if (b == "mdl")
                {
                    string m = (string)r["m"];
                    var pf = MdlModel.TryGetValue(m ?? "", out var mid) ? PolyHavenSetup.Model(mid) : null;
                    var sz = mdlSizes[m ?? ""]?["sz"] as JArray;
                    if (pf == null || sz == null) continue;
                    var want = new Vector3((float)sz[0], (float)sz[1], (float)sz[2]) * Mathf.Abs(x.S.x);
                    var mb = MapImporter.PrefabBounds(pf);
                    float yaw = -F(r["ry"]) * Mathf.Rad2Deg + ((want.x > want.z * 1.3f) != (mb.size.x > mb.size.z * 1.3f) && Mathf.Abs(want.x - want.z) > 0.2f ? 90f : 0f);
                    var pos = U(x.T.x, x.T.y, x.T.z);
                    if (Place(pf, modelsGo.transform, pos, yaw, want, uniform: true) != null) nModels++;
                    continue;
                }
                var col = Hex((string)r["col"]);
                var spec = SpecFor(b, k, g, col);
                string key = Resolve(spec, out var mat, out float tile);
                acc.Mat[key] = mat;
                var centre = x.P(Vector3.zero);
                var a = acc.Get(key, tile, centre);
                var p = r["p"] as JObject;
                var v = r["v"] as JArray;
                counts[k] = counts.TryGetValue(k, out var cn) ? cn + 1 : 1;
                if (b == "bag") { Bag(a, x); nBags++; continue; }
                if (v != null) { Raw(a, x, v, r["ix"] as JArray); nRaw++; nPieces++; continue; }
                switch (g)
                {
                    case "BoxGeometry": Box(a, x, F(p["width"], 1), F(p["height"], 1), F(p["depth"], 1)); break;
                    case "CylinderGeometry":
                        Cylinder(a, x, F(p["radiusTop"], 1), F(p["radiusBottom"], 1), F(p["height"], 1), (int)F(p["radialSegments"], 8),
                            p["openEnded"] != null && (bool)p["openEnded"], F(p["thetaStart"]), F(p["thetaLength"], Mathf.PI * 2)); break;
                    case "ConeGeometry":
                        Cylinder(a, x, 0, F(p["radius"], 1), F(p["height"], 1), (int)F(p["radialSegments"], 8),
                            p["openEnded"] != null && (bool)p["openEnded"], F(p["thetaStart"]), F(p["thetaLength"], Mathf.PI * 2)); break;
                    case "SphereGeometry":
                        Sphere(a, x, F(p["radius"], 1), (int)F(p["widthSegments"], 16), (int)F(p["heightSegments"], 12), F(p["phiStart"]),
                            F(p["phiLength"], Mathf.PI * 2), F(p["thetaStart"]), F(p["thetaLength"], Mathf.PI)); break;
                    case "TorusGeometry":
                        Torus(a, x, F(p["radius"], 1), F(p["tube"], 0.4f), (int)F(p["radialSegments"], 12), (int)F(p["tubularSegments"], 48), F(p["arc"], Mathf.PI * 2)); break;
                    default:
                        // unknown generator without vertices: its local bounding box
                        if (r["bb"] is JArray bb && bb.Count == 2)
                        {
                            var lo = new Vector3((float)bb[0][0], (float)bb[0][1], (float)bb[0][2]); var hi = new Vector3((float)bb[1][0], (float)bb[1][1], (float)bb[1][2]);
                            var xc = x; xc.T = x.Old((lo + hi) / 2); var s = hi - lo;
                            Box(a, xc, s.x, s.y, s.z);
                        }
                        break;
                }
                nPieces++;
            }

            // ---- boxes: invisible colliders by surface; rocks, crates and concrete barriers get their models
            var colGo = new Dictionary<string, GameObject>();
            GameObject ColFor(string mat)
            {
                if (colGo.TryGetValue(mat, out var go)) return go;
                go = new GameObject("Colliders_" + mat); go.transform.SetParent(root, false);
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                return colGo[mat] = go;
            }
            int nCol = 0, nRocks = 0; string rockKey = null; Material rockMat = null;
            var staging = new List<(JObject, string)>();
            for (int i = 0; i < boxes.Count; i++)
            {
                var b = (JObject)boxes[i]; var pb = (JObject)pboxes[i];
                if (b["house"] != null && b["house"].Type != JTokenType.Null) continue;
                string kind = (string)pb["k"];
                if (MissionKinds.Contains(kind)) { staging.Add((b, kind)); continue; }
                var mn = (JArray)b["min"]; var mx = (JArray)b["max"];
                Vector3 lo = U((double)mn[0], (double)mn[1], (double)mn[2]), hi = U((double)mx[0], (double)mx[1], (double)mx[2]);
                var c = (lo + hi) / 2; var size = new Vector3(Mathf.Abs(hi.x - lo.x), Mathf.Abs(hi.y - lo.y), Mathf.Abs(hi.z - lo.z));
                if (size.x < 0.01f || size.y < 0.01f || size.z < 0.01f) continue;
                bool solid = b["solid"] == null || (bool)b["solid"];
                if (solid)
                {
                    var bc = ColFor((string)b["mat"] ?? "stone").AddComponent<BoxCollider>();
                    bc.center = c; bc.size = size; nCol++;
                }
                float gy = Ground(c.x, -c.z);
                if (pb["ray"] is JObject fr && rocks.Count == 0)
                {
                    // no rock models fetched: a rough stone ellipsoid like the old one
                    var sp = new Spec { Tex = "gray_rocks", Col = new Color(0.54f, 0.54f, 0.52f), Tile = 2f };
                    string key = Resolve(sp, out var rm, out float rt); acc.Mat[key] = rm;
                    var xr = Xf.Of(new JObject { ["x"] = fr["x"], ["y"] = fr["y"], ["z"] = fr["z"], ["ry"] = (Hash((float)fr["x"], (float)fr["z"]) % 628) / 100f,
                        ["sx"] = (float)fr["rx"] / .92f, ["sy"] = (float)fr["ry"] / .85f, ["sz"] = (float)fr["rz"] / .92f });
                    Sphere(acc.Get(key, rt, xr.P(Vector3.zero)), xr, 1f, 7, 5, 0, Mathf.PI * 2, 0, Mathf.PI);
                    nRocks++;
                }
                else if (pb["ray"] is JObject ray)
                {
                    // rock: the ellipsoid the old game drew (radii = ray / .92, .85), half buried as before
                    var h = Hash((float)ray["x"], (float)ray["z"]);
                    var pf = rocks[(int)(h % (uint)rocks.Count)];
                    var want = new Vector3((float)ray["rx"] / .92f, (float)ray["ry"] / .85f, (float)ray["rz"] / .92f) * 2f;
                    var rg = Place(pf, modelsGo.transform, U((double)ray["x"], (double)ray["y"], (double)ray["z"]), h % 360, new Vector3(want.x, want.y, want.z), uniform: false, centreY: true);
                    if (rg != null)
                    {
                        nRocks++;
                        // the old rocks were grey (#857d72 ± a little): the scanned rocks' own (reddish) albedo gives way to
                        // grey rock tinted to that colour
                        if (rockKey == null) rockKey = Resolve(new Spec { Tex = "gray_rocks", Col = Hex("#857d72"), Tile = 1f, TintK = 1f }, out rockMat, out _);
                        if (rockMat != null) foreach (var r in rg.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => rockMat).ToArray();
                    }
                }
                else if (kind == "crate" && crate != null)
                {
                    float s = Mathf.Min(size.x, size.z);
                    var cb = MapImporter.PrefabBounds(crate);
                    float yaw = (cb.size.x >= cb.size.z) == (size.x >= size.z) ? 0 : 90;
                    if (Place(crate, modelsGo.transform, new Vector3(c.x, gy, c.z), yaw + (Hash(c.x, c.z) % 2) * 180, new Vector3(s, 0, s), uniform: true) != null) nModels++;
                }
                else if (kind == "concrete" && barrier != null)
                {
                    // the old block: 2.4 × 0.8 m, 1.1 m above the ground — the barrier's own long axis along the block's
                    var bb = MapImporter.PrefabBounds(barrier);
                    bool same = (bb.size.x >= bb.size.z) == (size.x >= size.z);
                    float hgt = Mathf.Max(0.3f, hi.y - gy);
                    var want = same ? new Vector3(size.x, hgt, size.z) : new Vector3(size.z, hgt, size.x);
                    if (Place(barrier, modelsGo.transform, new Vector3(c.x, gy, c.z), same ? 0 : 90, want, uniform: false) != null) nModels++;
                }
            }

            // ---- the main mission's start staging (sandbag posts, the supply crate): visuals + colliders in their own group,
            //      MapImporter moves it under Missions/Mission_main (mission objects, not the static map)
            if (staging.Count > 0)
            {
                var stGo = new GameObject("Staging"); stGo.transform.SetParent(root, false);
                var bagSpec = SpecFor("bag", "bagWall", null, new Color(0.576f, 0.498f, 0.365f));   // old #8c7c58 / #9a8962
                string bkey = Resolve(bagSpec, out var bmat, out float btile);
                var bagAcc = new MeshAcc(btile);
                foreach (var (b, kind) in staging)
                {
                    var mn = (JArray)b["min"]; var mx = (JArray)b["max"];
                    Vector3 lo = U((double)mn[0], (double)mn[1], (double)mn[2]), hi = U((double)mx[0], (double)mx[1], (double)mx[2]);
                    var c = (lo + hi) / 2; var size = new Vector3(Mathf.Abs(hi.x - lo.x), Mathf.Abs(hi.y - lo.y), Mathf.Abs(hi.z - lo.z));
                    var bc = stGo.AddComponent<BoxCollider>(); bc.center = c; bc.size = size;
                    float gy = Ground(c.x, -c.z);
                    if (kind == "showCrate" && crate != null)
                    {
                        Place(crate, stGo.transform, new Vector3(c.x, gy, c.z), size.x >= size.z ? 0 : 90, new Vector3(Mathf.Max(size.x, size.z), 0, 0), uniform: true);
                        continue;
                    }
                    // a sandbag post: two bags a row across the box, rows turned 90° in turn, up to the box top
                    float top = Mathf.Max(lo.y, hi.y), h = Mathf.Max(0.3f, top - gy);
                    int rows = Mathf.Clamp(Mathf.RoundToInt(h / 0.29f), 2, 6);
                    var hsh = Hash(c.x, c.z);
                    for (int row = 0; row < rows; row++)
                        for (int k2 = 0; k2 < 2; k2++)
                        {
                            bool along = (row & 1) == 0;
                            float off = (k2 - 0.5f) * Mathf.Min(size.x, size.z) * 0.5f, jit = ((hsh >> (row * 3 + k2)) & 7) / 7f - 0.5f;
                            var pos = new Vector3(c.x + (along ? 0 : off), gy + 0.15f + row * 0.27f, c.z + (along ? off : 0));
                            var xb = Xf.Of(new JObject { ["x"] = pos.x, ["y"] = pos.y, ["z"] = -pos.z, ["ry"] = (along ? 0f : Mathf.PI / 2) + jit * 0.12f,
                                ["sx"] = Mathf.Max(size.x, size.z) * 0.95f, ["sy"] = 0.31f, ["sz"] = Mathf.Min(size.x, size.z) * 0.5f });
                            Bag(bagAcc, xb);
                        }
                }
                if (!bagAcc.Empty)
                {
                    var bm = bagAcc.Build($"{id}_staging_bags"); pendingMeshes.Add(bm);
                    var g = new GameObject("Staging_bags"); g.transform.SetParent(stGo.transform, false);
                    g.AddComponent<MeshFilter>().sharedMesh = bm; g.AddComponent<MeshRenderer>().sharedMaterial = bmat;
                }
            }

            // ---- meshes → one asset, one renderer per material per chunk
            AssetDatabase.DeleteAsset(meshAssetPath);
            Mesh main = null; int nr = 0;
            foreach (var kv in acc.M.Where(q => !q.Value.Empty).OrderBy(q => q.Key.Item1))
            {
                var mesh = kv.Value.Build($"{id}_{kv.Key.Item1}_{kv.Key.Item2}_{kv.Key.Item3}");
                if (main == null) { main = mesh; AssetDatabase.CreateAsset(mesh, meshAssetPath); } else AssetDatabase.AddObjectToAsset(mesh, main);
                var go = new GameObject($"P_{kv.Key.Item1}_{kv.Key.Item2}_{kv.Key.Item3}");
                go.transform.SetParent(propsGo.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = acc.Mat[kv.Key.Item1];
                mr.shadowCastingMode = ShadowCastingMode.On;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                nr++;
            }
            foreach (var wm in pendingMeshes)
            {
                if (main == null) { main = wm; AssetDatabase.CreateAsset(wm, meshAssetPath); } else AssetDatabase.AddObjectToAsset(wm, main);
            }
            pendingMeshes.Clear();
            AssetDatabase.SaveAssets();
            Debug.Log($"[BQ] {id} propları: {nPieces} parça ({nRaw} dəqiq geometriya), {nBags} kisə, {nModels} model, {nRocks} qaya, {nWater} su, {nCol} kollayder, " +
                      $"{acc.Mat.Count} material, {nr} renderer — {string.Join(" ", counts.OrderByDescending(q => q.Value).Select(q => q.Key + ":" + q.Value))} — {(DateTime.Now - t0).TotalSeconds:0.0} s");
            return true;
        }
    }
}
