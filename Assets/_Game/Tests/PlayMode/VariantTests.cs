// T6.9 — the mission variants: Füzuli's night variant keeps the main mission's layout but has its own time of day (the sun
// dims, the fog changes) and the suppressed rifle; a screenshot is kept for the eye (Temp/variant_night.png).
using System.Collections;
using System.IO;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class VariantTests
    {
        /// <summary>The player camera's frame (rendered into a texture: the editor's game view may not draw while unfocused), its mean
        /// luma (Rec. 709) over a 64×36 grid.</summary>
        static float Luma()
        {
            var cam = Object.FindAnyObjectByType<PlayerController>().cam;
            var rt = RenderTexture.GetTemporary(640, 360, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old;
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(640, 360, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); t.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            double sum = 0; int n = 0;
            for (int y = 0; y < 36; y++) for (int x = 0; x < 64; x++) { var c = t.GetPixel(x * 10, y * 10); sum += .2126 * c.r + .7152 * c.g + .0722 * c.b; n++; }
            Object.Destroy(t); return (float)(sum / n);
        }

        [TearDown] public void Reset() { GameFlow.MissionId = null; }

        [UnityTest, Timeout(600000)]
        public IEnumerator Fuzuli_Night_HasItsOwnLightAndTheSuppressedRifle()
        {
#if UNITY_EDITOR
            const string scene = "Assets/_Game/Maps/fuzuli/fuzuli.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            float dayLight = RenderSettings.sun.intensity; Color dayFog = RenderSettings.fogColor;
            for (int i = 0; i < 30; i++) yield return null;
            float dayLuma = Luma();
            GameFlow.MissionId = "main@night";
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null; GameFlow.MissionId = null;
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            var pc = Object.FindAnyObjectByType<PlayerController>(); var md = Object.FindAnyObjectByType<MissionDirector>();
            Assert.IsNotNull(md); Assert.AreEqual("main@night", md.missionId);
            yield return null; yield return null;
            Assert.Less(RenderSettings.sun.intensity, dayLight * .8f, "gecə işığı gündüzdən az olmalı");
            Assert.IsTrue(pc.Gun.Guns[0].Suppressed, "gecə: səsboğuculu tüfəng"); Assert.AreEqual(24, pc.Gun.Guns[0].Noise);
            Assert.AreEqual(6, md.Runner.Total);
            for (int i = 0; i < 30; i++) yield return null;
            float nightLuma = Luma();
            Debug.Log($"[BQ-SHOT] luma: gündüz {dayLuma:0.000}, gecə {nightLuma:0.000}");
            Assert.Less(nightLuma, dayLuma * .75f, "gecə kadrı gündüzdən kifayət qədər qaranlıq deyil");
            ScreenCapture.CaptureScreenshot("Temp/variant_night.png");
            yield return null; yield return null;
        }
    }
}
