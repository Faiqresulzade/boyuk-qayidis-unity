// T5.4 — the player's squad in Füzuli: four mates on their slots behind the player, QAL keeps them where they stood while the
// player walks off, HÜC sends them to the point the player looks at, they fire at an alerted group in sight, a downed mate is
// revived with a medkit; the brief's size (bq_squadn 2 / 4, an opened 6–10 for one map only).
using System.Collections;
using System.IO;
using System.Linq;
using BQ.Core.Ai;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class SquadTests
    {
        int keptN; bool hadN;
        [SetUp] public void Keep() { PrefsGuard.Save(); hadN = PlayerPrefs.HasKey(GameFlow.KSquadN); keptN = PlayerPrefs.GetInt(GameFlow.KSquadN, 4); }
        [TearDown]
        public void Back()
        {
            PrefsGuard.Restore(); SquadLayer.ForceSize = -1; GameFlow.PaidN = 0; GameFlow.PaidKey = null;
            if (hadN) PlayerPrefs.SetInt(GameFlow.KSquadN, keptN); else PlayerPrefs.DeleteKey(GameFlow.KSquadN);
        }

        /// <summary>Waits until the squad's own clock (the game clock, ≤ .05 s a frame) has run secs — an unfocused editor runs few frames.</summary>
        static IEnumerator Run(SquadLayer L, double secs) { double t = L.Time; float r = Time.realtimeSinceStartup; while (L.Time - t < secs && Time.realtimeSinceStartup - r < 300) yield return null; }

        static double D(PlayerSquad.Member a, double x, double z) => System.Math.Sqrt((a.X - x) * (a.X - x) + (a.Z - z) * (a.Z - z));

        [Test]
        public void BriefSize_Kept2or4_WideOnlyForItsMap()
        {
            PlayerPrefs.SetInt(GameFlow.KSquadN, 2); Assert.AreEqual(2, GameFlow.SquadN("fuzuli"));
            PlayerPrefs.SetInt(GameFlow.KSquadN, 4); Assert.AreEqual(4, GameFlow.SquadN("fuzuli"));
            GameFlow.PaidKey = "fuzuli"; GameFlow.PaidN = 8;
            Assert.AreEqual(8, GameFlow.SquadN("fuzuli")); Assert.AreEqual(4, GameFlow.SquadN("shusha"));
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator Squad_Follows_Holds_Attacks_Fights_Revives()
        {
#if UNITY_EDITOR
            string scene = "Assets/_Game/Maps/fuzuli/fuzuli.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur");
            SquadLayer.ForceSize = 4;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            pc.useSimulated = true; pc.simulated = new BQ.Core.Player.MotorInput { CanAim = true, CanFire = false };
            float t0 = Time.realtimeSinceStartup;
            while ((SquadLayer.Current == null || SquadLayer.Current.Squad == null) && Time.realtimeSinceStartup - t0 < 30) yield return null;
            var L = SquadLayer.Current; Assert.IsNotNull(L, "SquadLayer yoxdur"); var sq = L.Squad; Assert.IsNotNull(sq, "dəstə qurulmadı");
            pc.Motor.InvulnUntil = 1e9;
            Assert.AreEqual(4, sq.M.Count);
            Assert.AreEqual(4, L.transform.Cast<Transform>().Count(t => t.name.StartsWith("Mate_")), "bədənlər yoxdur");
            yield return Run(L, 1.5);
            foreach (var a in sq.M) Assert.Less(D(a, pc.Motor.X, pc.Motor.Z), 14, a.Name + " oyunçunun yanında deyil");

            // QAL: the player walks 25 m away, the mates stay
            Assert.IsTrue(L.Order()); Assert.AreEqual("hold", sq.OrderKey);
            var held = sq.M.Select(a => (a.X, a.Z)).ToArray();
            var p0 = pc.transform.position; double yaw = pc.Motor.Yaw;
            pc.Spawn(p0 + new Vector3(18, 0, 18), 0); pc.Motor.InvulnUntil = 1e9;
            yield return Run(L, 3);
            for (int i = 0; i < 4; i++) if (!sq.M[i].Dead) Assert.Less(D(sq.M[i], held[i].X, held[i].Z), 1.5, sq.M[i].Name + " QAL əmrində yerini dəyişdi");

            // HÜC: the point the player looks at; they go there
            Assert.IsTrue(L.Order()); Assert.AreEqual("attack", sq.OrderKey);
            double cx = sq.Ord.Cx, cz = sq.Ord.Cz;
            double before = sq.M.Where(a => !a.Dead).Average(a => D(a, cx, cz));
            yield return Run(L, 20);
            double after = sq.M.Where(a => !a.Dead).Average(a => D(a, cx, cz));
            Debug.Log($"[BQ-SQ-TEST] hücum nöqtəsinə orta məsafə: {before:0.0} → {after:0.0} m · " + string.Join(", ", sq.M.Select((a, i) => $"{a.Name} {D(a, sq.Ord.Pts[i][0], sq.Ord.Pts[i][1]):0.0}")));
            Assert.Less(after, 8, "HÜC nöqtəsinə getmədilər");
            Assert.IsTrue(L.Order()); Assert.AreEqual("follow", sq.OrderKey);

            // the fight: the player 30 m from a soldier he can see, the soldier's group alerted
            var dir = Object.FindAnyObjectByType<EnemyDirector>();
            Soldier target = null; Vector3 stand = default;
            foreach (var so in Soldier.All.Where(s => s != null && !s.Dead && s.isActiveAndEnabled && float.IsNaN(s.fixedY)))
            {
                MapRuntime.ToOld(so.transform.position, out double sx, out double sy, out double sz);
                for (int k = 0; k < 16 && target == null; k++)
                {
                    double an = k / 16.0 * System.Math.PI * 2, px = sx + System.Math.Cos(an) * 30, pz = sz + System.Math.Sin(an) * 30;
                    if (!L.Free(px, pz)) continue;
                    double gy = L.Ground(px, pz);
                    if (!L.Blocked(px, gy + 1.45, pz, sx, sy + 1.4, sz)) { target = so; stand = MapRuntime.ToUnity(px, gy, pz); }
                }
                if (target != null) break;
            }
            Assert.IsNotNull(target, "görünən əsgər tapılmadı");
            var look = target.transform.position - stand; look.y = 0;
            pc.Spawn(stand, Quaternion.LookRotation(look).eulerAngles.y); pc.Motor.InvulnUntil = 1e9;
            yield return null;
            sq.Regroup(L);
            int shots = 0; sq.Fired += (a, t, mz, end, hit, dmg) => shots++;
            dir.Alert(target.group);
            t0 = Time.realtimeSinceStartup;
            double c0 = L.Time; while (shots < 3 && L.Time - c0 < 40 && Time.realtimeSinceStartup - t0 < 300) yield return null;
            Debug.Log($"[BQ-SQ-TEST] dəstə atəşi: {shots}, hədəf öldü: {target.Dead}");
            Assert.GreaterOrEqual(shots, 3, "dəstə döyüşdə atəş açmadı");

            // down and revived: a medkit, back at 50 hp
            var m = sq.M.First(a => !a.Dead);
            sq.Hurt(L, m, 500); Assert.IsTrue(m.Down);
            pc.Spawn(MapRuntime.ToUnity(m.X + 3, m.Y, m.Z), -90); pc.Motor.InvulnUntil = 1e9;   // facing him (old −x is Unity −x)
            yield return null;
            Assert.AreSame(m, sq.DownNear(L));
            yield return null; yield return null;
            Assert.IsTrue(Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None).Any(t => t.name.StartsWith("mx") && t.text == "✚"), "minimapda ✚ yoxdur");   // Hud.Squad
            ScreenCapture.CaptureScreenshot("Temp/squad_down.png"); yield return null; yield return null;
            int kits = pc.medkits = 2;
            L.RevivePlayerMate(m);
            Assert.IsFalse(m.Dead); Assert.AreEqual(50, m.Hp, 1e-6); Assert.AreEqual(kits - 1, pc.medkits);
        }
    }
}
