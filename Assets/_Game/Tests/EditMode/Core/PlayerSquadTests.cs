// T5.4 / C1, C3, C4 — the player's squad (the old PSq / __bqxOrd / __rvDown) on an open flat field: the formation slots, the
// order cycle and its 75 m leash, the walk to the attack spots, engaging a fighting enemy, absorbing a round, down → 60 s → fallen,
// revive, and the team size rules.
using System;
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using BQ.Core.Ai;
using BQ.Core.Player;
using NUnit.Framework;

namespace BQ.Tests
{
    public class PlayerSquadTests
    {
        sealed class Field : ISquadWorld, IAiWorld
        {
            public double T; readonly Random rng = new Random(3);
            public double PX, PZ, PYaw;
            public Func<double, double, bool> Box = (x, z) => false;
            public double Time => T;
            public double PlayerX => PX; public double PlayerY => 0; public double PlayerZ => PZ; public double PlayerYaw => PYaw;
            public bool Free(double x, double z) => !Box(x, z);
            public bool InBox(double x, double z) => Box(x, z);
            public double Ground(double x, double z) => 0;
            public double Support(double x, double z, double top) => 0;
            public bool Blocked(double x, double y, double z, double tx, double ty, double tz) => false;
            public readonly List<EnemyBrain> enemies = new List<EnemyBrain>();
            public IReadOnlyList<EnemyBrain> Enemies => enemies;
            public string DiffKey => "normal";
            public double Rand() => rng.NextDouble();
            // IAiWorld (only to make enemy brains)
            public AiPlayer Player { get; } = new AiPlayer();
            public EnemyStats Stats { get; } = new EnemyStats { Name = "Normal", Acc = .78, Dmg = 8, React = 1, Detect = 1.05, Hp = 100, Atk = 4 };
            public double FogFar => 0; public bool SafeStart => false;
            public bool Smoke(double x, double y, double z, double tx, double ty, double tz) => false;
            public bool Bullet(double x, double y, double z, double dx, double dy, double dz, double len, out BoxWorld.BulletHit hit) { hit = default; return false; }
            public bool Walkable(double x, double z) => true;
            public NavGrid Nav => null; public CoverGrid Covers => null;
            public int PathBudget { get; set; } public int CoverBudget { get; set; }
            public void Settle(ref double x, ref double y, ref double z) { y = 0; }
            public IReadOnlyList<AiSound> Sounds => new List<AiSound>(); public int SoundSeq => 0;
            public IReadOnlyList<AiGrenade> Grenades => new List<AiGrenade>();
            public void EnemyShot(EnemyBrain e, EnemyShot.Result r) { }
            public void Noise(double x, double y, double z, double radius, string type, string src) { }
            public double NextEnemyGrenade { get; set; }
            public void EnemyGrenade(EnemyBrain e, double x, double y, double z, double vx, double vy, double vz, double fuse) { }

            public EnemyBrain Enemy(double x, double z, string state)
            {
                var e = new EnemyBrain(this, enemies.Count, "rifle", x, z, 0); new Squad("g" + enemies.Count).Add(e);
                e.State = state; enemies.Add(e); return e;
            }

            public void Run(PlayerSquad s, double secs) { for (double t = 0; t < secs; t += 1 / 60.0) { T += 1 / 60.0; s.Update(this, 1 / 60.0); } }
        }

        static double D(double ax, double az, double bx, double bz) => Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        [Test]
        public void Formation_BehindThePlayer_TurnsWithHim()
        {
            var w = new Field(); var s = new PlayerSquad(4); s.Regroup(w);
            Assert.AreEqual(new[] { "Kamran", "Elvin", "Ramil", "Tural" }, s.M.Select(a => a.Name).ToArray());
            Assert.AreEqual(-2.4, s.M[0].X, 1e-9); Assert.AreEqual(2.8, s.M[0].Z, 1e-9);   // yaw 0 looks to −z: the slots are at +z
            Assert.AreEqual(0, s.M[2].X, 1e-9); Assert.AreEqual(5.4, s.M[2].Z, 1e-9);
            w.PYaw = Math.PI / 2;   // looking to −x: the slots go to +x
            s.Slot(w, 2, out double gx, out double gz); Assert.AreEqual(5.4, gx, 1e-9); Assert.AreEqual(0, gz, 1e-9);
            // a box on the slot: placed on a free spot around the player instead
            w.PYaw = 0; w.Box = (x, z) => x < -1 && z > 1 && z < 5; s.Regroup(w);
            Assert.IsFalse(w.Box(s.M[0].X, s.M[0].Z)); Assert.Greater(D(s.M[0].X, s.M[0].Z, 0, 0), 1.6);
            Assert.AreEqual(10, new PlayerSquad(10).M.Count); Assert.AreEqual(10, new PlayerSquad(14).M.Count);
        }

        [Test]
        public void Orders_Cycle_Hold_Attack_Follow()
        {
            var w = new Field(); var s = new PlayerSquad(4); s.Regroup(w);
            var radio = new List<string>(); s.Radio += radio.Add;
            Assert.AreEqual("İZLƏ", s.OrderLabel);
            double l = Math.Sqrt(1 + .1 * .1);
            Assert.IsTrue(s.NextOrder(w, 0, 1.6, 0, 0, -.1 / l, -1 / l));
            Assert.AreEqual("hold", s.OrderKey); Assert.AreEqual("QAL", s.OrderLabel); Assert.AreEqual("Dəstə: Mövqedə qalırıq.", radio.Last());
            var held = s.M.Select(a => (a.X, a.Z)).ToArray();
            w.PZ = -30; w.Run(s, 10);   // the player walks off: they stay
            for (int i = 0; i < 4; i++) Assert.Less(D(s.M[i].X, s.M[i].Z, held[i].X, held[i].Z), .5, "QAL: " + s.M[i].Name + " yerindən çıxdı");
            w.PZ = 0;
            Assert.IsTrue(s.NextOrder(w, 0, 1.6, 0, 0, -.1 / l, -1 / l));
            Assert.AreEqual("attack", s.OrderKey); Assert.AreEqual("HÜC", s.OrderLabel);
            Assert.AreEqual(0, s.Ord.Cx, 1e-9); Assert.AreEqual(-18 / l, s.Ord.Cz, 1e-6);   // the ray (1.6 m up, 1 in 10 down, 2 m steps from 6) is under the ground at 18
            StringAssert.StartsWith("Dəstə: Hücuma keçirik — 1", radio.Last());
            w.PX = 6; w.Run(s, 12);   // (the player off their line: the 1.5 m push would hold one dead behind him, as in the old game)
            for (int i = 0; i < 4; i++) Assert.Less(D(s.M[i].X, s.M[i].Z, s.Ord.Pts[i][0], s.Ord.Pts[i][1]), 1.4, "HÜC: " + s.M[i].Name + " nöqtəyə çatmadı");
            Assert.IsTrue(s.NextOrder(w, 0, 1.6, 0, 0, 0, -1));
            Assert.AreEqual("follow", s.OrderKey); Assert.IsNull(s.Ord); Assert.AreEqual("Dəstə: Səni izləyirik, komandir.", radio.Last());
            // looking at the sky: 35 m ahead
            s.NextOrder(w, 0, 1.6, 0, 0, 0, -1); s.NextOrder(w, 0, 1.6, 0, 0, .5, -1);
            Assert.AreEqual(-35, s.Ord.Cz, 1e-6);
        }

        [Test]
        public void Attack_DroppedBeyond75m_HoldIsNot()
        {
            var w = new Field(); var s = new PlayerSquad(2); s.Regroup(w);
            var radio = new List<string>(); s.Radio += radio.Add;
            s.NextOrder(w, 0, 1.6, 0, 0, -.1, -1); s.NextOrder(w, 0, 1.6, 0, 0, -.1, -1);
            Assert.AreEqual("attack", s.OrderKey);
            w.PZ = 50; w.Run(s, .1); Assert.AreEqual("attack", s.OrderKey);
            w.PZ = 70; w.Run(s, .1); Assert.AreEqual("follow", s.OrderKey);   // the attack point ~16 m off the start: 86 m now
            Assert.AreEqual("Dəstə: Çox uzaqlaşdın — yanına gəlirik.", radio.Last());
            s.NextOrder(w, 0, 1.6, 70, 0, -.1, -1); Assert.AreEqual("hold", s.OrderKey);
            w.PZ = 300; w.Run(s, .1); Assert.AreEqual("hold", s.OrderKey);
        }

        [Test]
        public void Follow_MatesKeepUp_AndJumpBackWhenLeftBehind()
        {
            var w = new Field(); var s = new PlayerSquad(4); s.Regroup(w);
            for (int k = 0; k < 300; k++) { w.PZ -= 4.0 / 60; w.T += 1 / 60.0; s.Update(w, 1 / 60.0); }   // the player runs 20 m at 4 m/s
            for (int i = 0; i < 4; i++) { s.Slot(w, i, out double gx, out double gz); Assert.Less(D(s.M[i].X, s.M[i].Z, gx, gz), 9.5, s.M[i].Name + " geri qaldı"); }   // 3.6 m/s within 9 m, 5.4 beyond
            w.Run(s, 4);
            for (int i = 0; i < 4; i++) { s.Slot(w, i, out double gx, out double gz); Assert.Less(D(s.M[i].X, s.M[i].Z, gx, gz), 1.4, s.M[i].Name + " yerinə çatmadı"); }
            w.PZ = -200; w.Run(s, .05);   // far behind and out of sight: put back on the slot
            for (int i = 0; i < 4; i++) Assert.Less(D(s.M[i].X, s.M[i].Z, w.PX, w.PZ), 13);
            foreach (var a in s.M) foreach (var b in s.M) if (a != b) Assert.Greater(D(a.X, a.Z, b.X, b.Z), .9);
        }

        [Test]
        public void Engage_OnlyAFightingEnemy_InRange()
        {
            var w = new Field(); var s = new PlayerSquad(4); s.Regroup(w);
            int shots = 0, hits = 0; s.Fired += (a, t, mz, end, hit, dmg) => { shots++; if (hit) { hits++; Assert.That(dmg, Is.InRange(26, 38)); } };
            var idle = w.Enemy(0, -40, "idle");
            w.Run(s, 4); Assert.AreEqual(0, shots, "sakit düşmənə atəş açıldı");
            idle.State = "combat"; w.Run(s, 20);
            Assert.Greater(shots, 20); Assert.Greater(hits, 0); Assert.Less(hits, shots);
            Assert.IsTrue(s.M.All(a => a.Tgt == idle || a.Tgt == null));
            Assert.AreEqual("aim", s.Mode(w, s.M[0]));
            var far = new Field(); var s2 = new PlayerSquad(2); s2.Regroup(far); int n2 = 0; s2.Fired += (a, t, mz, end, hit, dmg) => n2++;
            far.Enemy(0, -95, "combat"); far.Run(s2, 6); Assert.AreEqual(0, n2, "80 m-dən uzağa atəş");
        }

        [Test]
        public void Absorb_TheNearerMateTakesTheRound()
        {
            var w = new Field(); var s = new PlayerSquad(2); s.Regroup(w);
            var e = w.Enemy(0, -40, "combat");
            s.M[0].X = 0; s.M[0].Z = -15; s.M[1].X = 5; s.M[1].Z = 6;
            int taken = 0, hurt = 0;
            for (int i = 0; i < 200; i++) { var m = s.Absorb(w, e, false, .78, 8, 0, 1.45, -39.25, out bool hit); if (m != null) { taken++; Assert.AreSame(s.M[0], m); if (hit) hurt++; } s.M[0].Hp = 100; s.M[0].Wound = false; }
            Assert.AreEqual(200, taken);                 // 25 m vs the player's 40: always his
            Assert.That(hurt, Is.InRange(30, 90));       // p = min(.6, .2 · .78 · (1 + (1 − 25/60))) ≈ .25
            s.M[0].Z = -1; s.M[0].X = 8;                 // farther than the player: never
            Assert.IsNull(s.Absorb(w, e, false, .78, 8, 0, 1.45, -39.25, out _));
        }

        [Test]
        public void Down_Crawls_BleedsOut_OrRevived()
        {
            var w = new Field(); var s = new PlayerSquad(3); s.Regroup(w);
            var radio = new List<string>(); s.Radio += radio.Add;
            var a = s.M[2];
            s.Hurt(w, a, 60); Assert.AreEqual("Ramil: Yaralandım! Döyüşü davam etdirirəm!", radio.Last()); Assert.IsFalse(a.Dead);
            s.Hurt(w, a, 50); Assert.IsTrue(a.Dead && a.Down); StringAssert.StartsWith("Ramil: Yaralandım! Kömək edin! (60 saniyə", radio.Last());
            Assert.AreEqual(2, s.Standing);
            w.PZ = -30; double z0 = a.Z; w.Run(s, 4); Assert.Less(a.Z, z0, "sürünmədi"); Assert.Less(z0 - a.Z, 4 * .33);
            w.Run(s, 9); Assert.IsTrue(radio.Any(r => r.StartsWith("Ramil: Kömək! Qan itirirəm")));
            Assert.IsNull(s.DownNear(w)); w.PX = a.X; w.PZ = a.Z + 3; Assert.AreSame(a, s.DownNear(w));
            s.Revive(w, a); Assert.IsFalse(a.Dead); Assert.AreEqual(50, a.Hp); Assert.AreEqual("Ramil: Sağ ol, komandir! Sıradayam.", radio.Last());
            s.Hurt(w, a, 80); w.Run(s, 61);
            Assert.IsTrue(a.Gone); Assert.AreEqual("Ramil şəhid oldu. Allah rəhmət eləsin.", radio.Last()); Assert.IsNull(s.DownNear(w));
            // a blast: the player's own grenade 45, another's 120, at the centre
            var b = s.M[0]; b.Hp = 100; s.Blast(w, b.X, 1, b.Z, 7, true); Assert.AreEqual(55, b.Hp, 1e-6);
        }

        [Test]
        public void Size_Rules()
        {
            Assert.AreEqual(4, Difficulty.SquadSize(0, 0)); Assert.AreEqual(2, Difficulty.SquadSize(2, 0)); Assert.AreEqual(8, Difficulty.SquadSize(4, 8));
            Assert.AreEqual(0, PlayerSquad.SizeFor(4, true, false)); Assert.AreEqual(1, PlayerSquad.SizeFor(10, false, true));
            Assert.AreEqual(6, PlayerSquad.SizeFor(6, false, false)); Assert.AreEqual(3, PlayerSquad.SizeFor(4, false, false, 2));
            var none = new Field(); var s = new PlayerSquad(0); var said = new List<string>(); s.Radio += said.Add;
            Assert.IsFalse(s.NextOrder(none, 0, 1.6, 0, 0, 0, -1)); Assert.AreEqual("Dəstədə ayaqda olan yoxdur", said.Last());
        }
    }
}
