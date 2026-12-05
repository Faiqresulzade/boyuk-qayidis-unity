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
        public const string CasingPrefabPath = Dir + "/Casings.prefab";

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

        // ------------------------------------------------------------------ far smoke columns (BQ.World.PlumeFx)

        public const string PlumePrefabPath = Dir + "/Plumes.prefab";

        /// <summary>The old smokeFar points: the qf() texture (data/export/fx/smoke_far.png), normal blending, unlit, fogged;
        /// size ×(1 + 2.6·22/6) over the 22 s life, alpha full to 60 % then out, drag .02, a slight lift (−.04 gravity).</summary>
        public static GameObject PlumePrefab()
        {
            Directory.CreateDirectory(Dir);
            var psh = Shader.Find("BQ/Particle");
            string src = Path.Combine(DataImporter.ExportDir, "fx", "smoke_far.png"), dst = Dir + "/SmokeFar.png";
            if (psh == null || !File.Exists(src)) { Debug.LogWarning("[BQ] uzaq tüstü: şeyder və ya smoke_far.png yoxdur"); return null; }
            File.Copy(src, dst, true); AssetDatabase.ImportAsset(dst);
            var imp = (TextureImporter)AssetImporter.GetAtPath(dst);
            imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.mipmapEnabled = true; imp.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
            var mat = Mat("SmokeFar", psh, tex, m => { m.SetFloat("_Lit", 0); m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.renderQueue = 2990; });
            var go = new GameObject("Plumes");
            var ps = Ps(go.transform, "Smoke", mat, -.04f / 9.81f, .02f, 1f + 2.6f * 22f / 6f, false, 400);
            var col = ps.colorOverLifetime; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                       new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .6f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.maxParticleSize = 5f; r.sortingFudge = 10;
            var fx = go.AddComponent<BQ.World.PlumeFx>(); fx.ps = ps;
            // the near fires: smoke (qf, normal blend, ×6.7 over its life, rising .12, drag .08), fire (Eg, additive, shrinking
            // to .6, rising .5, drag .5), glow (soft, additive)
            Texture2D T(string png, string name)
            {
                string s2 = Path.Combine(DataImporter.ExportDir, "fx", png), d2 = $"{Dir}/{name}.png";
                if (!File.Exists(s2)) return null;
                File.Copy(s2, d2, true); AssetDatabase.ImportAsset(d2);
                var ti = (TextureImporter)AssetImporter.GetAtPath(d2); ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(d2);
            }
            var unlitBlend = (System.Action<Material>)(m => { m.SetFloat("_Lit", 0); m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); });
            var unlitAdd = (System.Action<Material>)(m => { m.SetFloat("_Lit", 0); m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.One); });
            Gradient Fade() { var g2 = new Gradient(); g2.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, .6f), new GradientAlphaKey(0, 1) }); return g2; }
            fx.smoke = Ps(go.transform, "NearSmoke", Mat("SmokeNear", psh, tex, unlitBlend), -.12f / 9.81f, .08f, 6.7f, false, 700);
            var fireTex = T("fire.png", "Fire"); var glowTex = T("glow.png", "Glow");
            if (fireTex != null)
            {
                fx.fire = Ps(go.transform, "Fire", Mat("FireOld", psh, fireTex, unlitAdd), -.5f / 9.81f, .5f, 1f, false, 300);
                var sl = fx.fire.sizeOverLifetime; sl.enabled = true; sl.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, .6f));
            }
            if (glowTex != null) fx.glow = Ps(go.transform, "Glow", Mat("GlowOld", psh, glowTex, unlitAdd), 0f, 0f, 1f, false, 120);
            foreach (var p2 in new[] { fx.smoke, fx.fire, fx.glow }) if (p2 != null) { var c2 = p2.colorOverLifetime; c2.color = Fade(); }
            var pf = PrefabUtility.SaveAsPrefabAsset(go, PlumePrefabPath);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            return pf;
        }

        // ------------------------------------------------------------------ spent cases (BQ.Gameplay.CasingFx)

        /// <summary>A bottleneck 5.45×39 case along +Z (base at z = 0): body, shoulder, neck, closed ends.</summary>
        static Mesh CaseMesh()
        {
            string path = Dir + "/Case545.asset";
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m == null) { m = new Mesh { name = "Case545" }; AssetDatabase.CreateAsset(m, path); }
            m.Clear();
            float[] z = { 0f, .0012f, .0016f, .028f, .032f, .039f }, r = { .0050f, .0050f, .0045f, .0050f, .0035f, .0033f };
            const int S = 10;
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i < z.Length; i++)
                for (int k = 0; k < S; k++) { float a = k * Mathf.PI * 2 / S; v.Add(new Vector3(Mathf.Cos(a) * r[i], Mathf.Sin(a) * r[i], z[i])); }
            for (int i = 0; i < z.Length - 1; i++)
                for (int k = 0; k < S; k++)
                {
                    int a = i * S + k, b = i * S + (k + 1) % S, c = a + S, d = b + S;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            int c0 = v.Count; v.Add(new Vector3(0, 0, 0)); int c1 = v.Count; v.Add(new Vector3(0, 0, z[z.Length - 1]));
            int top = (z.Length - 1) * S;
            for (int k = 0; k < S; k++) { t.AddRange(new[] { c0, k, (k + 1) % S }); t.AddRange(new[] { c1, top + (k + 1) % S, top + k }); }
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            // the winding faces outward when the normals point away from the axis; flip if not
            if (Vector3.Dot(m.normals[1 * S], new Vector3(1, 0, 0)) < 0) { t.Reverse(); m.SetTriangles(t, 0); m.RecalculateNormals(); }
            EditorUtility.SetDirty(m);
            return m;
        }

        public static GameObject CasingPrefab()
        {
            Directory.CreateDirectory(Dir);
            string mp = Dir + "/Brass.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp); }
            mat.SetColor("_BaseColor", new Color(.78f, .58f, .26f)); mat.SetFloat("_Metallic", .85f); mat.SetFloat("_Smoothness", .62f);
            mat.enableInstancing = true; EditorUtility.SetDirty(mat);
            var go = new GameObject("Casings");
            var fx = go.AddComponent<BQ.Gameplay.CasingFx>();
            fx.mesh = CaseMesh(); fx.material = mat;
            var pf = PrefabUtility.SaveAsPrefabAsset(go, CasingPrefabPath);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            return pf;
        }
    }
}
