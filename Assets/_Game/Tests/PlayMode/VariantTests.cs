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
            for (int i = 0; i < 60; i++) yield return null;
            ScreenCapture.CaptureScreenshot("Temp/variant_night.png");
            yield return null; yield return null;
        }
    }
}
