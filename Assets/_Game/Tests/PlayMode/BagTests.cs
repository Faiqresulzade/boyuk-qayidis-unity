// A5 / T4.8 — the bag in Füzuli: standing 2 m from a supply crate, the bag lists it under "Yaxınlıqda"; taking one item moves it
// into the pockets (and the reserve grows); the game holds still while the bag is open and runs again after.
using System.Collections;
using System.IO;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class BagTests
    {
        [SetUp] public void Keep() => PrefsGuard.Save();
        [TearDown] public void Back() { PrefsGuard.Restore(); Time.timeScale = 1; }

        [UnityTest, Timeout(300000)]
        public IEnumerator Fuzuli_Bag_NearbyCrate_TakeOne()
        {
#if UNITY_EDITOR
            const string scene = "Assets/_Game/Maps/fuzuli/fuzuli.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null;
            var pc = Object.FindAnyObjectByType<PlayerController>(); var hud = Object.FindAnyObjectByType<Hud>(); var cl = Object.FindAnyObjectByType<CrateLayer>();
            yield return null; pc.Motor.InvulnUntil = 1e9;
            var (c, _) = cl.Crates[0];
            pc.Gun.Ammo[0].Reserve = 10;
            pc.Spawn(MapRuntime.ToUnity(c.X + 2, 0, c.Z), 0); pc.Motor.InvulnUntil = 1e9;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(cl.Nearby().Count, Is.GreaterThan(0), "qutu yaxında sayılmır");
            hud.ToggleBag(); yield return null;
            Assert.IsTrue(Hud.BagOpen); Assert.AreEqual(0f, Time.timeScale);
            int items0 = c.Items.Count; Assert.IsTrue(hud.BagTakeFirst(), "götürüləcək sətir yoxdur");
            Assert.That(hud.BagTaken.Count, Is.EqualTo(1)); Assert.That(c.Items.Count, Is.LessThanOrEqualTo(items0));
            Assert.That(pc.Gun.Ammo[0].Reserve, Is.GreaterThan(10), "ilk sətir 5.45 idi, ehtiyat artmadı");
            ScreenCapture.CaptureScreenshot("Temp/bag.png"); yield return null; yield return null;
            hud.ToggleBag(); yield return null;
            Assert.IsFalse(Hud.BagOpen); Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
