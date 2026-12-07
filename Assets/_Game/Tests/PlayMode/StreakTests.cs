// The kill streaks and the final-kill camera in Füzuli: five kills mark the enemies around (the drone), ten add an air strike
// (one more [B] strike); the kill camera slows time to 1/5 for 2 s, keeps a frame and gives the time back.
using System.Collections;
using System.IO;
using System.Linq;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class StreakTests
    {
        [SetUp] public void Keep() => PrefsGuard.Save();
        [TearDown] public void Back() { PrefsGuard.Restore(); Time.timeScale = 1; }

        [UnityTest, Timeout(300000)]
        public IEnumerator Fuzuli_Streak_DroneMarks_AirStrike_KillCam()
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
            pc.useSimulated = true; pc.simulated = new BQ.Core.Player.MotorInput { CanAim = true, CanFire = true };
            yield return null; pc.Motor.InvulnUntil = 1e9;
            int left0 = DroneStrike.Left;
            foreach (var u in md.Runner.Units) md.Runner.SpawnGroup(md, u.Group);   // every group in the world (they come as the player nears)
            yield return null;
            var alive = Soldier.All.Where(s => s != null && !s.Dead && s.gameObject.activeInHierarchy).ToList();
            Assume.That(alive.Count, Is.GreaterThanOrEqualTo(11), "az əsgər");
            for (int i = 0; i < 5; i++) { alive[i].Damage(100000, alive[i].transform.position + Vector3.forward, null); yield return null; }
            yield return null;
            Assert.AreEqual(5, md.Streak.N); Assert.Greater(md.Streak.UavT, 0, "PUA kəşfiyyatı başlamadı");
            pc.Spawn(alive[5].transform.position + Vector3.right * 20, 0); pc.Motor.InvulnUntil = 1e9; yield return null;
            Assert.IsTrue(md.IsRevealed(alive[5]), "yaxındakı düşmən işarələnmədi");
            for (int i = 5; i < 10; i++) { alive[i].Damage(100000, alive[i].transform.position + Vector3.forward, null); yield return null; }
            yield return null;
            Assert.AreEqual(1, DroneStrike.AirLeft, "10 seriya: hava zərbəsi"); Assert.AreEqual(left0, DroneStrike.Left);

            // the kill camera
            KillCam.Play(alive[10].transform.position, pc.transform.position);
            Assert.IsTrue(KillCam.Active); Assert.AreEqual(.2f, Time.timeScale, .001f);
            float t0 = Time.realtimeSinceStartup; while (KillCam.Active && Time.realtimeSinceStartup - t0 < 10) yield return null;
            Assert.IsFalse(KillCam.Active); Assert.AreEqual(1f, Time.timeScale, .001f);
            yield return null; yield return null;
            Assert.IsNotNull(KillCam.LastShot); Assert.IsTrue(File.Exists(KillCam.LastShot), "son vuruş kadrı saxlanmadı");
        }
    }
}
