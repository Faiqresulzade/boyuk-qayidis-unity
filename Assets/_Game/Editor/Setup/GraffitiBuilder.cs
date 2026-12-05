// T3.8 — graffiti as the old game sprayed them (tools/export/gfx.js → maps/<id>/gfx.json + gfx/<hash>.png): per mission,
// on house walls facing the start and the stages, the fallen soldiers' names and the spray words (GENCE, ISI 052 …),
// each its old canvas picture on a plane. Here: one quad per graffiti under Missions/Mission_<id>/Graffiti (only the
// active mission's show), the picture imported once, a lit alpha-blended material (BQ/Hole: lit like the wall, fog).
// Old plane: w × h, centre (x, y, z), facing rotation.y = ry (three.js plane normal +Z) → Unity normal (sin ry, 0, −cos ry).
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace BQ.EditorTools
{
    public static class GraffitiBuilder
    {
        public const string Dir = "Assets/_Game/Art/Generated/Graffiti";
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        static Mesh quad;
        static Mesh Quad()
        {
            if (quad != null) return quad;
            string path = Dir + "/GraffitiQuad.asset";
            quad = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (quad != null) return quad;
            quad = new Mesh { name = "GraffitiQuad" };
            quad.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0), new Vector3(.5f, -.5f, 0) };
            quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            // seen from −Z (the wall side faces +Z): u runs to the viewer's right
            quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateBounds();
            AssetDatabase.CreateAsset(quad, path);
            return quad;
        }

        static Material Mat(string png)
        {
            if (Mats.TryGetValue(png, out var m) && m != null) return m;
            string src = Path.Combine(DataImporter.ExportDir, "gfx", png), dst = $"{Dir}/{png}";
            if (!File.Exists(src)) return null;
            if (!File.Exists(dst))
            {
                File.Copy(src, dst, true);
                AssetDatabase.ImportAsset(dst);
                var imp = (TextureImporter)AssetImporter.GetAtPath(dst);
                imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true;
                imp.textureCompression = TextureImporterCompression.Compressed; imp.SaveAndReimport();
            }
            string mp = $"{Dir}/Graffiti_{Path.GetFileNameWithoutExtension(png)}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find("BQ/Hole")); AssetDatabase.CreateAsset(m, mp); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dst));
            m.SetColor("_BaseColor", Color.white);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return Mats[png] = m;
        }

        /// <summary>Builds the graffiti of every mission listed in gfx.json under its mission group. Returns the count.</summary>
        public static int Build(JObject gfx, Transform missions)
        {
            if (gfx == null || missions == null || Shader.Find("BQ/Hole") == null) return 0;
            Directory.CreateDirectory(Dir);
            int n = 0;
            foreach (var kv in gfx)
            {
                var mg = missions.Find("Mission_" + kv.Key);
                if (mg == null || !(kv.Value is JArray list) || list.Count == 0) continue;
                var root = new GameObject("Graffiti"); root.transform.SetParent(mg, false);
                foreach (JObject g in list)
                {
                    string png = (string)g["png"]; if (string.IsNullOrEmpty(png)) continue;
                    var mat = Mat(png); if (mat == null) continue;
                    float ry = (float)g["ry"];
                    var nU = new Vector3(Mathf.Sin(ry), 0, -Mathf.Cos(ry));                      // the wall's outward normal (Unity)
                    var go = new GameObject("Graffiti_" + (string)g["word"]);
                    go.transform.SetParent(root.transform, false);
                    go.transform.SetPositionAndRotation(new Vector3((float)g["x"], (float)g["y"], -(float)g["z"]), Quaternion.LookRotation(-nU, Vector3.up));
                    go.transform.localScale = new Vector3((float)g["w"], (float)g["h"], 1);
                    go.AddComponent<MeshFilter>().sharedMesh = Quad();
                    var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                    n++;
                }
            }
            return n;
        }
    }
}
