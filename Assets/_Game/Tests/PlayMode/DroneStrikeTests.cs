// T6.8 — the PUA strike in Füzuli: too close is refused, a strike on a soldier's spot kills him (and a far one is untouched),
// the input is dead while the drone is up, the view returns after the blast, and no strikes left refuses.
using System.Collections;
using System.IO;
using System.Linq;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class DroneStrikeTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator Strike_KillsTheSoldierUnderIt()
        {
#if UNITY_EDITOR
            string scene = "Assets/_Game/Maps/fuzuli/fuzuli.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null;
            var pc = Object.FindAnyObjectByType<PlayerController>(); var ds = Object.FindAnyObjectByType<DroneStrike>();
            Assert.IsNotNull(ds, "DroneStrike yoxdur");
            pc.useSimulated = true; pc.simulated = new BQ.Core.Player.MotorInput { CanAim = true, CanFire = true };
            yield return null; Assert.IsTrue(pc.Spawned); pc.Motor.InvulnUntil = 1e9;
            var alive = Soldier.All.Where(s => s != null && !s.Dead).ToList(); Assert.Greater(alive.Count, 3);
            var victim = alive[0]; var far = alive.OrderByDescending(s => Vector3.Distance(s.transform.position, victim.transform.position)).First();
            Assert.Greater(Vector3.Distance(far.transform.position, victim.transform.position), 25f, "ikinci əsgər uzaq deyil");
            // the player far from the victim, so the strike is allowed
            Vector3 vp = victim.transform.position; var back = (far.transform.position - vp).normalized;
            Vector3 pp = vp + new Vector3(back.x, 0, back.z) * 32f;
            pc.Spawn(pp, 0); pc.Motor.InvulnUntil = 1e9; yield return null;

            ds.Enter(); Assert.IsTrue(DroneStrike.Active);
            double X(Vector3 u) => u.x; double Z(Vector3 u) => -u.z;
            ds.Aim(pc.Motor.X, pc.Motor.Z); Assert.IsFalse(ds.Fire(), "özünə zərbə qəbul edildi"); Assert.AreEqual(1, DroneStrike.Left);
            ds.Aim(X(vp), Z(vp)); Assert.IsTrue(ds.Fire()); Assert.AreEqual(0, DroneStrike.Left);
            var t0 = Time.realtimeSinceStartup;
            while (!victim.Dead && Time.realtimeSinceStartup - t0 < 90) yield return null;
            Assert.IsTrue(victim.Dead, "zərbə əsgəri öldürmədi");
            Assert.IsFalse(far.Dead, "uzaq əsgərə zərər dəydi");
            t0 = Time.realtimeSinceStartup; while (DroneStrike.Active && Time.realtimeSinceStartup - t0 < 60) yield return null;
            Assert.IsFalse(DroneStrike.Active, "görünüş qayıtmadı");
            ds.Enter(); Assert.IsFalse(DroneStrike.Active, "zərbə qalmayıb, amma PUA açıldı");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Artillery_SixShells_NotTooClose()
        {
#if UNITY_EDITOR
            string scene = "Assets/_Game/Maps/fuzuli/fuzuli.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null;
            var pc = Object.FindAnyObjectByType<PlayerController>(); var ds = Object.FindAnyObjectByType<DroneStrike>();
            pc.useSimulated = true; pc.simulated = new BQ.Core.Player.MotorInput { CanAim = true, CanFire = true };
            yield return null; pc.Motor.InvulnUntil = 1e9;
            ds.Enter(true); Assert.IsFalse(DroneStrike.Active, "zərbə yoxdur, amma açıldı");
            DroneStrike.ArtyLeft = 1; ds.Enter(true); Assert.IsTrue(DroneStrike.Active); Assert.IsTrue(DroneStrike.ArtMode);
            ds.Aim(pc.Motor.X + 10, pc.Motor.Z); Assert.IsFalse(ds.Fire(), "30 m-dən yaxın qəbul edildi");
            ds.Aim(pc.Motor.X + 60, pc.Motor.Z); Assert.IsTrue(ds.Fire()); Assert.AreEqual(0, DroneStrike.ArtyLeft); Assert.IsTrue(ds.ArtyFiring);
            float t0 = Time.realtimeSinceStartup; while ((ds.ArtyFiring || DroneStrike.Active) && Time.realtimeSinceStartup - t0 < 120) yield return null;
            Assert.IsFalse(ds.ArtyFiring, "mərmilər düşmədi"); Assert.IsFalse(DroneStrike.Active, "görünüş qayıtmadı");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AirStrike_AlongTheLineOfSight()
        {
#if UNITY_EDITOR
            string scene = "Assets/_Game/Maps/fuzuli/fuzuli.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur");
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null;
            var pc = Object.FindAnyObjectByType<PlayerController>(); var ds = Object.FindAnyObjectByType<DroneStrike>();
            pc.useSimulated = true; pc.simulated = new BQ.Core.Player.MotorInput { CanAim = true, CanFire = true };
            yield return null; pc.Motor.InvulnUntil = 1e9;
            var victim = Soldier.All.First(s => s != null && !s.Dead && s.gameObject.activeInHierarchy);
            MapRuntime.ToOld(victim.transform.position, out double ex, out double ey, out double ez);
            var m = pc.Motor;
            DroneStrike.AirLeft = 1;
            // too close: 12 m
            pc.Spawn(MapRuntime.ToUnity(ex + 12, 0, ez), 0); m.InvulnUntil = 1e9; yield return null;
            LookAt(m, ex, ey + .05, ez); Assert.IsFalse(ds.Air(), "25 m-dən yaxın qəbul edildi"); Assert.AreEqual(1, DroneStrike.AirLeft);
            // 45 m off, the crosshair on his feet
            pc.Spawn(MapRuntime.ToUnity(ex + 45, 0, ez), 0); m.InvulnUntil = 1e9; yield return null;
            LookAt(m, ex, ey + .05, ez); Assert.IsTrue(ds.Air(), "hava zərbəsi qəbul edilmədi"); Assert.AreEqual(0, DroneStrike.AirLeft); Assert.IsTrue(ds.AirInbound);
            float t0 = Time.realtimeSinceStartup; while (ds.AirInbound && Time.realtimeSinceStartup - t0 < 90) yield return null;
            Assert.IsFalse(ds.AirInbound, "bombalar düşmədi"); Assert.IsTrue(victim.Dead, "xətt üzərindəki düşmən sağ qaldı");
        }

        static void LookAt(BQ.Core.Player.PlayerMotor m, double tx, double ty, double tz)
        {
            double dx = tx - m.HeadX, dy = ty - m.HeadY, dz = tz - m.HeadZ;
            m.Yaw = System.Math.Atan2(-dx, -dz); m.Pitch = System.Math.Atan2(dy, System.Math.Sqrt(dx * dx + dz * dz));
        }
    }
}
