// K4 / A9 — touch auto-fire: with the touch controls on and the crosshair resting on an enemy, the rifle fires by itself (and
// not with the setting off). The player is put 25 m from a soldier and turned to his chest.
using System.Collections;
using System.IO;
using System.Linq;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class AutoFireTests
    {
        int saved;
        [SetUp] public void Keep() { PrefsGuard.Save(); saved = PlayerPrefs.GetInt(GameSettings.KAuto, 1); }
        [TearDown] public void Back() { PrefsGuard.Restore(); PlayerPrefs.SetInt(GameSettings.KAuto, saved); }

        [UnityTest, Timeout(300000)]
        public IEnumerator Touch_AutoFire_OnEnemy()
        {
#if UNITY_EDITOR
            const string scene = "Assets/_Game/Maps/fuzuli/fuzuli.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null;
            var pc = Object.FindAnyObjectByType<PlayerController>(); var md = Object.FindAnyObjectByType<MissionDirector>();
            yield return null; pc.Motor.InvulnUntil = 1e9;
            pc.touch.Show();
            var so = Soldier.All.First(s => s != null && !s.Dead && s.gameObject.activeInHierarchy);
            MapRuntime.ToOld(so.transform.position, out double ex, out double ey, out double ez);
            // 25 m off on the open side (try eight directions for a clear line)
            bool ok = false;
            for (int k = 0; k < 8 && !ok; k++)
            {
                double a = k * System.Math.PI / 4, px = ex + System.Math.Cos(a) * 25, pz = ez + System.Math.Sin(a) * 25;
                pc.Spawn(MapRuntime.ToUnity(px, 0, pz), 0); pc.Motor.InvulnUntil = 1e9; yield return null;
                var m = pc.Motor; double dx = ex - m.HeadX, dy = ey + 1.25 - m.HeadY, dz = ez - m.HeadZ, h = System.Math.Sqrt(dx * dx + dz * dz);
                m.Yaw = System.Math.Atan2(-dx, -dz); m.Pitch = System.Math.Atan2(dy, h);
                for (int i = 0; i < 6; i++) { m.Yaw = System.Math.Atan2(-dx, -dz); m.Pitch = System.Math.Atan2(dy, h); yield return null; }
                ok = pc.AimOnEnemy;
            }
            Assert.IsTrue(ok, "nişan düşmənin üstündə deyil (açıq xətt tapılmadı)");
            int mag0 = pc.Gun.Am.Mag;
            for (int i = 0; i < 20; i++) yield return null;
            Assert.Less(pc.Gun.Am.Mag, mag0, "avto-atəş atmadı");
        }
    }
}
