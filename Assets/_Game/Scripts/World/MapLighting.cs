// The map's environment light, applied whenever the scene is enabled (play mode and edit mode, so editor tools and
// CI screenshots see it too). Unity keeps the ambient probe and reflections in baked lighting data; without a bake they
// come from the default bright sky — so the probe is built here from the old preset's three colours (sky / horizon /
// ground) and the reflection intensity follows the same light scale. Set by MapImporter from the time-of-day preset.
using UnityEngine;
using UnityEngine.Rendering;

namespace BQ.World
{
    [ExecuteAlways]
    public sealed class MapLighting : MonoBehaviour
    {
        public Color sky = Color.gray, equator = Color.gray, ground = Color.gray;
        [Range(0, 1)] public float reflections = 1f;
        [Header("First-person view model (the old game lit it from the world: BQ/Viewmodel)")]
        public Color vmHemi = new Color(0.533f, 0.6f, 0.667f);   // the world hemisphere's sky colour (#8899aa by default)
        public float vmHemiI = 1.2f;                              // max(1, world hemi × .8)
        public Color vmKey = new Color(1f, 0.957f, 0.886f);       // the world sun's colour (#fff4e2 by default)
        public float vmKeyI = 2.1f;                               // max(.9, world sun × 1.1)
        [Range(0, 1)] public float vmLight = 1f;                  // clamp(world sun / 2.6): env .45 + it, fill .12 + .4 · it

        void OnEnable() => Apply();
#if UNITY_EDITOR
        void OnValidate() => Apply();
#endif

        public void Apply()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground;
            RenderSettings.ambientProbe = Probe(sky, equator, ground);
            RenderSettings.reflectionIntensity = reflections;
            SetViewmodelLight(vmHemi, vmHemiI, vmKey, vmKeyI, vmLight);
        }

        /// <summary>The view-model lights as shader globals (linear colour × intensity; BQ/Viewmodel reads them).</summary>
        public static void SetViewmodelLight(Color hemi, float hemiI, Color key, float keyI, float light)
        {
            Shader.SetGlobalVector("_VmHemiSky", (Vector4)(hemi.linear * hemiI));
            Shader.SetGlobalVector("_VmKey", (Vector4)(key.linear * keyI));
            Shader.SetGlobalVector("_VmFillEnv", new Vector4(.12f + .4f * light, .45f + light, 0, 0));
        }

        /// <summary>L2 probe for a sky / horizon / ground gradient: the mean as ambient, up/down difference as a vertical gradient.</summary>
        public static SphericalHarmonicsL2 Probe(Color sky, Color equator, Color ground)
        {
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(equator);
            var up = (sky - equator) * 0.5f; var down = (ground - equator) * 0.5f;
            AddDir(ref sh, Vector3.up, up); AddDir(ref sh, Vector3.down, down);
            return sh;
        }

        static void AddDir(ref SphericalHarmonicsL2 sh, Vector3 d, Color c)
        {
            // AddDirectionalLight adds a light's irradiance; negative colours (darker side) are fine for a gradient
            sh.AddDirectionalLight(d, c, 1f);
        }
    }
}
