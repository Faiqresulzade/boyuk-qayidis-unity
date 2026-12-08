// T6.1 — the old mission loop on Shusha's main mission: stage groups spawn when their stage begins or when the player
// comes near, big groups hold a reserve, clearing a group finishes its stage, the raise stage waits for the flag, the
// defend stage sends its waves, the last stage wins.
using System;
using System.Collections.Generic;
using System.Linq;
using BQ.Core.Mission;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class MissionRunnerTests
    {
        sealed class Host : MissionRunner.IHost
        {
            public double T, X, Z; readonly Random rng = new Random(3);
            public readonly Dictionary<int, int> alive = new Dictionary<int, int>(); public int wave, spawnedTotal, reinforced;
            public double Time => T; public double PlayerX => X; public double PlayerZ => Z;
            public void Spawn(MissionRunner.Unit u, IList<JObject> s, bool reinforce, double x, double z)
            { alive[u.Group] = (alive.TryGetValue(u.Group, out var n) ? n : 0) + s.Count; spawnedTotal += s.Count; if (reinforce) reinforced += s.Count; }
            public void SpawnWave(int group, double x, double z) => wave++;
            public int AliveIn(int g) => alive.TryGetValue(g, out var n) ? n : 0;
            public int AliveWave() => wave;
            public bool Engaged(int g) => false;
            public bool Interact => true;
            public double Rand() => rng.NextDouble();
            public void Kill(int g) => alive[g] = 0;
            public int endlessSpawned; public readonly List<string> roles = new List<string>();
            public void SpawnEndless(double x, double z, double zx, double zz, string role) { wave++; endlessSpawned++; roles.Add(role); }
            public List<double[]> enemies = new List<double[]>();
            public IList<double[]> EnemiesOf(IList<int> g) => enemies;
            public bool Detected { get; set; } public int Alerted;
            public void AlertGroup(int g) => Alerted = g;
        }

        [Test]
        public void Fuzuli_Main_StartsWithTheMinefield_FinishedAtTheExit()
        {
            var m = (JObject)TestData.Json("maps/fuzuli/mission_main.json");
            var r = new MissionRunner(m); var h = new Host { X = r.CheckX, Z = r.CheckZ };
            r.Start(h);
            Assert.AreEqual("minefield", (string)r.Stage["type"]);
            Assert.IsNotNull(r.Mines); Assert.AreEqual(44, r.Mines.Mines.Count);
            var sp = r.StagePoint(); Assert.AreEqual(10, sp[0]); Assert.AreEqual(91, sp[1], "the objective is the exit");
            for (int i = 0; i < 200; i++) r.Update(h, .05);
            Assert.AreEqual(0, r.StageIdx, "it does not finish by itself (before: a group-less stage cleared at once)");
            h.X = 10 + 5.5; h.Z = 91; r.Update(h, .05);
            Assert.AreEqual(1, r.StageIdx, "inside the exit radius (r 6) it is done");
            Assert.IsNull(r.Mines, "the next stage has no mines");
        }

        /// <summary>Füzuli's "qrad" destroy stage alone (its vehicles and the rest of the record kept).</summary>
        static MissionRunner QradOnly(out Host h)
        {
            var m = (JObject)TestData.Json("maps/fuzuli/mission_main.json");
            var stage = ((JArray)m["stages"]).First(s => (string)s["id"] == "qrad");
            m["stages"] = new JArray(stage);
            var r = new MissionRunner(m); h = new Host { X = 0, Z = 0 }; r.Start(h); return r;
        }

        [Test]
        public void Destroy_NamedVehicles_FromTheVehicleList()
        {
            var r = QradOnly(out _);
            Assert.AreEqual("destroy", (string)r.Stage["type"]);
            Assert.AreEqual(2, r.TargetsLeft(r.Stage));
            var q1 = r.Veh["qrad1"]; Assert.AreEqual("grad", q1.Type); Assert.AreEqual(800, q1.MaxHp); Assert.AreEqual(95, q1.X, 1e-9); Assert.AreEqual(-112, q1.Z, 1e-9);
            Assert.AreEqual(240, r.Timer);
        }

        [Test]
        public void Destroy_PlantedExplosives_FinishTheStage()
        {
            var r = QradOnly(out var h); bool won = false; r.Won += () => won = true; int blasts = 0; r.ChargeBlast += _ => blasts++;
            Assert.IsTrue(r.Plant(r.Veh["qrad1"])); Assert.IsFalse(r.Plant(r.Veh["qrad1"]), "one explosive a vehicle");
            for (int i = 0; i < 90; i++) r.Update(h, .05);   // 4.5 s
            Assert.AreEqual(0, blasts); Assert.IsFalse(r.Veh["qrad1"].Dead);
            for (int i = 0; i < 20; i++) r.Update(h, .05);   // 5.5 s: it goes off
            Assert.AreEqual(1, blasts); Assert.IsTrue(r.Veh["qrad1"].Dead); Assert.IsFalse(won, "one gun left");
            r.Plant(r.Veh["qrad2"]); for (int i = 0; i < 110; i++) r.Update(h, .05);
            Assert.IsTrue(won, "both guns destroyed: the (last) stage is won");
        }

        [Test]
        public void Destroy_TheClockRunsOut_Fails_RetryRestarts()
        {
            var r = QradOnly(out var h); string text = null; r.MissionFailed += t => text = t;
            r.Plant(r.Veh["qrad1"]); for (int i = 0; i < 110; i++) r.Update(h, .05);   // one gun down
            Assert.IsTrue(r.Veh["qrad1"].Dead);
            for (int i = 0; i < 4800; i++) r.Update(h, .05);   // 240 s
            Assert.IsTrue(r.IsFailed); Assert.AreEqual("«Qrad» qurğuları yeni yaylım atəşi açdı. Yenidən cəhd et.", text);
            r.Update(h, .05); Assert.IsTrue(r.IsFailed, "stays failed");
            r.RetryStage(h);
            Assert.IsFalse(r.IsFailed); Assert.AreEqual(2, r.TargetsLeft(r.Stage)); Assert.AreEqual(800, r.Veh["qrad1"].Hp); Assert.AreEqual(240, r.Timer);
            Assert.IsFalse(r.Veh["qrad1"].Charged);
        }

        [Test]
        public void Explosion_ShareForVehicles_FallsOffFromTheEdge()
        {
            var r = QradOnly(out _); var g = r.Veh["qrad1"];
            g.Blast(g.X + g.HalfW + 3.0, g.Z, 7.5);   // d = 3.0 − (min(hw, hd)=1.4 − 1.4)… measured from the centre minus the shorter half-side
            double lost = g.MaxHp - g.Hp;
            double d = Math.Max(0, (g.HalfW + 3.0) - Math.Min(g.HalfW, g.HalfD));
            Assert.AreEqual(90 * (1 - d / 7.5), lost, 1e-9, "a Grad: vdmg 90 · (1 − d / R)");
            g.Blast(g.X + 40, g.Z, 7.5); Assert.AreEqual(lost, g.MaxHp - g.Hp, 1e-12, "out of range: nothing");
        }

        [Test]
        public void Shusha_Main_StageByStage()
        {
            var m = (JObject)TestData.Json("maps/shusha/mission_main.json");
            var r = new MissionRunner(m); var h = new Host { X = r.CheckX, Z = r.CheckZ };
            int done = 0; bool won = false; r.StageDone += _ => done++; r.Won += () => won = true;
            r.Start(h);
            Assert.AreEqual(7, r.Total);
            int g1 = (int)r.Stage["group"];
            Assert.That(h.AliveIn(g1), Is.GreaterThan(0), "the first stage's group is there at the start");
            for (int s = 0; s < 7 && !won; s++)
            {
                var st = r.Stage; int g = (int?)st["group"] ?? 0; string type = (string)st["type"] ?? "clear";
                for (int k = 0; k < 600 && r.StageIdx == s; k++)
                {
                    h.T += .1;
                    if (type == "defend") { h.wave = 0; }
                    else h.Kill(g);
                    r.Update(h, .1);
                    if (type == "raise" && r.Phase == "raise") r.FlagRaised(h);
                }
                Assert.That(r.StageIdx > s || won, $"stage {s} ({st["id"]}, {type}) did not finish");
            }
            Assert.IsTrue(won); Assert.AreEqual(7, done);
            Assert.That(h.reinforced, Is.GreaterThan(0), "a big group (> 6) sent its reserve after it was cleared");
        }

        static MissionRunner Stealth(string map, string mission, int idx, out Host h)
        {
            var m = (JObject)TestData.Json($"maps/{map}/mission_{mission}.json");
            m["stages"] = new JArray(m["stages"][idx]);
            var r = new MissionRunner(m); h = new Host(); r.Start(h); return r;
        }

        [Test]
        public void Stealth_Quiet_PlantFuseBlowExit()
        {
            var r = Stealth("fuzuli", "xett", 2, out var h);   // the Füzuli depot with an exit
            Assert.AreEqual("sneak", r.Phase); var at = (JObject)r.Stage["at"]; var ex = (JObject)r.Stage["exit"];
            int blown = 0, score = 0, beeps = 0; r.DepotBlown += (x, z) => blown++; r.Scored += p => score += p; r.ChargeBeep += (x, z, t) => beeps++;
            Assert.That(r.Objective, Does.Contain("aşkar olunma"));
            h.X = (double)at["x"]; h.Z = (double)at["z"];
            for (int i = 0; i < 20; i++) r.Update(h, .1);   // 2 s: not yet
            Assert.AreEqual("sneak", r.Phase); Assert.IsNotNull(r.PromptText); Assert.That(r.PromptProgress, Is.InRange(.5, .6));
            for (int i = 0; i < 20; i++) r.Update(h, .1);   // 4 s: planted
            Assert.AreEqual("charge", r.Phase);
            Assert.That(r.Objective, Does.StartWith("Uzaqlaş"));
            for (int i = 0; i < 90 && r.Phase == "charge"; i++) r.Update(h, .1);
            Assert.AreEqual("exfil", r.Phase); Assert.AreEqual(1, blown); Assert.AreEqual(1600, score, "600 + 1000 for no alarm"); Assert.AreEqual(1, r.Silent);
            Assert.That(beeps, Is.GreaterThan(5)); Assert.IsTrue(r.Alarm, "the blast wakes the rest");
            var sp = r.StagePoint(); Assert.AreEqual((double)ex["x"], sp[0]);
            Assert.IsFalse(r.Victory); h.X = (double)ex["x"]; h.Z = (double)ex["z"]; r.Update(h, .1);
            Assert.IsTrue(r.Victory);
        }

        [Test]
        public void Stealth_Detected_RaisesTheAlarmOnceAndWakesTheGroup()
        {
            var r = Stealth("shusha", "gece", 2, out var h);
            int banners = 0; r.Banner += (a, b) => { if (a == "HƏYƏCAN!") banners++; };
            r.Update(h, .1); Assert.IsFalse(r.Alarm);
            h.Detected = true; r.Update(h, .1); r.Update(h, .1);
            Assert.IsTrue(r.Alarm); Assert.AreEqual(1, banners); Assert.AreEqual(6, h.Alerted);
            Assert.That(r.Objective, Does.Contain("HƏYƏCAN"));
            var at = (JObject)r.Stage["at"]; h.X = (double)at["x"]; h.Z = (double)at["z"]; int score = 0; r.Scored += p => score += p;
            for (int i = 0; i < 200 && r.Phase != "exfil"; i++) r.Update(h, .1);
            Assert.AreEqual("exfil", r.Phase); Assert.AreEqual(600, score, "no bonus after an alarm"); Assert.AreEqual(0, r.Silent);
        }

        [Test]
        public void Rescue_FirstAid_ThenTheWavesThenDone()
        {
            var r = Stealth("shusha", "vaqif", 2, out var h);   // the wounded fighter (waves 4, 5)
            Assert.AreEqual("reach", r.Phase); var at = (JObject)r.Stage["at"]; int score = 0; r.Scored += p => score += p;
            Assert.AreEqual((double)at["x"], r.StagePoint()[0]);
            for (int i = 0; i < 60; i++) r.Update(h, .1);   // far away: nothing
            Assert.IsNull(r.PromptText); Assert.IsFalse(r.Aided);
            h.X = (double)at["x"] + 1; h.Z = (double)at["z"];
            for (int i = 0; i < 20; i++) r.Update(h, .1);   // 2 s of 4
            Assert.IsFalse(r.Aided); Assert.That(r.PromptProgress, Is.InRange(.45, .55));
            for (int i = 0; i < 25; i++) r.Update(h, .1);
            Assert.IsTrue(r.Aided); Assert.AreEqual(300, score); Assert.AreEqual("defend", r.Phase);
            for (int i = 0; i < 600 && !r.Victory; i++) { h.T += .1; h.wave = 0; r.Update(h, .1); }
            Assert.IsTrue(r.Victory, "the waves came and went");
        }

        [Test]
        public void Endless_Waves_QueueSpawnClearAndGrow()
        {
            var r = Stealth("fuzuli", "endless", 0, out var h);
            int cleared = 0, score = 0; r.EndlessCleared += n => cleared = n; r.Scored += p => score += p;
            Assert.AreEqual(0, r.EndlessWave); Assert.That(r.Objective, Does.Contain("Hazırlaş"));
            for (int i = 0; i < 49; i++) r.Update(h, .1);   // 4.9 s of the 5 s first wait
            Assert.AreEqual(0, r.EndlessWave); r.Update(h, .1); r.Update(h, .1);
            Assert.AreEqual(1, r.EndlessWave, "wave 1 started"); Assert.AreEqual(5, r.EndlessQueue + h.endlessSpawned, "3 + 1 + 0 = 4, × 1.15 = 5");
            for (int i = 0; i < 40; i++) r.Update(h, .1);   // all spawned (3 then 2)
            Assert.AreEqual(5, h.endlessSpawned); Assert.AreEqual(0, r.EndlessQueue);
            for (int i = 0; i < 50; i++) r.Update(h, .1); Assert.AreEqual(0, cleared, "enemies still alive");
            h.wave = 0;   // all dead
            r.Update(h, .1); Assert.AreEqual(1, cleared); Assert.AreEqual(250, score);
            for (int i = 0; i < 62; i++) r.Update(h, .1);   // 6 s later wave 2 begins
            Assert.AreEqual(2, r.EndlessWave); Assert.IsFalse(r.Victory); Assert.IsFalse(r.IsFailed);
            // wave 4 brings the machine gunner, wave 6 the sniper
            for (int w = 3; w <= 6; w++) { h.wave = 0; for (int i = 0; i < 400 && r.EndlessWave < w; i++) { h.wave = 0; r.Update(h, .1); } for (int i = 0; i < 60; i++) r.Update(h, .1); }
            Assert.Contains("mg", h.roles); Assert.Contains("sniper", h.roles);
            r.EndRun("down"); Assert.IsTrue(r.IsFailed);
        }

        [Test]
        public void Overwatch_SquadWalks_HoldsUnderFire_FailsWhenBled()
        {
            var r = Stealth("fuzuli", "karvan", 1, out var h);   // the reconnaissance squad from the caravanserai to the town's edge
            Assert.IsNotNull(r.Squad); Assert.AreEqual(4, r.Squad.M.Count); double L = r.Squad.Length; Assert.That(L, Is.GreaterThan(100));
            for (int i = 0; i < 100; i++) r.Update(h, .1);   // 10 s, nothing in the way: walking (2.2 m/s after 1.1 s of speeding up)
            Assert.That(r.Squad.S, Is.InRange(19, 22)); Assert.IsFalse(r.Squad.Hold);
            var a = r.Squad.Anchor; h.enemies.Add(new[] { a.X + 30, a.Z, 1.0 });   // a machine gunner 30 m off
            int hints = 0; r.Hint += (x, y) => hints++;
            for (int i = 0; i < 30; i++) r.Update(h, .1);
            Assert.IsTrue(r.Squad.Hold); Assert.That(r.Objective, Does.Contain("DAYANIB")); Assert.AreEqual(1, hints);
            double s0 = r.Squad.S; for (int i = 0; i < 20; i++) r.Update(h, .1); Assert.AreEqual(s0, r.Squad.S, .01, "lying down");
            Assert.That(r.Squad.Hp, Is.LessThan(100), "the gunner chips at it");
            h.enemies.Clear(); for (int i = 0; i < 3000 && !r.Victory; i++) r.Update(h, .1);
            Assert.IsTrue(r.Victory, "the path's end"); Assert.IsFalse(r.IsFailed);
            // bled out: a crowd at the start
            var r2 = Stealth("fuzuli", "karvan", 1, out var h2);
            for (int k = 0; k < 8; k++) h2.enemies.Add(new[] { r2.Squad.Anchor.X + 20, r2.Squad.Anchor.Z + k, 0.0 });
            for (int i = 0; i < 6000 && !r2.IsFailed; i++) r2.Update(h2, .1);
            Assert.IsTrue(r2.IsFailed); StringAssert.Contains("itki", r2.FailText);
        }

        [Test]
        public void Corpse_Loot_ByRole()
        {
            var q = new Queue<double>(new[] { .2, .9 });
            var c = Crate.ForCorpse("rifle", 1, 2, () => q.Count > 0 ? q.Dequeue() : .9);
            Assert.AreEqual(3, c.Items.Count); Assert.IsTrue(c.Items.Exists(i => i.k == "a545" && i.n == 30)); Assert.IsTrue(c.Items.Exists(i => i.k == "frag"));
            var g = new BQ.Core.Player.Gunner(); var n = new BQ.Core.Player.Grenades { Frags = 0, Smokes = 0 }; int r0 = g.Ammo[0].Reserve;
            c.TakeInto(g, n); Assert.AreEqual(r0 + 30, g.Ammo[0].Reserve); Assert.AreEqual(1, n.Frags); Assert.IsTrue(c.Empty);
            var mg = Crate.ForCorpse("mg", 0, 0, () => .99); Assert.IsTrue(mg.Items.Exists(i => i.k == "wpn" && i.a == "pkm")); mg.TakeInto(g, n); Assert.IsFalse(mg.Empty, "the PKM and 7.62 wait for their gun");
        }

        [Test]
        public void Crates_TakeWhatFits_LeaveTheRest()
        {
            var m = (JObject)TestData.Json("maps/fuzuli/mission_main.json");
            var cs = Crate.From(m); Assert.That(cs.Count, Is.GreaterThan(1));
            var c = cs[0]; Assert.AreEqual(7, c.Items.Count);   // x2 sight, 120 + 36 rounds, 2 frags, a smoke, 2 rockets, a missile
            var g = new BQ.Core.Player.Gunner(); var n = new BQ.Core.Player.Grenades { Frags = 3, Smokes = 2 };
            g.Ammo[0].Reserve = 200;   // room for 40 of the 120 (ReserveMax 240)
            var got = c.TakeInto(g, n);
            Assert.AreEqual(240, g.Ammo[0].Reserve); Assert.AreEqual(84, g.Ammo[1].Reserve, "60 + 24 of the 36 (ReserveMax 84)");
            Assert.AreEqual(4, n.Frags, "up to 4"); Assert.AreEqual(3, n.Smokes);
            CollectionAssert.Contains(got, "5.45 ×40"); CollectionAssert.Contains(got, "qumbara ×1");
            Assert.IsTrue(c.Items.Exists(i => i.k == "a545" && i.n == 80), "the rest stays"); Assert.IsTrue(c.Items.Exists(i => i.k == "frag" && i.n == 1));
            Assert.IsTrue(c.Items.Exists(i => i.k == "rocket")); Assert.IsTrue(c.Items.Exists(i => i.k == "a9" && i.n == 12));
            Assert.AreEqual(0, c.TakeInto(g, n).Count, "full: nothing more");
        }

        [Test]
        public void KillStreak_RewardsAt5_10_15_AndADeathResets()
        {
            var k = new KillStreak(); string r = null;
            for (int i = 0; i < 4; i++) Assert.IsNull(k.OnKill(0));
            Assert.AreEqual("PUA", k.Next.Value.name); Assert.AreEqual(5, k.Next.Value.at);
            Assert.AreEqual("uav", k.OnKill(0)); Assert.AreEqual(KillStreak.UavFor, k.UavT);
            for (int i = 0; i < 4; i++) k.OnKill(0); Assert.AreEqual("air", k.OnKill(0));
            for (int i = 0; i < 4; i++) k.OnKill(0); Assert.AreEqual("arty", k.OnKill(0)); Assert.IsNull(k.Next);
            k.Update(25); Assert.That(k.UavT, Is.LessThanOrEqualTo(0));
            r = k.OnKill(1); Assert.IsNull(r); Assert.AreEqual(1, k.N, "a death restarts the count"); Assert.AreEqual(15, k.Best);
        }

        [Test]
        public void Crate_TakeOneItem_AndNames()
        {
            var c = Crate.ForCorpse("mg", 0, 0, () => .1);   // PKM, 100 × 7.62, a grenade
            var g = new BQ.Core.Player.Gunner(); var n = new BQ.Core.Player.Grenades { Frags = 0, Smokes = 0 };
            Assert.IsNull(c.TakeItem(0, g, n), "the PKM waits for its gun"); Assert.AreEqual("PKM pulemyotu", Crate.NameOf("wpn", "pkm"));
            int fi = c.Items.FindIndex(i => i.k == "frag"); Assert.AreEqual("qumbara ×1", c.TakeItem(fi, g, n)); Assert.AreEqual(1, n.Frags);
            Assert.AreEqual(2, c.Items.Count); Assert.IsFalse(Crate.Carryable("att")); Assert.IsFalse(Crate.Carryable("a762", new BQ.Core.Player.Gunner())); Assert.IsTrue(Crate.Carryable("a9"));   // (7.62 only with a 7.62 gun; sights with T4.5)
        }

        [Test]
        public void Groups_SpawnWhenNear()
        {
            var m = (JObject)TestData.Json("maps/shusha/mission_main.json");
            var r = new MissionRunner(m); var h = new Host { X = 1e4, Z = 1e4 };
            r.Start(h);
            int at0 = h.spawnedTotal;
            var far = r.Units.First(u => !u.Spawned && u.Group != 0);
            for (int k = 0; k < 10; k++) { h.T += .1; r.Update(h, .1); }
            Assert.IsFalse(far.Spawned);
            h.X = far.Cx + MissionRunner.SpawnRange + far.R - 1; h.Z = far.Cz;
            for (int k = 0; k < 10; k++) { h.T += .1; r.Update(h, .1); }
            Assert.IsTrue(far.Spawned); Assert.That(h.spawnedTotal, Is.GreaterThan(at0));
        }

        [Test]
        public void C2_TheSquadMakesTheGroupsBigger()
        {
            var m = (JObject)TestData.Json("maps/fuzuli/mission_main.json");
            var bare = new MissionRunner((JObject)m.DeepClone());
            Assert.AreEqual(0, bare.More(() => .5, (x, z) => true).Count, "no context: the counts as written");
            var four = new BQ.Core.DifficultyContext { DiffKey = "normal", SquadSize = 4, Variant = "std" };
            var r = new MissionRunner((JObject)m.DeepClone()) { Diff = four };
            var before = r.Units.Where(u => u.Group != 0).ToDictionary(u => u.Group, u => u.List.Count);   // (group 0: one unit per lone soldier)
            var added = r.More(() => .5, (x, z) => true);
            Assert.Greater(added.Count, 0);
            foreach (var u in r.Units.Where(u => u.Group != 0 && before[u.Group] >= 2))
            {
                int extra = u.List.Count - before[u.Group];
                Assert.That(extra, Is.EqualTo(0).Or.EqualTo(BQ.Core.Difficulty.ExtraSoldiers(before[u.Group], four)), "group " + u.Group);   // 0: only fixed posts
                Assert.AreEqual(u.List.Count, u.Total);
            }
            Assert.IsTrue(added.All(o => o["patrol"] == null && o["role"] == null && (bool)o["more"]));
            // two mates: fewer than four (F .84 against 1.16)
            var two = new MissionRunner((JObject)m.DeepClone()) { Diff = new BQ.Core.DifficultyContext { DiffKey = "normal", SquadSize = 2, Variant = "std" } };
            Assert.Less(two.More(() => .5, (x, z) => true).Count, added.Count);
            // a wall everywhere: none placed; a vehicle map: none
            var walled = new MissionRunner((JObject)m.DeepClone()) { Diff = four };
            Assert.AreEqual(0, walled.More(() => .5, (x, z) => false).Count);
            var heli = new MissionRunner((JObject)m.DeepClone()) { Diff = new BQ.Core.DifficultyContext { DiffKey = "normal", SquadSize = 4, Heli = true } };
            Assert.AreEqual(0, heli.More(() => .5, (x, z) => true).Count);
            Assert.AreEqual(5, BQ.Core.Difficulty.ExtraSoldiers(6, four), "old: round(6 · (1.65 · 2.2/1.9 − 1))");
        }
    }
}
