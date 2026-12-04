// Weather / ambience effects as prefabs, generated here (no source assets): rain (T3.5 look, T5 weather later).
// Rain: a world-space particle box that follows the camera; thin bright streaks (stretched billboards), amount scales the
// emission (the old missions' rain 0..1). The streak texture is drawn here.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BQ.EditorTools
{
    public static class FxBuilder
    {
        public const string Dir = "Assets/_Game/Art/Generated/FX";
        public const string RainPrefabPath = Dir + "/Rain.prefab";
        public const float RainMaxRate = 5200f;

        public static GameObject RainPrefab()
        {
            Directory.CreateDirectory(Dir);
            string texPath = Dir + "/RainStreak.png", matPath = Dir + "/Rain.mat";
            if (!File.Exists(texPath))
            {
                const int W = 8, H = 128;
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float cx = 1f - Mathf.Abs((x + 0.5f) / W * 2f - 1f), cy = (float)y / (H - 1);
                        float a = Mathf.Pow(cx, 2.2f) * Mathf.SmoothStep(0f, 1f, cy) * (1f - Mathf.SmoothStep(0.88f, 1f, cy));
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                t.Apply();
                File.WriteAllBytes(texPath, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(texPath);
                var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
                imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true; imp.SaveAndReimport();
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.SetColor("_BaseColor", new Color(0.78f, 0.84f, 0.95f, 0.42f));
            mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            var go = new GameObject("Rain");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.duration = 5f; main.startLifetime = 1.4f; main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.022f);   // streak width; the length comes from the speed
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 9000; main.gravityModifier = 0f;
            main.prewarm = true;
            var em = ps.emission; em.rateOverTime = RainMaxRate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(44f, 1f, 44f); sh.position = new Vector3(0, 14f, 0);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f); vel.y = new ParticleSystem.MinMaxCurve(-19f, -15f); vel.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var col = ps.collision; col.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.045f; r.lengthScale = 2f; r.cameraVelocityScale = 0f;
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.sortingFudge = 10f;
            var pf = PrefabUtility.SaveAsPrefabAsset(go, RainPrefabPath);
            Object.DestroyImmediate(go);
            return pf;
        }

        /// <summary>A rain instance around a camera for a still (shots): emission by amount, simulated a few seconds.</summary>
        public static GameObject RainAt(Camera cam, float amount)
        {
            if (amount <= 0.01f) return null;
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(RainPrefabPath) ?? RainPrefab();
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.position = cam.transform.position;
            var ps = go.GetComponent<ParticleSystem>();
            var em = ps.emission; em.rateOverTime = RainMaxRate * Mathf.Clamp01(amount);
            ps.Simulate(3f, true, true, true);
            return go;
        }
    }
}
