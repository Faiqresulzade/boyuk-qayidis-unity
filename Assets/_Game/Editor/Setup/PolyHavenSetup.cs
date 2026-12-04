// Poly Haven wave 1 (tools/assets/polyhaven.json) -> import settings, URP Lit materials, terrain layers, HDRI skyboxes.
// Binaries come from tools/assets/fetch_polyhaven.py (CI cache / menu). Materials, layers and skyboxes are committed;
// the packed MetallicGloss textures are regenerated here (git-ignored) so they always match the source maps.
//   Materials: Assets/_Game/Art/Materials/PolyHaven/<id>.mat      Terrain layers: .../TerrainLayers/<id>.terrainlayer
//   Skyboxes:  Assets/_Game/Art/Materials/Sky/<id>.mat
using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace BQ.EditorTools
{
    public static class PolyHavenSetup
    {
        public const string Root = "Assets/_Game/Art/PolyHaven";
        public const string MatDir = "Assets/_Game/Art/Materials/PolyHaven";
        public const string LayerDir = "Assets/_Game/Art/Materials/TerrainLayers";
        public const string SkyDir = "Assets/_Game/Art/Materials/Sky";
        public const string GenDir = "Assets/_Game/Art/Generated/PolyHaven";
        const int MaxSize = 2048;

        [MenuItem("Böyük Qayıdış/4. Poly Haven assetlərini yüklə (python3)")]
        public static void Fetch()
        {
            var p = Process.Start(new ProcessStartInfo("python3", "tools/assets/fetch_polyhaven.py") { UseShellExecute = false });
            p?.WaitForExit();
            AssetDatabase.Refresh();
            Run();
        }

        [MenuItem("Böyük Qayıdış/5. Poly Haven materiallarını qur")]
        public static void Run()
        {
            string manPath = Path.Combine(Root, "polyhaven_manifest.json");
            if (!File.Exists(manPath)) { Debug.LogWarning("[BQ] Poly Haven manifest yoxdur — əvvəlcə yüklə (menyu 4 / CI)."); return; }
            var man = JObject.Parse(File.ReadAllText(manPath));
            foreach (var d in new[] { MatDir, LayerDir, SkyDir, GenDir }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            int nm = 0, nl = 0, ns = 0;
            foreach (var p in ((JObject)man["textures"]).Properties())
            {
                var t = (JObject)p.Value;
                string Path_(string k) => t[k] != null ? $"{Root}/{(string)t[k]}" : null;
                string diff = Path_("diff"), nor = Path_("nor_gl"), rough = Path_("rough"), ao = Path_("ao");
                if (diff == null || !File.Exists(diff)) continue;
                Import(diff, srgb: true, normal: false, readable: false);
                if (nor != null) Import(nor, srgb: false, normal: true, readable: false);
                if (ao != null) Import(ao, srgb: false, normal: false, readable: false);
                string mg = rough != null ? PackMetallicGloss(p.Name, rough) : null;
                var mat = BuildMaterial(p.Name, diff, nor, ao, mg);
                nm++;
                if ((string)t["group"] == "ground") { BuildTerrainLayer(p.Name, diff, nor); nl++; }
                EditorUtility.SetDirty(mat);
            }
            foreach (var p in ((JObject)man["hdris"]).Properties())
            {
                string hdr = $"{Root}/{(string)p.Value["hdr"]}";
                if (!File.Exists(hdr)) continue;
                var imp = (TextureImporter)AssetImporter.GetAtPath(hdr);
                if (imp != null)
                {
                    imp.textureShape = TextureImporterShape.TextureCube;
                    imp.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
                    imp.maxTextureSize = 2048; imp.mipmapEnabled = true;
                    imp.textureCompression = TextureImporterCompression.CompressedHQ;
                    imp.SaveAndReimport();
                }
                var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(hdr);
                string mp = $"{SkyDir}/{p.Name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
                if (m == null) { m = new Material(Shader.Find("Skybox/Cubemap")); AssetDatabase.CreateAsset(m, mp); }
                m.SetTexture("_Tex", cube);
                m.SetFloat("_Exposure", 1f);
                EditorUtility.SetDirty(m); ns++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[BQ] Poly Haven: {nm} material, {nl} terrain qatı, {ns} səma.");
        }

        static void Import(string path, bool srgb, bool normal, bool readable)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp == null) return;
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = srgb && !normal;
            imp.isReadable = readable;
            imp.maxTextureSize = MaxSize;
            imp.mipmapEnabled = true;
            imp.textureCompression = TextureImporterCompression.Compressed;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
        }

        /// <summary>URP Lit reads metallic from R and smoothness from A of _MetallicGlossMap: R = 0, A = 1 − roughness.</summary>
        static string PackMetallicGloss(string id, string roughPath)
        {
            Import(roughPath, srgb: false, normal: false, readable: true);
            var r = AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath);
            if (r == null) return null;
            var src = r.GetPixels32();
            var dst = new Color32[src.Length];
            for (int i = 0; i < src.Length; i++) dst[i] = new Color32(0, 0, 0, (byte)(255 - src[i].r));
            var tex = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false, true);
            tex.SetPixels32(dst); tex.Apply();
            string outPath = $"{GenDir}/{id}_mg.png";
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Import(roughPath, srgb: false, normal: false, readable: false);
            AssetDatabase.ImportAsset(outPath);
            Import(outPath, srgb: false, normal: false, readable: false);
            return outPath;
        }

        static Material BuildMaterial(string id, string diff, string nor, string ao, string mg)
        {
            string mp = $"{MatDir}/{id}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(diff));
            m.SetColor("_BaseColor", Color.white);
            if (nor != null) { m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nor)); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            if (ao != null) { m.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ao)); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP"); }
            if (mg != null)
            {
                m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(mg));
                m.SetFloat("_Smoothness", 1f); m.SetFloat("_SmoothnessTextureChannel", 0f);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else m.SetFloat("_Smoothness", 0.2f);
            m.SetFloat("_Metallic", 0f);
            m.enableInstancing = true;
            return m;
        }

        static void BuildTerrainLayer(string id, string diff, string nor)
        {
            string lp = $"{LayerDir}/{id}.terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(lp);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, lp); }
            l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(diff);
            if (nor != null) l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(nor);
            l.tileSize = new Vector2(4, 4);
            l.smoothness = 0.1f;
            EditorUtility.SetDirty(l);
        }

        public static Material Mat(string id) => AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{id}.mat");

        /// <summary>A Poly Haven model (glTF, imported by glTFast) by id, or null when it was not fetched.</summary>
        public static GameObject Model(string id)
        {
            string dir = $"{Root}/Models/{id}";
            if (!Directory.Exists(dir)) return null;
            var f = Directory.GetFiles(dir, "*.gltf").Concat(Directory.GetFiles(dir, "*.glb")).OrderBy(x => x).FirstOrDefault();
            return f == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(f.Replace('\\', '/'));
        }
        public static TerrainLayer Layer(string id) => AssetDatabase.LoadAssetAtPath<TerrainLayer>($"{LayerDir}/{id}.terrainlayer");
        public static Material Sky(string id) => AssetDatabase.LoadAssetAtPath<Material>($"{SkyDir}/{id}.mat");
        public static string[] SkyIds() => Directory.Exists(SkyDir) ? Directory.GetFiles(SkyDir, "*.mat").Select(Path.GetFileNameWithoutExtension).ToArray() : new string[0];
    }
}
