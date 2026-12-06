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
    }
}
