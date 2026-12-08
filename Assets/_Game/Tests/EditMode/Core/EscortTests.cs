// T6.2 / E2 — the escort stage (the old vp + updateAlly) on Ağdam's "kolon" mission: the convoy drives its path with the player
// beside it, waits for a player 85 m behind, stops for an ambush within 55 m and moves on once it is cleared, the enemies' rounds
// wear it down to the fail, the turret fires only while it stands, the next escort stage extends the path, and the groups the
// stage names come in by the convoy.
using System;
using System.Collections.Generic;
using System.Linq;
using BQ.Core.Mission;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class EscortTests
    {
        sealed class Host : MissionRunner.IHost
        {
            public double T, X, Z; readonly Random rng = new Random(5);
            public readonly HashSet<int> spawned = new HashSet<int>();
            public List<double[]> enemies = new List<double[]>();
            public double Time => T; public double PlayerX => X; public double PlayerZ => Z;
            public void Spawn(MissionRunner.Unit u, IList<JObject> s, bool reinforce, double x, double z) => spawned.Add(u.Group);
            public void SpawnWave(int group, double x, double z) { }
            public int AliveIn(int g) => 0;
            public int AliveWave() => 0;
            public bool Engaged(int g) => false;
            public bool Interact => false;
            public double Rand() => rng.NextDouble();
            public IList<double[]> EnemiesOf(IList<int> g) => enemies;
        }

        static (MissionRunner r, Host h) Kolon()
        {
            var m = (JObject)TestData.Json("maps/agdam/mission_kolon.json");
            var r = new MissionRunner(m); var h = new Host { X = r.CheckX, Z = r.CheckZ };
            r.Start(h);
            Assert.AreEqual("escort", (string)r.Stage["type"]);
            Assert.IsNotNull(r.Convoy); Assert.AreEqual(new[] { "btr", "truck", "truck" }, r.Convoy.V.Select(v => v.Type).ToArray());
            return (r, h);
        }

        static void Run(MissionRunner r, Host h, double secs, bool follow = true)
        {
            for (double t = 0; t < secs && !r.IsFailed; t += .1)
            {
                h.T += .1;
                if (follow && r.Convoy != null) { h.X = r.Convoy.Anchor.X + 6; h.Z = r.Convoy.Anchor.Z; }
                r.Update(h, .1);
            }
        }

        [Test]
        public void Drives_Waits_Stops_ForAnAmbush()
        {
            var (r, h) = Kolon(); var c = r.Convoy;
            Assert.IsTrue(MissionRunner.Supports(r.Map));
            Run(r, h, 6);
            Assert.Greater(c.S, 6, "kolon yerindən tərpənmədi"); Assert.LessOrEqual(c.Speed, 4.2 + 1e-9, "the stage's speed 4.2");
            Assert.AreEqual(13, Math.Sqrt(Math.Pow(c.V[0].X - c.V[1].X, 2) + Math.Pow(c.V[0].Z - c.V[1].Z, 2)), 1.5, "13 m apart");
            StringAssert.Contains("kolon: 100%", r.Objective);
            // the player 120 m back: it waits
            h.X = c.Anchor.X + 120; h.Z = c.Anchor.Z; Run(r, h, 5, false);
            Assert.Less(c.Speed, .05); Assert.IsTrue(c.Hold); StringAssert.Contains("KOLON DAYANIB", r.Objective);
            // back beside it, an ambusher 30 m off: it stops; the turret fires while it stands
            int rounds = 0; c.TurretFired += (v, hit) => rounds++;
            h.enemies.Add(new[] { c.Anchor.X + 30, c.Anchor.Z, 0.0 });
            double s0 = c.S; Run(r, h, 8);
            Assert.Less(c.S - s0, 6, "pusquda dayanmadı"); Assert.Greater(rounds, 4, "BTR atəş açmadı");
            Assert.Less(c.Hp, 100, "pusqu kolonu vurmadı");
            // cleared: on again
            h.enemies.Clear(); s0 = c.S; Run(r, h, 6);
            Assert.Greater(c.S - s0, 5); Assert.IsFalse(c.Hold);
        }

        [Test]
        public void ToTheEnd_TheNextEscortExtends_AndAWreckFails()
        {
            var (r, h) = Kolon(); var c = r.Convoy;
            for (int k = 0; k < 3000 && (string)r.Stage["id"] == "yol"; k++) Run(r, h, .1);
            Assert.AreNotEqual("yol", (string)r.Stage["id"], "kolon yolun sonuna çatmadı");   // (then the clear stage, done at once: the host has no live soldiers)
            double end = c.S;
            // the clear stage between, then the second escort extends the same convoy from where it stopped
            for (int k = 0; k < 600 && (string)r.Stage["type"] != "escort" && !r.Victory; k++)
            { var sp = r.StagePoint(); h.X = sp[0]; h.Z = sp[1]; h.T += .1; r.Update(h, .1); }   // the clear stage: its group spawned and (the host says) dead
            Assert.AreSame(c, r.Convoy, "yeni kolon yarandı, uzadılmadı");
            Assert.AreEqual(4, c.VMax, 1e-9); Assert.AreEqual(0, c.Progress, 1e-9); Assert.Greater(c.Length, end);
            // a heavy ambush wears it to the fail
            for (int i = 0; i < 6; i++) h.enemies.Add(new[] { c.Anchor.X + 20 + i, c.Anchor.Z, 1.0 });
            Run(r, h, 400);
            Assert.IsTrue(r.IsFailed); StringAssert.Contains("Kolon", r.FailText);
        }
    }
}
