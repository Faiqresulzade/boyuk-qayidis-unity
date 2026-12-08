// B1 / T4.6 — the base weapons in Füzuli: the map's three RPG rockets in the launcher slot, an RPG round at a soldier 30 m off
// kills him (the rocket flies, the blast), a PKM taken from a fallen machine gunner's loot goes into the primary slot (tap 1 again)
// with the shared 7.62 and shows its stand-in instead of the AK (frames in Temp/weapon_*.png).
using System.Collections;
using System.IO;
using System.Linq;
using BQ.Core.Mission;
using BQ.Core.Player;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class WeaponTests
    {
        [SetUp] public void Keep() => PrefsGuard.Save();
        [TearDown] public void Back() => PrefsGuard.Restore();

        static void AimAt(PlayerController pc, Vector3 at)
        {
            var m = pc.Motor; MapRuntime.ToOld(at, out double x, out double y, out double z);
            double dx = x - m.HeadX, dy = y - m.HeadY, dz = z - m.HeadZ, h = System.Math.Sqrt(dx * dx + dz * dz);
            m.Yaw = System.Math.Atan2(-dx, -dz); m.Pitch = System.Math.Atan2(dy, h);
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Rpg_Kills_Pkm_TakenAndShown()
        {
#if UNITY_EDITOR
            string scene = "Assets/_Game/Maps/fuzuli/fuzuli.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.useSimulated = true; pc.simulated = new MotorInput { CanAim = true, CanFire = true };
            yield return null; pc.Motor.InvulnUntil = 1e9;
            var g = pc.Gun;
            Assert.AreEqual(4, g.Guns.Length); Assert.AreEqual("rpg", g.Guns[2].Id);
            Assert.AreEqual(3, g.Ammo[2].Mag + g.Ammo[2].Reserve, "Füzulinin 3 raketi");

            // a soldier on open ground, the player 30 m from him with the RPG
            var so = Soldier.All.Where(s => s != null && !s.Dead && s.isActiveAndEnabled && float.IsNaN(s.fixedY)).OrderBy(s => Vector3.Distance(s.transform.position, pc.transform.position)).First();
            var at = so.transform.position; var w = pc.map.World; Vector3 stand = default; bool found = false;
            for (int k = 0; k < 24 && !found; k++)
            {
                var c = at + Quaternion.Euler(0, k * 15, 0) * Vector3.forward * 30; MapRuntime.ToOld(c, out double cx, out _, out double cz); double gy = w.Ground(cx, cz);
                MapRuntime.ToOld(at, out double sx, out double sy, out double sz);
                if (!w.Blocked(cx, gy + 1.6, cz, sx, sy + 1.2, sz) && !w.Water(cx, cz)) { stand = MapRuntime.ToUnity(cx, gy, cz); found = true; }
            }
            Assert.IsTrue(found, "açıq yer tapılmadı");
            if (EnemyDirector.Current != null) EnemyDirector.Current.aiEnabled = false;   // he stands still for the shot
            pc.Spawn(stand, 0); pc.Motor.InvulnUntil = 1e9; yield return null;
            g.SwitchTo(pc.Motor, 2); float t0 = Time.realtimeSinceStartup; while (g.SwitchT > 0 && Time.realtimeSinceStartup - t0 < 20) { AimAt(pc, at + Vector3.up * 1.1f); yield return null; }
            Assert.AreEqual(2, g.Wi);
            for (int i = 0; i < 4; i++) { AimAt(pc, at + Vector3.up * 1.1f); yield return null; }
            ScreenCapture.CaptureScreenshot("Temp/weapon_rpg.png"); yield return null;
            pc.simulated = new MotorInput { CanAim = true, CanFire = true, Fire = true }; AimAt(pc, at + Vector3.up * 1.1f); yield return null;
            pc.simulated = new MotorInput { CanAim = true, CanFire = true };
            Assert.AreEqual(2, g.Ammo[2].Mag + g.Ammo[2].Reserve, "raket getmədi");
            t0 = Time.realtimeSinceStartup; while (!so.Dead && Time.realtimeSinceStartup - t0 < 30) yield return null;
            Assert.IsTrue(so.Dead, "RPG əsgəri öldürmədi");

            // a machine gunner's loot: the PKM and 7.62 into the slots
            var c2 = Crate.ForCorpse("mg", 0, 0, () => .5);
            var got = c2.TakeInto(g, pc.Nades, Arsenal.Get);
            Debug.Log("[BQ-WPN] götürüldü: " + string.Join(", ", got));
            Assert.AreEqual(2, g.Prim.Count, "PKM götürülmədi"); Assert.Greater(g.Pools["762"].Reserve, 0);
            g.SwitchTo(pc.Motor, 0); t0 = Time.realtimeSinceStartup; while (g.SwitchT > 0 && Time.realtimeSinceStartup - t0 < 20) yield return null;
            Assert.IsTrue(g.CyclePrimary(pc.Motor)); Assert.AreEqual("PKM pulemyotu", g.Gun.Name);
            for (int i = 0; i < 30; i++) yield return null;
            var stand2 = pc.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "StandIn_mg");
            Assert.IsNotNull(stand2, "PKM-in kub əvəzedicisi yoxdur");
            ScreenCapture.CaptureScreenshot("Temp/weapon_pkm_tps.png"); yield return null; yield return null;
            pc.SetView(false); for (int i = 0; i < 20; i++) yield return null;
            ScreenCapture.CaptureScreenshot("Temp/weapon_pkm_fps.png"); yield return null; yield return null;
            pc.SetView(true);
            if (EnemyDirector.Current != null) EnemyDirector.Current.aiEnabled = true;
        }
    }
}
