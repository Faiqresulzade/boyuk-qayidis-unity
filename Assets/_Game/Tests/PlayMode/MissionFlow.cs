// T6.2 — a main mission played through stage by stage in its scene, the way the tour does not (the tour only walks and
// shoots): each stage is finished by what the stage asks — the minefield by reaching its exit, a clear stage by clearing its
// group, a destroy stage by planting the explosives, a raise stage by raising the flag — and the last one ends in the win
// screen. Fails with the stage that stopped. (The player is invulnerable and teleports: this checks the mission's own flow,
// the scene's spawning, the explosives, the HUD's end screen — not the fighting.)
using System.Collections;
using System.IO;
using System.Linq;
using BQ.Gameplay;
using NUnit.Framework;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class MissionFlow
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator Fuzuli_Main_AllStagesToTheWin() => Play("fuzuli");

        [UnityTest, Timeout(900000)]
        public IEnumerator Shusha_Main_AllStagesToTheWin() => Play("shusha");
        [UnityTest, Timeout(900000)]
        public IEnumerator Fuzuli_Xett_StealthDepot() => Play("fuzuli", "xett");

        [UnityTest, Timeout(900000)]
        public IEnumerator Shusha_Gece_TwoStealthDepots() => Play("shusha", "gece");

        [UnityTest, Timeout(900000)]
        public IEnumerator Shusha_Vaqif_Rescue() => Play("shusha", "vaqif");

        [UnityTest, Timeout(900000)]
        public IEnumerator Fuzuli_Qrad_ReconDestroyDefend() => Play("fuzuli", "qrad");

        [UnityTest, Timeout(900000)]
        public IEnumerator Fuzuli_Karvan_Overwatch() => Play("fuzuli", "karvan");

        [UnityTest, Timeout(900000)]
        public IEnumerator Murovdag_Main_AllStagesToTheWin() => Play("murovdag");

        [UnityTest, Timeout(900000)]
        public IEnumerator Murovdag_Eks_ReconHoldRescue() => Play("murovdag", "eks");

        [UnityTest, Timeout(900000)]
        public IEnumerator Murovdag_Yargan_Stealth() => Play("murovdag", "yargan");

        [SetUp] public void Keep() => PrefsGuard.Save();
        [TearDown] public void Reset() { GameFlow.MissionId = null; PrefsGuard.Restore(); }

        internal static IEnumerator Play(string map, string mission = null)
        {
            GameFlow.MissionId = mission;
#if UNITY_EDITOR
            string scene = $"Assets/_Game/Maps/{map}/{map}.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur: " + scene);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            yield return null; yield return null; GameFlow.MissionId = null;
            var pc = Object.FindAnyObjectByType<PlayerController>(); var md = Object.FindAnyObjectByType<MissionDirector>(); var hud = Object.FindAnyObjectByType<Hud>();
            Assert.IsNotNull(pc); Assert.IsNotNull(md, "missiya yoxdur"); Assert.IsNotNull(md.Runner);
            pc.useSimulated = true; pc.simulated = new BQ.Core.Player.MotorInput { CanAim = true, CanFire = true };
            yield return null;
            Assert.IsTrue(pc.Spawned); pc.Motor.InvulnUntil = 1e9;
            var r = md.Runner; string log = "";
            int guard = 0;
            while (!r.Victory && guard++ < 40)
            {
                int idx = r.StageIdx; var st = r.Stage; string type = (string)st["type"] ?? "clear", id = (string)st["id"];
                float t0 = Time.realtimeSinceStartup; int g = (int?)st["group"] ?? 0;
                // the stage's own way
                if (type == "minefield")
                {
                    var ex = (JObject)st["exit"];
                    Assert.IsNotNull(r.Mines, id + ": mina yoxdur");
                    pc.Spawn(MapRuntime.ToUnity((double)ex["x"], 0, (double)ex["z"]), 0); pc.Motor.InvulnUntil = 1e9;
                }
                else if ((type == "stealth" || type == "rescue") && st["at"] is JObject sa)
                {
                    pc.Spawn(MapRuntime.ToUnity((double)sa["x"], 0, (double)sa["z"]), 0); pc.Motor.InvulnUntil = 1e9;   // at the depot: the simulated player holds [F]
                }
                else if (type == "reach" && st["at"] is JObject rr)
                {
                    pc.Spawn(MapRuntime.ToUnity((double)rr["x"], 0, (double)rr["z"]), 0); pc.Motor.InvulnUntil = 1e9;   // at the spot
                }
                else if (type == "recon" && st["at"] is JObject ra)
                {
                    pc.Spawn(MapRuntime.ToUnity((double)ra["x"], 0, (double)ra["z"]), 0); pc.Motor.InvulnUntil = 1e9;   // at the spot: the simulated player holds [F]
                }
                else if (type == "destroy")
                {
                    // bullets hurt a soft vehicle (dmg × .15): shot from 15 m at its middle
                    var tl = Object.FindAnyObjectByType<TargetLayer>(); var tv = r.Targets(st).First();
                    yield return null;
                    var mid = MapRuntime.ToUnity(tv.X, 1.3 + md.Map.World.Ground(tv.X, tv.Z), tv.Z); double hp0 = tv.Hp;
                    Assert.IsTrue(tl.Shoot(mid + Vector3.forward * 15, Vector3.back, 30, 30, out float ht), "güllə texnikaya dəymədi");
                    Assert.That(ht, Is.InRange(8f, 15f), "dəymə məsafəsi gövdənin ətrafında"); bool armour = tv.Type == "tank" || tv.Type == "btr"; Assert.AreEqual(armour ? hp0 : hp0 - 4.5, tv.Hp, .01, armour ? "zireh güllədən zərər almır" : "güllənin zərəri (30 × .15)");
                    foreach (var v in r.Targets(st)) { Assert.IsTrue(r.Plant(v), id + ": şarj qoyulmadı " + v.Key); }
                }
                // wait for it (with the help clear / raise stages need)
                while (r.StageIdx == idx && !r.Victory && Time.realtimeSinceStartup - t0 < 150)
                {
                    pc.simulated = new BQ.Core.Player.MotorInput { CanAim = true, CanFire = true };
                    if (type == "clear" || type == "hold" || type == "defend" || type == "rescue" && r.Phase == "defend" || type == "raise" && r.Phase == "clear")
                    {
                        foreach (var so in Soldier.All.Where(s => s != null && s.group == g && !s.Dead).ToList()) so.Damage(100000, so.transform.position + Vector3.forward, null);
                    }
                    if (type == "raise" && r.Phase == "raise" && st["flag"] is JObject fl)
                        pc.Spawn(MapRuntime.ToUnity((double)fl["x"] - 1.0, 0, (double)fl["z"]), 0);   // beside the flag: the simulated player holds [F]
                    if (type == "overwatch" && r.Squad != null)
                    {
                        r.Squad.VMax = 25;   // the squad hurried along (game time runs slow in the editor); the stage's groups cleared
                        var og = ((Newtonsoft.Json.Linq.JArray)st["groups"]).Select(x => (int)x).ToList();
                        foreach (var so in Soldier.All.Where(q => q != null && !q.Dead && og.Contains(q.group)).ToList()) so.Damage(100000, so.transform.position + Vector3.forward, null);
                    }
                    if (type == "escort" && r.Convoy != null)
                    {
                        r.Convoy.VMax = 25;   // the convoy hurried along (game time runs slow in the editor); the ambushers cleared; the player beside its head
                        var eg = ((Newtonsoft.Json.Linq.JArray)st["groups"] ?? new Newtonsoft.Json.Linq.JArray()).Select(x => (int)x).ToList();
                        foreach (var so in Soldier.All.Where(q => q != null && !q.Dead && eg.Contains(q.group)).ToList()) so.Damage(100000, so.transform.position + Vector3.forward, null);
                        if (Time.frameCount % 20 == 0) pc.Spawn(MapRuntime.ToUnity(r.Convoy.Anchor.X + 6, 0, r.Convoy.Anchor.Z), 0);
                    }
                    if (type == "hold" && r.Phase == "hold" && st["zone"] is Newtonsoft.Json.Linq.JArray hz) { pc.Spawn(MapRuntime.ToUnity((double)hz[0], 0, (double)hz[1]), 0); r.HoldLeft = System.Math.Min(r.HoldLeft, 4); }   // in the zone; the clock shortened (game time runs slow in the editor)
                    if (type == "stealth" && r.Phase == "exfil" && st["exit"] is JObject sx) pc.Spawn(MapRuntime.ToUnity((double)sx["x"], 0, (double)sx["z"]), 0);
                    pc.Motor.InvulnUntil = 1e9;
                    yield return null;
                }
                log += $"{id}({type}) {Time.realtimeSinceStartup - t0:0.0}s; ";
                Assert.IsTrue(r.StageIdx != idx || r.Victory, $"mərhələ tıxandı: {id} ({type}), faza {r.Phase}; keçənlər: {log}");
            }
            Assert.IsTrue(r.Victory, "missiya qələbə ilə bitmədi: " + log);
            for (int i = 0; i < 90; i++) yield return null;
            Assert.IsNotNull(hud); Assert.Greater(hud.Result.Coins, 0, "qələbə ekranı nəticə hesablamadı");
            Debug.Log($"[BQ-FLOW] {map}: {log}qələbə: xal {hud.Result.Score}, coin {hud.Result.Coins}, XP {hud.Result.Xp}");
        }
    }
}
