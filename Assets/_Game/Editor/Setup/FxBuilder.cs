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
    }
}
