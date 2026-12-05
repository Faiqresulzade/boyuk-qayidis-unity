// T3.3 — the ground as the old game painted it: tools/export/ground.js samples the old terrain colour function (palette
// grass, the map's paint(): streets, roads, paths, banks, craters; rock on slopes) on a 1 m grid; here it becomes four
// Poly Haven terrain layers: grass · dirt (paths, craters, banks) · road (grey streets and roads) · rock (old rock slope
// weight + steep faces). Without the export the blockout rule stays (grass, rock by steepness).
// Grass on top (T3.4): a generated grass-clump texture on a crossed-quad mesh, as terrain detail (GPU instanced), where
// the grass layer is, away from houses, walls, props and water; patchy by noise like real meadows.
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
    public static class GroundPainter
    {
        // road = paved (the old grey streets and squares), dirt = country roads, paths, craters, banks (brown / dark paint)
        public const string GrassL = "aerial_grass_rock", DirtL = "brown_mud_leaves_01", RoadL = "patterned_cobblestone", RockL = "gray_rocks";
        public const string GenDir = "Assets/_Game/Art/Generated/Ground";
        static int Res = 512;   // per map: ~1 m a texel up to 2 km (roads are 4–6 m wide), 512–2048

        /// <summary>Paints the terrain layers. Returns the grass weight per alphamap texel (for the grass details).</summary>
        public static float[,] Paint(TerrainData td, string src, JObject h)
        {
            var grass = PolyHavenSetup.Layer(GrassL); var rock = PolyHavenSetup.Layer(RockL);
            var dirt = PolyHavenSetup.Layer(DirtL); var road = PolyHavenSetup.Layer(RoadL);
            Res = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.CeilToInt(Mathf.Max(td.size.x, td.size.z))), 512, 2048);
            var gw = new float[Res, Res];
            if (grass == null || rock == null) { Debug.LogWarning("[BQ] terrain qatları yoxdur (Poly Haven) — boz terrain qalır"); return gw; }
            grass.tileSize = new Vector2(12, 12); rock.tileSize = new Vector2(8, 8);
            grass.diffuseRemapMin = Vector4.zero; grass.diffuseRemapMax = new Vector4(0.62f, 0.85f, 0.5f, 1f);   // greener, like the old grass
            EditorUtility.SetDirty(grass); EditorUtility.SetDirty(rock);
            td.alphamapResolution = Res;

            string gc = Path.Combine(src, "ground_col.png"), ga = Path.Combine(src, "ground_aux.png"), gj = Path.Combine(src, "ground.json");
            if (dirt == null || road == null || !File.Exists(gc) || !File.Exists(ga) || !File.Exists(gj))
            {
                td.terrainLayers = new[] { grass, rock };
                var a2 = new float[Res, Res, 2];
                for (int y = 0; y < Res; y++)
                    for (int x = 0; x < Res; x++)
                    {
                        float w = Steep(td, x, y, 30f, 42f);
                        a2[y, x, 0] = 1f - w; a2[y, x, 1] = w; gw[y, x] = 1f - w;
                    }
                td.SetAlphamaps(0, 0, a2);
                Debug.Log("[BQ] torpaq: köhnə rəng xəritəsi yoxdur (tools/export/ground.js) — ot + qaya (yamac)");
                return gw;
            }
            dirt.tileSize = new Vector2(4, 4); road.tileSize = new Vector2(3.5f, 3.5f);
            road.diffuseRemapMin = Vector4.zero; road.diffuseRemapMax = new Vector4(0.92f, 0.9f, 0.88f, 1f);   // a cool, slightly darker grey
            EditorUtility.SetDirty(dirt); EditorUtility.SetDirty(road);
            td.terrainLayers = new[] { grass, dirt, road, rock };

            var meta = JObject.Parse(File.ReadAllText(gj));
            int gx0 = (int)meta["x0"], gz0 = (int)meta["z0"], gW = (int)meta["w"], gD = (int)meta["d"];
            double gcs = meta["cs"] != null ? (double)meta["cs"] : 1.0;
            var tc = new Texture2D(2, 2); tc.LoadImage(File.ReadAllBytes(gc)); var C = tc.GetPixels32();
            var ta = new Texture2D(2, 2); ta.LoadImage(File.ReadAllBytes(ga)); var A = ta.GetPixels32();
            UnityEngine.Object.DestroyImmediate(tc); UnityEngine.Object.DestroyImmediate(ta);
            // canvas row j = old z0 + j (top of the PNG); a loaded texture counts rows from the bottom
            Vector4 S(Color32[] arr, double ox, double oz)
            {
                double fi = Math.Max(0, Math.Min(gW - 1.001, (ox - gx0) / gcs)), fj = Math.Max(0, Math.Min(gD - 1.001, (oz - gz0) / gcs));
                int i = (int)fi, j = (int)fj; float u = (float)(fi - i), v = (float)(fj - j);
                Vector4 P(int ii, int jj) { var c = arr[(gD - 1 - jj) * gW + ii]; return new Vector4(c.r, c.g, c.b, c.a) / 255f; }
                return Vector4.Lerp(Vector4.Lerp(P(i, j), P(i + 1, j), u), Vector4.Lerp(P(i, j + 1), P(i + 1, j + 1), u), v);
            }
            int x0 = (int)h["x0"], z0 = (int)h["z0"], d = (int)h["d"];
            float sizeX = td.size.x, sizeZ = td.size.z;
            var a = new float[Res, Res, 4];
            double sg = 0, sd = 0, sr = 0, sk = 0;
            var colSum = new Vector4[4]; var wSum = new double[4];   // the old colour under each layer (sRGB), weighted
            for (int y = 0; y < Res; y++)
                for (int x = 0; x < Res; x++)
                {
                    double ox = x0 + (x + .5) / Res * sizeX, oz = (z0 + d - 1) - (y + .5) / Res * sizeZ;
                    var col = S(C, ox, oz); var aux = S(A, ox, oz);
                    Color.RGBToHSV(new Color(col.x, col.y, col.z), out _, out float sat, out float val);
                    float paint = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.55f, aux.z));
                    // grey and not dark = paved street / square; brownish or dark = dirt road, path, crater
                    float grey = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.24f, sat))) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.26f, 0.38f, val));
                    float rk = Mathf.Max(aux.x, Steep(td, x, y, 40f, 52f));
                    float wr = paint * grey, wd = paint * (1 - grey), wg = 1 - paint;
                    float k = 1 - rk;
                    a[y, x, 0] = wg * k; a[y, x, 1] = wd * k; a[y, x, 2] = wr * k; a[y, x, 3] = rk;
                    gw[y, x] = wg * k;
                    sg += a[y, x, 0]; sd += a[y, x, 1]; sr += a[y, x, 2]; sk += a[y, x, 3];
                    for (int l = 0; l < 4; l++) { float wl = a[y, x, l]; if (wl > 0.5f) { colSum[l] += col * wl; wSum[l] += wl; } }
                }
            double n = Res * Res;
            // each layer's colour tint: its texture's mean albedo brought to the old colour of the ground it covers
            // (TerrainLayer diffuse remap = a linear multiplier in URP's terrain shader) — on this map's own layer copies
            var layers = new[] { grass, dirt, road, rock }; var tints = new List<string>();
            string mapDir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(td))?.Replace('\\', '/');
            for (int l = 0; l < 4; l++)
            {
                var m = layers[l].diffuseRemapMax;
                if (l == 3)
                {
                    // rock: the old colour map holds the ground before the rock tint — the old slopes were light grey
                    var avgR = TexAvg(layers[l].diffuseTexture);
                    m = new Vector4(1, 1, 1, 1);
                    for (int c = 0; c < 3; c++) m[c] = Mathf.Clamp(Mathf.Pow(new[] { .62f, .62f, .6f }[c] / Mathf.Max(0.03f, avgR[c]), 2.2f), 0.25f, 2.4f);
                    tints.Add($"{layers[l].name} (boz)×({m.x:0.00},{m.y:0.00},{m.z:0.00})");
                }
                else if (wSum[l] >= 50)
                {
                    var old = colSum[l] / (float)wSum[l]; var avg = TexAvg(layers[l].diffuseTexture);
                    m = new Vector4(1, 1, 1, 1);
                    for (int c = 0; c < 3; c++) m[c] = Mathf.Clamp(Mathf.Pow(old[c] / Mathf.Max(0.03f, avg[c]), 2.2f), 0.25f, 2.4f);
                    tints.Add($"{layers[l].name} #{ColorUtility.ToHtmlStringRGB(new Color(old.x, old.y, old.z))}×({m.x:0.00},{m.y:0.00},{m.z:0.00})");
                    if (l == 0) OldGrass = new Color(old.x, old.y, old.z);
                }
                if (string.IsNullOrEmpty(mapDir)) continue;
                string lp = $"{mapDir}/Ground_{l}_{layers[l].name}.terrainlayer";
                var copy = AssetDatabase.LoadAssetAtPath<TerrainLayer>(lp);
                if (copy == null) { copy = UnityEngine.Object.Instantiate(layers[l]); AssetDatabase.CreateAsset(copy, lp); }
                else EditorUtility.CopySerialized(layers[l], copy);
                copy.diffuseRemapMin = Vector4.zero; copy.diffuseRemapMax = m;
                EditorUtility.SetDirty(copy);
                layers[l] = copy;
            }
            td.terrainLayers = layers;
            td.SetAlphamaps(0, 0, a);
            Debug.Log("[BQ] torpaq rəngi (köhnə rəngə görə): " + string.Join(", ", tints));
            Debug.Log($"[BQ] torpaq (köhnə rəng xəritəsindən): ot {sg / n:P0}, torpaq {sd / n:P0}, yol {sr / n:P0}, qaya {sk / n:P0}");
            return gw;
        }

        /// <summary>The old grass colour of the map being imported (Paint), for the grass tufts.</summary>
        static Color OldGrass = new Color(0.33f, 0.42f, 0.2f);
        /// <summary>The tuft texture is a mid green (~.33/.45/.2): the tint brings it to the map's old grass (dry yellow
        /// in Füzuli, green in Shusha), × k (healthy / dry).</summary>
        static Color GrassTint(float k)
        {
            var c = new Color(OldGrass.r / .33f, OldGrass.g / .45f, OldGrass.b / .2f) * k;
            return new Color(Mathf.Clamp(c.r, .4f, 1.6f), Mathf.Clamp(c.g, .4f, 1.6f), Mathf.Clamp(c.b, .4f, 1.6f), 1);
        }

        static readonly Dictionary<string, Color> AvgCache = new Dictionary<string, Color>();
        /// <summary>Mean colour (sRGB) of a texture, read from its image file.</summary>
        static Color TexAvg(Texture tex)
        {
            string p = tex != null ? AssetDatabase.GetAssetPath(tex) : null;
            if (string.IsNullOrEmpty(p) || !File.Exists(p)) return new Color(0.5f, 0.5f, 0.5f);
            if (AvgCache.TryGetValue(p, out var c)) return c;
            var t = new Texture2D(2, 2); Color acc = Color.black; int k = 0;
            if (t.LoadImage(File.ReadAllBytes(p)))
            {
                int st = Math.Max(1, t.width / 64);
                for (int y = 0; y < t.height; y += st) for (int x = 0; x < t.width; x += st) { acc += t.GetPixel(x, y); k++; }
            }
            UnityEngine.Object.DestroyImmediate(t);
            c = k > 0 ? acc / k : new Color(0.5f, 0.5f, 0.5f);
            return AvgCache[p] = c;
        }

        static float Steep(TerrainData td, int x, int y, float a, float b) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, td.GetSteepness((x + .5f) / Res, (y + .5f) / Res)));

        // ------------------------------------------------------------------ grass details
        /// <summary>Grass clumps as terrain details on the grass layer, kept off houses, boxes and water.</summary>
        public static void Grass(Terrain t, float[,] grassW, JObject world, string src)
        {
            var proto = GrassPrefab();
            if (proto == null) return;
            var td = t.terrainData;
            int dr = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(td.size.x, td.size.z) / 0.9f), 64, 1024);
            td.SetDetailResolution(dr, 32);
            var dp = new DetailPrototype
            {
                usePrototypeMesh = true, prototype = proto, renderMode = DetailRenderMode.VertexLit, useInstancing = true,
                minWidth = 0.6f, maxWidth = 1.1f, minHeight = 0.3f, maxHeight = 0.62f, noiseSpread = 0.35f,
                healthyColor = GrassTint(1.05f), dryColor = GrassTint(.88f),
            };
            td.detailPrototypes = new[] { dp };
            td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            // blocked cells: house footprints (+0.6 m), solid boxes, water
            var block = new bool[dr, dr];
            float cx = td.size.x / dr, cz = td.size.z / dr; var tp = t.transform.position;
            void Rect(double ox0, double oz0, double ox1, double oz1, double pad)
            {
                // old x → local x = ox − tp.x; old z → unity z = −oz → local z = −oz − tp.z
                double lx0 = Math.Min(ox0, ox1) - pad - tp.x, lx1 = Math.Max(ox0, ox1) + pad - tp.x;
                double lz0 = -Math.Max(oz0, oz1) - pad - tp.z, lz1 = -Math.Min(oz0, oz1) + pad - tp.z;
                for (int j = Math.Max(0, (int)(lz0 / cz)); j <= Math.Min(dr - 1, (int)(lz1 / cz)); j++)
                    for (int i = Math.Max(0, (int)(lx0 / cx)); i <= Math.Min(dr - 1, (int)(lx1 / cx)); i++) block[j, i] = true;
            }
            foreach (JObject hs in (JArray)world["houses"]) Rect((double)hs["x0"], (double)hs["z0"], (double)hs["x1"], (double)hs["z1"], 0.6);
            foreach (JObject b in (JArray)world["boxes"])
            {
                if (b["solid"] != null && !(bool)b["solid"]) continue;
                var mn = (JArray)b["min"]; var mx = (JArray)b["max"];
                if ((double)mx[0] - (double)mn[0] < 0.35 && (double)mx[2] - (double)mn[2] < 0.35) continue;   // thin posts / trunks
                Rect((double)mn[0], (double)mn[2], (double)mx[0], (double)mx[2], 0.15);
            }
            byte[] water = null; var hh = (JObject)world["height"];
            if (File.Exists(Path.Combine(src, "water.u8"))) water = File.ReadAllBytes(Path.Combine(src, "water.u8"));
            int hw = (int)hh["w"], hd = (int)hh["d"], hx0 = (int)hh["x0"], hz0 = (int)hh["z0"];
            var map = new int[dr, dr]; long total = 0;
            for (int j = 0; j < dr; j++)
                for (int i = 0; i < dr; i++)
                {
                    if (block[j, i]) continue;
                    float u = (i + .5f) / dr, v = (j + .5f) / dr;
                    int gr = grassW.GetLength(0);
                    float g = grassW[Mathf.Min(gr - 1, (int)(v * gr)), Mathf.Min(gr - 1, (int)(u * gr))];
                    if (g < 0.35f) continue;
                    if (water != null)
                    {
                        int wi = Mathf.RoundToInt(tp.x + u * td.size.x) - hx0, wj = Mathf.RoundToInt(-(tp.z + v * td.size.z)) - hz0;
                        if (wi >= 0 && wj >= 0 && wi < hw && wj < hd && water[wj * hw + wi] != 0) continue;
                    }
                    float wx = tp.x + u * td.size.x, wz = tp.z + v * td.size.z;
                    float patch = Mathf.PerlinNoise(wx * 0.045f + 13.1f, wz * 0.045f + 7.7f), fine = Mathf.PerlinNoise(wx * 0.31f, wz * 0.31f);
                    // meadow: thinner and thicker patches, never bare
                    float dens = g * (0.35f + 0.65f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.75f, patch))) * (0.6f + 0.8f * fine);
                    int c = Mathf.Clamp(Mathf.RoundToInt(dens * 3.2f), 0, 4);
                    map[j, i] = c; total += c;
                }
            td.SetDetailLayer(0, 0, 0, map);
            t.detailObjectDistance = 80f; t.detailObjectDensity = 1f;
            Debug.Log($"[BQ] ot: {total} kol ({dr}² hüceyrə, {total / Math.Max(1.0, td.size.x * td.size.z):0.00}/m²)");
        }

        // ------------------------------------------------------------------ the grass clump (texture + crossed quads)
        public static GameObject GrassPrefab()
        {
            Directory.CreateDirectory(GenDir);
            string texPath = $"{GenDir}/GrassClump.png", matPath = $"{GenDir}/GrassClump.mat", meshPath = $"{GenDir}/GrassClump_Mesh.asset", pfPath = $"{GenDir}/Detail_Grass.prefab";
            if (!File.Exists(texPath))
            {
                File.WriteAllBytes(texPath, ClumpTexture().EncodeToPNG());
                AssetDatabase.ImportAsset(texPath);
            }
            var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
            if (imp != null && (!imp.alphaIsTransparency || imp.wrapMode != TextureWrapMode.Clamp))
            {
                imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true; imp.maxTextureSize = 512;
                imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = 0.45f;
                imp.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", new Color(0.72f, 0.8f, 0.64f));
            mat.SetFloat("_AlphaClip", 1); mat.SetFloat("_Cutoff", 0.45f); mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Cull", 0); mat.SetFloat("_Smoothness", 0.05f); mat.SetFloat("_SpecularHighlights", 0); mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.SetFloat("_EnvironmentReflections", 0); mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mat.doubleSidedGI = true; mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null) { mesh = CrossQuads(); AssetDatabase.CreateAsset(mesh, meshPath); }
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(pfPath);
            if (pf == null)
            {
                var go = new GameObject("Detail_Grass");
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
                pf = PrefabUtility.SaveAsPrefabAsset(go, pfPath);
                UnityEngine.Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets();
            return pf;
        }

        /// <summary>Three quads crossed at 60°, 1 × 1 m, pivot at the bottom centre; normals up so the clump lights like the
        /// ground under it (no dark back faces).</summary>
        static Mesh CrossQuads()
        {
            var v = new System.Collections.Generic.List<Vector3>(); var uv = new System.Collections.Generic.List<Vector2>(); var t = new System.Collections.Generic.List<int>();
            for (int q = 0; q < 3; q++)
            {
                float an = q * Mathf.PI / 3f; var dir = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)) * 0.5f;
                int b = v.Count;
                v.Add(-dir); v.Add(dir); v.Add(dir + Vector3.up); v.Add(-dir + Vector3.up);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                t.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            var m = new Mesh { name = "GrassClump" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList());
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }

        /// <summary>A 512² RGBA grass clump: ~60 tapered, slightly bent blades from the root, olive to yellow-green,
        /// darker at the base, a few dry ones — drawn here (no source image needed).</summary>
        static Texture2D ClumpTexture()
        {
            const int N = 512;
            var px = new Color[N * N];
            var rnd = new System.Random(1992);
            float R() => (float)rnd.NextDouble();
            for (int k = 0; k < 64; k++)
            {
                float bx = N * (0.5f + (R() + R() + R() - 1.5f) * 0.42f), h = N * (0.45f + 0.53f * R()), w = N * (0.016f + 0.014f * R());
                float lean = (bx - N / 2f) / (N / 2f) * 0.35f + (R() - 0.5f) * 0.25f, bend = (R() - 0.5f) * 0.35f;
                bool dry = R() < 0.14f;
                var cBase = dry ? new Color(0.45f, 0.40f, 0.22f) : new Color(0.20f, 0.27f, 0.10f);
                var cTip = dry ? new Color(0.78f, 0.70f, 0.42f) : Color.Lerp(new Color(0.48f, 0.58f, 0.24f), new Color(0.62f, 0.66f, 0.30f), R());
                int steps = (int)h;
                for (int s = 0; s < steps; s++)
                {
                    float tt = (float)s / steps;
                    float cxp = bx + (lean * tt + bend * tt * tt) * h;
                    float half = w * 0.5f * (1 - tt * tt * 0.92f);
                    int y = s; if (y >= N) break;
                    var c = Color.Lerp(cBase, cTip, Mathf.Pow(tt, 0.7f));
                    // a lighter midrib
                    for (int x = Mathf.Max(0, (int)(cxp - half - 1)); x <= Mathf.Min(N - 1, (int)(cxp + half + 1)); x++)
                    {
                        float dx = Mathf.Abs(x + 0.5f - cxp), cov = Mathf.Clamp01(half + 0.5f - dx);
                        if (cov <= 0) continue;
                        var cc = c * (1f + 0.18f * Mathf.Clamp01(1 - dx / Mathf.Max(0.5f, half)));
                        int i = y * N + x;
                        var dst = px[i];
                        float a = cov + dst.a * (1 - cov);
                        px[i] = a > 0 ? new Color((cc.r * cov + dst.r * dst.a * (1 - cov)) / a, (cc.g * cov + dst.g * dst.a * (1 - cov)) / a, (cc.b * cov + dst.b * dst.a * (1 - cov)) / a, a) : dst;
                    }
                }
            }
            // keep colour under transparent texels (no dark fringes when mip-mapped)
            var fill = new Color(0.36f, 0.44f, 0.18f, 0f);
            for (int i = 0; i < px.Length; i++) if (px[i].a <= 0.001f) px[i] = fill;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            tex.SetPixels(px); tex.Apply();
            return tex;
        }
    }
}
