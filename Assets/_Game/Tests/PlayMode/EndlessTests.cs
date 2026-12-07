// T6.2 — the endless mission in Füzuli: the waves come from the ring around the zone, each beaten wave brings the next (and the
// resupply), and a dead player ends the run (the failure screen's "YENİDƏN CƏHD ET" starts it over with no wave soldier left).
using System.Collections;
using System.IO;
using System.Linq;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class EndlessTests
    {
        [SetUp] public void Keep() => PrefsGuard.Save();
        [TearDown] public void Reset() { GameFlow.MissionId = null; PrefsGuard.Restore(); }

        [UnityTest, Timeout(900000)]
        public IEnumerator Fuzuli_Endless_WavesThenTheRunEnds()
        {
#if UNITY_EDITOR
            const string scene = "Assets/_Game/Maps/fuzuli/fuzuli.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur");
            GameFlow.MissionId = "endless";
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null; GameFlow.MissionId = null;
            var pc = Object.FindAnyObjectByType<PlayerController>(); var md = Object.FindAnyObjectByType<MissionDirector>();
            Assert.IsNotNull(md); Assert.IsNotNull(md.Runner); Assert.AreEqual("endless", (string)md.Runner.Stage["type"]);
            pc.useSimulated = true; pc.simulated = new BQ.Core.Player.MotorInput { CanAim = true, CanFire = true };
            yield return null; Assert.IsTrue(pc.Spawned); pc.Motor.InvulnUntil = 1e9;
            var r = md.Runner; float t0 = Time.realtimeSinceStartup; int seen = 0;
            while (r.EndlessWave < 2 && Time.realtimeSinceStartup - t0 < 240)
            {
                var w = Soldier.All.Where(s => s != null && !s.Dead && s.wave).ToList(); seen = System.Math.Max(seen, w.Count);
                if (r.EndlessQueue == 0) foreach (var s in w) s.Damage(100000, s.transform.position + Vector3.forward, null);
                pc.Motor.InvulnUntil = 1e9; yield return null;
            }
            Assert.GreaterOrEqual(r.EndlessWave, 2, "ikinci dalğa gəlmədi");
            Assert.Greater(seen, 0, "dalğa əsgəri doğulmadı");
            // down: the run is over
            pc.Motor.InvulnUntil = 0; pc.Motor.TakeDamage(1e6, null, true);
            for (int i = 0; i < 10 && !r.IsFailed; i++) yield return null;
            Assert.IsTrue(r.IsFailed, "oyunçu yıxıldı, qaçış bitmədi"); StringAssert.Contains("dəf edildi", r.FailText);
            md.Retry(); yield return null;
            Assert.IsFalse(r.IsFailed); Assert.AreEqual(0, r.EndlessWave); Assert.AreEqual(0, Soldier.All.Count(s => s != null && !s.Dead && s.wave));
        }
    }
}
