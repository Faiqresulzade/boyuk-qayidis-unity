// Weather / ambience effects as prefabs, generated here (no source assets): rain (T3.5 look, T5 weather later).
// Rain: the old game's rain — 1-pixel falling line segments in a box that follows the camera (BQ/Rain shader,
// BQ.World.RainFx); the amount (the old rain 0..1) sets how many lines show and their opacity.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BQ.EditorTools
{
    public static class FxBuilder
    {
        public const string Dir = "Assets/_Game/Art/Generated/FX";
        public const string RainPrefabPath = Dir + "/Rain.prefab";
        public const string ImpactPrefabPath = Dir + "/Impact.prefab";

        public static GameObject RainPrefab()
        {
            Directory.CreateDirectory(Dir);
            string meshPath = Dir + "/RainLines.asset", matPath = Dir + "/Rain.mat";
            // the old rain geometry: 2600 vertical segments in a 60 × 30 × 60 m box, speed 22–30 m/s, random k
            const int N = 2600;
            var rnd = new System.Random(2600);
            float R() => (float)rnd.NextDouble();
            var v = new Vector3[N * 2]; var uv0 = new Vector2[N * 2]; var uv1 = new Vector2[N * 2]; var idx = new int[N * 2];
            for (int i = 0; i < N; i++)
            {
                var p = new Vector3((R() - .5f) * 60f, R() * 30f - 12f, (R() - .5f) * 60f);
                float speed = 22f + R() * 8f, k = R(), f = (i + .5f) / N;
                v[2 * i] = v[2 * i + 1] = p;
                uv0[2 * i] = uv0[2 * i + 1] = new Vector2(speed, k);
                uv1[2 * i] = new Vector2(0, f); uv1[2 * i + 1] = new Vector2(1, f);
                idx[2 * i] = 2 * i; idx[2 * i + 1] = 2 * i + 1;
            }
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null) { mesh = new Mesh { name = "RainLines" }; AssetDatabase.CreateAsset(mesh, meshPath); }
            mesh.Clear();
            mesh.vertices = v; mesh.uv = uv0; mesh.uv2 = uv1;
            mesh.SetIndices(idx, MeshTopology.Lines, 0, false);
            mesh.bounds = new Bounds(new Vector3(0, 3, 0), new Vector3(62, 32, 62));
            EditorUtility.SetDirty(mesh);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var sh = Shader.Find("BQ/Rain");
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, matPath); } else mat.shader = sh;
            EditorUtility.SetDirty(mat);

            var go = new GameObject("Rain");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            go.AddComponent<BQ.World.RainFx>();
            var pf = PrefabUtility.SaveAsPrefabAsset(go, RainPrefabPath);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            return pf;
        }

        /// <summary>A rain instance on a camera for a still (shots): the amount, the clock a few seconds in.</summary>
        public static GameObject RainAt(Camera cam, float amount)
        {
            if (amount <= 0.01f) return null;
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(RainPrefabPath);
            if (pf == null || pf.GetComponent<BQ.World.RainFx>() == null) pf = RainPrefab();
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            var fx = go.GetComponent<BQ.World.RainFx>();
            fx.amount = Mathf.Clamp01(amount);
            fx.Place(cam.transform.position, 3.7f);
            return go;
        }

        // ------------------------------------------------------------------ bullet impacts (BQ.Gameplay.ShotFx)

        /// <summary>A generated RGBA texture (PNG under FX/), made once.</summary>
        static Texture2D Tex(string name, int size, System.Func<float, float, Color> f)
        {
            string path = $"{Dir}/{name}.png";
            if (!File.Exists(path))
            {
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++) t.SetPixel(x, y, f((x + .5f) / size * 2 - 1, (y + .5f) / size * 2 - 1));
                t.Apply();
                File.WriteAllBytes(path, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true; imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Mat(string name, Shader sh, Texture tex, System.Action<Material> set)
        {
            string path = $"{Dir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            m.SetTexture("_BaseMap", tex); set?.Invoke(m); m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static ParticleSystem Ps(Transform parent, string name, Material mat, float gravity, float drag, float grow, bool stretch, int max)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.duration = 1f; main.playOnAwake = true; main.startSpeed = 0f; main.startLifetime = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = max; main.gravityModifier = gravity;
            var em = ps.emission; em.enabled = false;                 // emitted by ShotFx, one by one
            var sh = ps.shape; sh.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                       new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(stretch ? 1 : .8f, .4f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            if (grow > 1f) { var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, grow)); }
            if (drag > 0f) { var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.drag = drag; lv.multiplyDragByParticleSize = false; lv.multiplyDragByParticleVelocity = false; }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretch) { r.velocityScale = .035f; r.lengthScale = 1f; }
            return ps;
        }

        public static GameObject ImpactPrefab()
        {
            Directory.CreateDirectory(Dir);
            var psh = Shader.Find("BQ/Particle"); var hsh = Shader.Find("BQ/Hole");
            if (psh == null || hsh == null) { Debug.LogWarning("[BQ] BQ/Particle və ya BQ/Hole şeyderi yoxdur — zərbə effekti buraxıldı"); return null; }
            var soft = Tex("SoftDot", 64, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); float a = Mathf.Clamp01(1 - r); return new Color(1, 1, 1, a * a * (3 - 2 * a)); });
            var hard = Tex("Chip", 16, (x, y) => new Color(1, 1, 1, Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) < .8f ? 1 : 0));
            var hole = Tex("BulletHole", 64, (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y), ang = Mathf.Atan2(y, x);
                float rough = .5f + .5f * Mathf.Sin(ang * 7f + 1.3f) * Mathf.Sin(ang * 3f);
                if (r < .2f) return new Color(.03f, .03f, .03f, 1);                                        // the hole
                if (r < .46f + .08f * rough) { float k = Mathf.InverseLerp(.2f, .5f, r); return new Color(.12f + .1f * k, .11f + .09f * k, .1f + .08f * k, .9f - .5f * k); }   // torn rim
                float a = Mathf.Clamp01(1 - (r - .5f) / .45f) * .35f * rough;                               // soot / chipped paint
                return new Color(.2f, .19f, .17f, a);
            });
            var add = (System.Action<Material>)(m => { m.SetFloat("_Lit", 0); m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.One); });
            var blend = (System.Action<Material>)(m => { m.SetFloat("_Lit", 1); m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); });
            var mDust = Mat("ImpactDust", psh, soft, blend); var mChip = Mat("ImpactChip", psh, hard, blend);
            var mSpark = Mat("ImpactSpark", psh, soft, add); var mFlash = Mat("ImpactFlash", psh, soft, add);
            var mHole = Mat("BulletHole", hsh, hole, null);

            string meshPath = Dir + "/HoleQuad.asset";
            var quad = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (quad == null) { quad = new Mesh { name = "HoleQuad" }; AssetDatabase.CreateAsset(quad, meshPath); }
            quad.Clear();
            quad.vertices = new[] { new Vector3(-.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0), new Vector3(.5f, -.5f, 0) };
            quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateBounds();
            EditorUtility.SetDirty(quad);

            var go = new GameObject("Impact");
            var fx = go.AddComponent<BQ.Gameplay.ShotFx>();
            fx.dust = Ps(go.transform, "Dust", mDust, -.03f, 1.2f, 2.3f, false, 400);
            fx.chips = Ps(go.transform, "Chips", mChip, 1f, 0f, 1f, false, 300);
            fx.sparks = Ps(go.transform, "Sparks", mSpark, .9f, 0f, 1f, true, 300);
            fx.flash = Ps(go.transform, "Flash", mFlash, 0f, 0f, 1f, false, 40);
            fx.holeMat = mHole; fx.holeMesh = quad;
            var pf = PrefabUtility.SaveAsPrefabAsset(go, ImpactPrefabPath);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            return pf;
        }
    }
}
