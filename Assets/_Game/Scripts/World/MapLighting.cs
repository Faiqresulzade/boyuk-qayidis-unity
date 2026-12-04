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
