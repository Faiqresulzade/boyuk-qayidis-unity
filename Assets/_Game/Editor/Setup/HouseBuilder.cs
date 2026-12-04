// T3.2 v1 — real houses from the exported house data (walls with openings, floors, roof outline, windows, door):
// textured wall pieces with world-space UVs (no stretching), window panes + wooden frames, door frames, plank floors,
// hip roofs in clay tile with an overhang. One mesh per material per map (few draw calls), saved as one asset.
// Wall stone per old tint (Shusha: five light stones). Colliders: walls and floors (MeshCollider), roof none
// (the old game had no roof collision; the top slab stays as the roof's collider). Door holes stay open.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BQ.EditorTools
{
    public sealed class MeshAcc
    {
        public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>(); public readonly List<int> T = new List<int>();
        public readonly float Tile;
        public MeshAcc(float tile) { Tile = tile; }

        /// <summary>A flat polygon (convex, any order) with outward normal n; world-space UV on the face plane.</summary>
        public void Poly(IList<Vector3> p, Vector3 n)
        {
            n.Normalize();
            var up = Vector3.ProjectOnPlane(Vector3.up, n);
            if (up.sqrMagnitude < 1e-4f) up = Vector3.ProjectOnPlane(Vector3.forward, n);
            up.Normalize();
            var right = Vector3.Cross(up, -n).normalized;
            int b = V.Count;
            foreach (var q in p) { V.Add(q); N.Add(n); UV.Add(new Vector2(Vector3.Dot(q, right), Vector3.Dot(q, up)) / Tile); }
            for (int i = 1; i + 1 < p.Count; i++)
            {
                int a = b, c = b + i, d = b + i + 1;
                if (Vector3.Dot(Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]), n) > 0) T.AddRange(new[] { a, c, d }); else T.AddRange(new[] { a, d, c });
            }
        }

        /// <summary>An oriented box: centre, unit axes (x along, y up, z normal) and full sizes.</summary>
        public void Box(Vector3 c, Vector3 ax, Vector3 ay, Vector3 az, Vector3 s, bool top = true, bool bottom = true)
        {
            Vector3 hx = ax * s.x / 2, hy = ay * s.y / 2, hz = az * s.z / 2;
            void F(Vector3 n, Vector3 a, Vector3 b) { var o = c + n; Poly(new[] { o - a - b, o - a + b, o + a + b, o + a - b }, n); }
            F(hz, hx, hy); F(-hz, hx, hy); F(hx, hz, hy); F(-hx, hz, hy);
            if (top) F(hy, hx, hz); if (bottom) F(-hy, hx, hz);
        }

        /// <summary>A triangle with its own normals and UVs in metres (divided by Tile here); winding follows the normals.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c); N.Add(na); N.Add(nb); N.Add(nc); UV.Add(ua / Tile); UV.Add(ub / Tile); UV.Add(uc / Tile);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb + nc) > 0) { T.Add(i); T.Add(i + 1); T.Add(i + 2); }
            else { T.Add(i); T.Add(i + 2); T.Add(i + 1); }
        }

        public bool Empty => V.Count == 0;

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name, indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, UV); m.SetTriangles(T, 0);
            m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }
    }

    public static class HouseBuilder
    {
        const float WallT = 0.25f, FloorH = 3.5f, Frame = 0.08f;

        static Vector3 U(double x, double y, double z) => new Vector3((float)x, (float)y, (float)-z);

        /// <summary>Wall material per old tint (Shusha's five stones); anything else → the first.</summary>
        static readonly Dictionary<string, string> StoneByTint = new Dictionary<string, string>
        {
            { "#f2ece0", "large_sandstone_blocks_01" }, { "#dcd8d0", "medieval_blocks_03" }, { "#f6e7d4", "sandstone_blocks_05" },
            { "#e8e4dc", "white_sandstone_bricks" }, { "#ffffff", "castle_brick_02_white" }
        };
        public const string Roof = "clay_roof_tiles_02", Wood = "weathered_brown_planks", Floor = "old_planks_02";

        public static void Build(string id, JObject world, Transform parent, string meshAssetPath, Func<string, Material> fallback)
        {
            var acc = new Dictionary<string, MeshAcc>();
            MeshAcc A(string mat, float tile = 2.5f) { if (!acc.TryGetValue(mat, out var a)) acc[mat] = a = new MeshAcc(tile); return a; }

            // ---- walls
            foreach (JObject w in (JArray)world["walls"])
            {
                double cx = (double)w["cx"], cz = (double)w["cz"], nx = (double)w["nx"], nz = (double)w["nz"], ux = (double)w["ux"], uz = (double)w["uz"];
                double L = (double)w["L"], Y = (double)w["Y"], top = (double)w["top"];
                var holes = ((JArray)w["ha"] ?? new JArray()).Select(a => new[] { (double)a[0], (double)a[1], (double)a[2], (double)a[3] }).ToList();
                StoneByTint.TryGetValue(((string)w["tint"] ?? "").ToLowerInvariant(), out var stone);
                var wa = A(stone ?? StoneByTint["#f2ece0"]);
                Vector3 ax = new Vector3((float)ux, 0, (float)-uz), az = new Vector3((float)nx, 0, (float)-nz);
                Vector3 P(double u, double y, double off) => U(cx + ux * (u - L / 2) + nx * off, y, cz + uz * (u - L / 2) + nz * off);
                foreach (var r in BQ.Core.WallOpenings.SolidRects(L, Y, top, holes))
                    wa.Box(P((r[0] + r[1]) / 2, (r[2] + r[3]) / 2, -WallT / 2), ax, Vector3.up, az, new Vector3((float)(r[1] - r[0]), (float)(r[3] - r[2]), WallT));
                foreach (var h in holes)
                {
                    bool door = h[2] < Y + 0.3;
                    var fa = A(Wood, 1.2f);
                    double u0 = h[0], u1 = h[1], y0 = h[2], y1 = h[3], uc = (u0 + u1) / 2, yc = (y0 + y1) / 2, off = -WallT / 2;
                    float wdt = (float)(u1 - u0), hgt = (float)(y1 - y0), depth = WallT + 0.04f;
                    fa.Box(P(u0 + Frame / 2, yc, off), ax, Vector3.up, az, new Vector3(Frame, hgt, depth));                 // jambs
                    fa.Box(P(u1 - Frame / 2, yc, off), ax, Vector3.up, az, new Vector3(Frame, hgt, depth));
                    fa.Box(P(uc, y1 - Frame / 2, off), ax, Vector3.up, az, new Vector3(wdt, Frame, depth));                  // lintel
                    if (!door)
                    {
                        fa.Box(P(uc, y0 + Frame / 2, off + 0.04), ax, Vector3.up, az, new Vector3(wdt + 0.12f, Frame, depth + 0.1f)); // sill
                        fa.Box(P(uc, yc, off), ax, Vector3.up, az, new Vector3(Frame * 0.6f, hgt, 0.06f));                 // mullion
                        fa.Box(P(uc, yc, off), ax, Vector3.up, az, new Vector3(wdt, Frame * 0.6f, 0.06f));                 // transom
                        A("glass", 1f).Box(P(uc, yc, off), ax, Vector3.up, az, new Vector3(wdt - Frame, hgt - Frame, 0.02f));
                    }
                }
            }

            // ---- houses: plank floors, hip roofs
            foreach (JObject h in (JArray)world["houses"])
            {
                float gf = (float)(double)h["gf"], topY = (float)(double)h["top"];
                int floors = Math.Max(1, (int)(double)h["floors"]);
                double x0 = (double)h["x0"], x1 = (double)h["x1"], z0 = (double)h["z0"], z1 = (double)h["z1"];
                Vector3 c(double y) => U((x0 + x1) / 2, y, (z0 + z1) / 2);
                var sz = new Vector3((float)(x1 - x0) - 0.05f, 0.2f, (float)(z1 - z0) - 0.05f);
                var fl = A(Floor, 2f);
                fl.Box(c(gf + 0.02), Vector3.right, Vector3.up, Vector3.forward, new Vector3(sz.x, 0.04f, sz.z), true, false);
                for (int f = 1; f < floors; f++) fl.Box(c(gf + f * FloorH - 0.1), Vector3.right, Vector3.up, Vector3.forward, sz);
                bool dmg = h["dmg"] != null && h["dmg"].Type == JTokenType.Boolean && (bool)h["dmg"];
                // the roof's own ceiling / old top slab (walkable flat top is kept for gameplay parity; the pitched roof sits on it)
                A("plaster_ceiling", 3f).Box(c(topY - 0.15), Vector3.right, Vector3.up, Vector3.forward, new Vector3(sz.x + 0.1f, 0.3f, sz.z + 0.1f));
                if (!dmg) HipRoof(A(Roof, 2f), x0, x1, z0, z1, topY, 0.45);
            }

            // ---- meshes → one asset, one object per material
            AssetDatabase.DeleteAsset(meshAssetPath);
            Mesh main = null;
            foreach (var kv in acc.Where(k => !k.Value.Empty))
            {
                var mesh = kv.Value.Build($"{id}_{kv.Key}");
                if (main == null) { main = mesh; AssetDatabase.CreateAsset(mesh, meshAssetPath); } else AssetDatabase.AddObjectToAsset(mesh, main);
                var go = new GameObject("Houses_" + kv.Key);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = MaterialFor(kv.Key, fallback);
                if (kv.Key == "glass") mr.shadowCastingMode = ShadowCastingMode.Off;
                else if (kv.Key != Roof) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Hip roof over the house rect at y, ridge along the long side, pitch ~30°, eaves overhang o.</summary>
        static void HipRoof(MeshAcc a, double x0, double x1, double z0, double z1, float y, double o)
        {
            double X0 = x0 - o, X1 = x1 + o, Z0 = z0 - o, Z1 = z1 + o, w = X1 - X0, d = Z1 - Z0;
            bool alongX = w >= d;
            double half = (alongX ? d : w) / 2, hr = half * 0.58, cx = (X0 + X1) / 2, cz = (Z0 + Z1) / 2;
            float ey = y - 0.05f, ry = (float)(y + hr);
            Vector3 c00 = U(X0, ey, Z0), c10 = U(X1, ey, Z0), c11 = U(X1, ey, Z1), c01 = U(X0, ey, Z1);
            Vector3 r0, r1;
            if (alongX) { r0 = U(X0 + half, ry, cz); r1 = U(X1 - half, ry, cz); } else { r0 = U(cx, ry, Z0 + half); r1 = U(cx, ry, Z1 - half); }
            var mid = U(cx, y, cz);
            void Face(params Vector3[] p)
            {
                var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
                var centre = p.Aggregate(Vector3.zero, (s, q) => s + q) / p.Length;
                if (Vector3.Dot(n, centre - mid) < 0) n = -n;
                a.Poly(p, n);
            }
            if (alongX) { Face(c00, c10, r1, r0); Face(c01, c11, r1, r0); Face(c00, c01, r0); Face(c10, c11, r1); }
            else { Face(c00, c01, r0, r1); Face(c10, c11, r1, r0); Face(c00, c10, r0); Face(c01, c11, r1); }
            a.Poly(new[] { c00, c10, c11, c01 }, Vector3.down);   // soffit
        }

        static readonly Dictionary<string, Material> Extra = new Dictionary<string, Material>();

        static Material MaterialFor(string key, Func<string, Material> fallback)
        {
            if (key == "glass" || key == "plaster_ceiling")
            {
                if (Extra.TryGetValue(key, out var e) && e != null) return e;
                string p = $"Assets/_Game/Settings/Blockout/BQ_{key}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
                var col = key == "glass" ? new Color(0.06f, 0.08f, 0.1f) : new Color(0.78f, 0.74f, 0.68f);
                m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", key == "glass" ? 0.9f : 0.1f); m.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(m);
                return Extra[key] = m;
            }
            return PolyHavenSetup.Mat(key) ?? fallback(key == Roof ? "roof" : key == Wood || key == Floor ? "wood" : "stone");
        }
    }
}
