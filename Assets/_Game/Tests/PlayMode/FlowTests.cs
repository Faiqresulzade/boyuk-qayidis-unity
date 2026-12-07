// T6.9 — the way into a mission: the Boot scene's menu, the brief of a map, START → the loading screen (the bar moving) → the
// map's scene with its mission running. (Private steps called by reflection: the test drives what a click would.)
using System.Collections;
using System.IO;
using System.Reflection;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class FlowTests
    {
        [SetUp] public void Keep() => PrefsGuard.Save();
        [TearDown] public void Back() { PrefsGuard.Restore(); GameFlow.MissionId = null; }

        [UnityTest, Timeout(300000)]
        public IEnumerator Menu_Brief_Start_LoadingScreen_Mission()
        {
#if UNITY_EDITOR
            const string boot = "Assets/_Game/Scenes/Boot.unity";
            if (!File.Exists(boot)) Assert.Ignore("Boot yoxdur");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(boot, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null;
            var gf = Object.FindAnyObjectByType<GameFlow>(); Assert.IsNotNull(gf);
            var map = gf.catalog.maps.Find(m => m != null && m.id == "fuzuli"); Assert.IsNotNull(map);
            var bf = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(GameFlow).GetMethod("OpenBrief", bf).Invoke(gf, new object[] { map });
            yield return null;
            typeof(GameFlow).GetMethod("StartMission", bf).Invoke(gf, null);
            yield return null; yield return null;
            Assert.IsTrue(gf.Loading, "yükləmə ekranı açılmadı");
            ScreenCapture.CaptureScreenshot("Temp/loading.png");
            float t0 = Time.realtimeSinceStartup;
            while (Object.FindAnyObjectByType<MissionDirector>() == null && Time.realtimeSinceStartup - t0 < 180) yield return null;
            var md = Object.FindAnyObjectByType<MissionDirector>(); Assert.IsNotNull(md, "missiya səhnəsi yüklənmədi");
            yield return null; yield return null;
            Assert.IsNotNull(md.Runner); Assert.AreEqual("main", md.missionId);
        }
    }
}
