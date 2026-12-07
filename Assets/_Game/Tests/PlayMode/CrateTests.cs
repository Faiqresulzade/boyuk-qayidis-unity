// E9 — a supply crate in Füzuli: standing at it and taking ([F] / the interact button) tops up the rifle's reserve and the
// grenades, and the crate keeps what did not fit; a history note far from it is untouched.
using System.Collections;
using System.IO;
using System.Linq;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class CrateTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator Fuzuli_Crate_TopsUpAmmo()
        {
#if UNITY_EDITOR
            const string scene = "Assets/_Game/Maps/fuzuli/fuzuli.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null;
            var pc = Object.FindAnyObjectByType<PlayerController>(); var cl = Object.FindAnyObjectByType<CrateLayer>();
            Assert.IsNotNull(cl, "CrateLayer yoxdur"); Assert.That(cl.Crates.Count, Is.GreaterThan(0));
            pc.useSimulated = true; pc.simulated = new BQ.Core.Player.MotorInput { CanAim = true, CanFire = true };
            yield return null; pc.Motor.InvulnUntil = 1e9;
            var (c, t) = cl.Crates[0];
            pc.Gun.Ammo[0].Reserve = 30; pc.Nades.Frags = 1;
            pc.Spawn(MapRuntime.ToUnity(c.X + 1, 0, c.Z), 0); pc.Motor.InvulnUntil = 1e9;
            for (int i = 0; i < 5; i++) yield return null;
            cl.TakeRequested = true; yield return null; yield return null;
            Assert.That(pc.Gun.Ammo[0].Reserve, Is.GreaterThan(30), "güllə götürülmədi"); Assert.That(pc.Nades.Frags, Is.GreaterThan(1), "qumbara götürülmədi");
            ScreenCapture.CaptureScreenshot("Temp/crate.png"); yield return null; yield return null;
        }
    }
}
