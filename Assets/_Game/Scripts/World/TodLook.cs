// T6.9 — a mission's own time of day at run time (the map scene is baked with its main mission's preset; the night variant, the
// dusk side missions … carry another one): the same calibration the importer uses (MapImporter.ApplyTod: sun colour / intensity ×
// LightScale, the hemisphere ambient ×0.7, the linear fog, the view model's lights through MapLighting) applied to the scene's
// sun, ambient, fog and sky exposure. The sky photo stays the baked one (only its exposure and tint move: no stars at night).
using BQ.Data;
using UnityEngine;

namespace BQ.World
{
    public static class TodLook
    {
        static bool Night(int tod) => tod == 0 || tod == 1 || tod == 14;
        public static float LightScale(int tod) => Night(tod) ? 0.4f : 0.62f;
        public static float AmbientScale(int tod) => 0.7f;
        /// <summary>(8.12) The view model at night: the old floors and the strong old moon (hemi 1.66 > day .85) left the FPS arms brighter at
        /// night (luma .23) than by day (.21) while the world was at 46 %; × .35 (measured: the sleeve at night .215 → ~.17, by day .25).</summary>
        public const float NightArms = .35f;
        public static float SkyExposure(int tod) => Night(tod) ? 0.12f : tod == 2 || tod == 3 || tod == 15 ? 0.6f : tod == 4 || tod == 5 ? 0.55f : tod == 11 ? 0.8f : tod == 9 || tod == 13 ? 0.55f : 1f;

        /// <summary>The look of the importer's PostFx for this time (MapImporter.PostFx): night — cooler white balance (−12), less
        /// saturation (−12), less contrast (6), a little exposure (.15), more bloom (.35); day — saturation +6, contrast 10, bloom .22.
        /// Changed on an instance of the scene's global volume profile (the baked asset stays as it was).</summary>
        public static void Post(bool night)
        {
            foreach (var vol in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
            {
                if (!vol.isGlobal || vol.sharedProfile == null) continue;
                var prof = vol.profile;   // an instance
                if (prof.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var ca))
                { ca.contrast.Override(night ? 6f : 10f); ca.saturation.Override(night ? -12f : 6f); ca.postExposure.Override(night ? .15f : 0f); }
                if (prof.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var bl)) bl.intensity.Override(night ? .35f : .22f);
                if (!prof.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var wb)) wb = prof.Add<UnityEngine.Rendering.Universal.WhiteBalance>();
                wb.active = night; wb.temperature.Override(night ? -12f : 0f);
            }
        }

        /// <summary>The scene's rain (the baked RainFx, if the map has one) to the mission's amount.</summary>
        public static void SetRain(float rain)
        {
            if (rain < 0) return;
            var rf = Object.FindAnyObjectByType<RainFx>(FindObjectsInactive.Include);
            if (rf != null) { rf.amount = rain; rf.gameObject.SetActive(rain > 0); }
        }

        /// <summary>Applies the preset to the scene; returns false when there is nothing to apply it to.</summary>
        public static bool Apply(TodPreset p, int idx, float rain = -1)
        {
            if (p == null) { SetRain(rain); return true; }
            var sun = RenderSettings.sun != null ? RenderSettings.sun : Object.FindAnyObjectByType<Light>();
            if (sun == null) return false;
            float k = LightScale(idx), ka = AmbientScale(idx);
            sun.color = p.sunColor; sun.intensity = p.sun * k; sun.shadowStrength = k < 1f ? 0.72f : 0.9f;
            sun.transform.rotation = Quaternion.LookRotation(-p.SunDirUnity.normalized, Vector3.up);
            var ml = sun.GetComponent<MapLighting>();
            if (ml == null) ml = sun.gameObject.AddComponent<MapLighting>();
            ml.sky = p.hemiSky * p.hemi * 0.5f * ka; ml.equator = (p.hemiSky + p.hemiGround) * 0.5f * p.hemi * ka; ml.ground = p.hemiGround * p.hemi * 0.5f * ka;
            ml.reflections = Mathf.Clamp01(k);
            ml.vmHemi = p.hemiSky; ml.vmHemiI = Mathf.Max(1f, p.hemi * 1.38f * .8f);
            ml.vmKey = p.sunColor; ml.vmKeyI = Mathf.Max(.9f, p.sun * 2.2f * 1.1f);
            ml.vmLight = Mathf.Clamp01(p.sun * 2.2f / 2.6f);
            if (Night(idx)) { ml.vmHemiI *= NightArms; ml.vmKeyI *= NightArms; }
            ml.Apply();
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = p.fog;
            RenderSettings.fogStartDistance = p.far * 0.3f; RenderSettings.fogEndDistance = p.far * (k < .5f ? 4f : 2.4f);
            if (RenderSettings.skybox != null)
            {
                var m = new Material(RenderSettings.skybox);   // an instance: the baked asset stays as it was
                if (m.HasProperty("_Exposure")) m.SetFloat("_Exposure", SkyExposure(idx));
                if (m.HasProperty("_Tint"))
                {
                    Color h = Color.Lerp(p.horizon, p.sky, .3f); float lum = Mathf.Max(.05f, h.r * .2126f + h.g * .7152f + h.b * .0722f);
                    m.SetColor("_Tint", Color.Lerp(new Color(.5f, .5f, .5f), new Color(h.r / lum, h.g / lum, h.b / lum) * .5f, .7f));
                }
                RenderSettings.skybox = m;
            }
            SetRain(rain);
            Post(Night(idx));
            DynamicGI.UpdateEnvironment();
            return true;
        }
    }
}
