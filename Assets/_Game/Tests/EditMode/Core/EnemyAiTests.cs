// T5.1 — the old enemy's senses and trigger (Pl.perceive / hear / burst, M2) on an open flat field.
using System;
using System.Collections.Generic;
using BQ.Core;
using BQ.Core.Ai;
using BQ.Core.Player;
using NUnit.Framework;

namespace BQ.Tests
{
    public class EnemyAiTests
    {
        sealed class Field : IAiWorld
        {
            public double T; readonly Random rng;
            public Field(int seed) { rng = new Random(seed); FireTokens.Reset(); }
            public double Time => T;
            public AiPlayer Player { get; } = new AiPlayer();
            public EnemyStats Stats { get; set; } = new EnemyStats { Name = "Normal", Acc = .78, Dmg = 8, React = 1, Detect = 1.05, Hp = 100, Atk = 4 };
            public string DiffKey => "normal";
            public double FogFar => 0;
            public bool SafeStart => false;
            public double Rand() => rng.NextDouble();
            public Func<double, double, double, double, double, double, bool> Wall = (a, b, c, d, e, f) => false;
            public bool Blocked(double x, double y, double z, double tx, double ty, double tz) => Wall(x, y, z, tx, ty, tz);
            public bool Smoke(double x, double y, double z, double tx, double ty, double tz) => false;
            public bool Bullet(double x, double y, double z, double dx, double dy, double dz, double len, out BoxWorld.BulletHit hit)
            {
                hit = default;
                if (dy >= 0) return false;
                double t = -y / dy; if (t > len) return false;
                hit = new BoxWorld.BulletHit { T = t, Terrain = true, Ny = 1, Mat = "dirt" }; return true;
            }
            public double Ground(double x, double z) => 0;
            public bool Walkable(double x, double z) => true;
            public readonly List<AiSound> sounds = new List<AiSound>(); public int seq;
            public IReadOnlyList<AiSound> Sounds => sounds;
            public int SoundSeq => seq;
            public readonly List<AiGrenade> grenades = new List<AiGrenade>();
            public IReadOnlyList<AiGrenade> Grenades => grenades;
            public readonly List<EnemyBrain> enemies = new List<EnemyBrain>();
            public IReadOnlyList<EnemyBrain> Enemies => enemies;
            public int Hits, Rounds; public double Damage;
            public void EnemyShot(EnemyBrain e, EnemyShot.Result r) { Rounds++; if (r.Hit) { Hits++; Damage += r.Damage; } }
            public void Noise(double x, double y, double z, double radius, string type, string src) { sounds.Add(new AiSound { Seq = ++seq, X = x, Y = y, Z = z, Radius = radius, Type = type, Src = src }); }

            public void Stand(double x, double z, bool crouch = false)
            {
                var p = Player; p.X = x; p.Y = 0; p.Z = z; p.Crouch = crouch; p.HeadX = x; p.HeadZ = z; p.HeadY = crouch ? 1.12 : 1.62; p.EyeH = p.HeadY;
            }

            public EnemyBrain Enemy(string role = "rifle", double yaw = 0)
            {
                var e = new EnemyBrain(this, enemies.Count, role, 0, 0, yaw); var s = new Squad("g" + enemies.Count); s.Add(e); enemies.Add(e); return e;
            }

            /// <summary>Runs the world at 60 fps until done or the time limit; returns the time it took.</summary>
            public double Run(double limit, Func<bool> done)
            {
                double t0 = T;
                while (T - t0 < limit && !done())
                {
                    T += 1 / 60.0; FireTokens.Update(this, 1 / 60.0);
                    foreach (var e in enemies) { e.Squad.Update(this, 1 / 60.0); e.Update(this, 1 / 60.0); }
                }
                return T - t0;
            }
        }

        [Test]
        public void NoticeTime_AsOldFormula()
        {
            // v = (.8 + 3.6·c/sight)·stance·…·fog·detect
            Assert.AreEqual(2.3 * 1.05, EnemyBrain.NoticeTime(50, 120, false, false, false, false, false, false, 0, 1.05, false, false), 1e-9);
            Assert.AreEqual(2.3 * 2 * 1.05, EnemyBrain.NoticeTime(50, 120, false, true, false, false, false, false, 0, 1.05, false, false), 1e-9);
            Assert.AreEqual(2.3 * 3.2 * 1.5 * 1.8, EnemyBrain.NoticeTime(50, 120, true, false, false, false, false, true, 80, 1, false, false), 1e-9);
            Assert.AreEqual(.5, EnemyBrain.NoticeTime(2, 120, false, false, false, false, false, false, 0, 1, false, true), 1e-9);
        }

        [Test]
        public void Spots_PlayerInFront_InNoticeTime()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var w = new Field(seed); var e = w.Enemy();
                w.Stand(0, -50);                                    // old forward (yaw 0) is −z
                double t = w.Run(30, () => e.State == "combat");
                double v = EnemyBrain.NoticeTime(50, 120, false, false, false, false, false, false, 0, 1.05, false, false);
                Assert.AreEqual("combat", e.State, $"seed {seed}");
                Assert.That(t, Is.InRange(v * .55, v * 1.25), $"seed {seed}: {t:0.00}s vs {v:0.00}s");
            }
        }

        [Test]
        public void Behind_OrWalled_NeverSpots_ButHearsShot()
        {
            var w = new Field(1); var e = w.Enemy();
            w.Stand(0, 30);                                         // behind him (+z)
            w.Run(10, () => false);
            Assert.AreNotEqual("combat", e.State); Assert.AreEqual(0, e.Awareness, 1e-9);

            var w2 = new Field(2); var e2 = w2.Enemy(); w2.Stand(0, -30); w2.Wall = (a, b, c, d, f, g) => true;
            w2.Run(10, () => false);
            Assert.AreNotEqual("combat", e2.State);
            w2.Noise(0, 1.5, -30, 90, "gunshot", "player");        // the player fires: 30 m < 45 → straight to combat
            w2.Run(1, () => e2.State == "combat");
            Assert.AreEqual("combat", e2.State);
            Assert.AreEqual(-30, e2.LastZ, 30 * .12 + 1e-9);
        }

        [Test]
        public void Bursts_Magazine_Reload_AndHits()
        {
            var w = new Field(3); var e = w.Enemy(); w.Stand(0, -25);
            e.EnterCombat(w, true);
            w.Run(20, () => false);
            Assert.That(w.Rounds, Is.GreaterThan(30), "fires and reloads");
            Assert.That(w.Hits, Is.GreaterThan(0)); Assert.That(w.Hits, Is.LessThan(w.Rounds));
            Assert.That(w.Damage / w.Hits, Is.InRange(8 * .85, 8 * 1.15));
        }

        [Test]
        public void HitChance_AsOldM2()
        {
            // normal acc .78, 25 m, seen for 2 s, standing still player, 2nd round: .78·(1.12 − 25/105)
            Assert.AreEqual(.78 * (1.12 - 25 / 105.0), EnemyShot.Chance(.78, 1, false, 25, 2, false, false, false, false, false, 0, 1), 1e-9);
            // first round halves, crouch .7, seen .9 s → .5 of the ramp
            Assert.AreEqual(.78 * (1.12 - 25 / 105.0) * .5 * .7 * .5, EnemyShot.Chance(.78, 1, false, 25, .9, false, false, false, true, false, 0, 0), 1e-9);
            // far: floor .14; sniper .85 under 200 m
            Assert.AreEqual(.78 * .14, EnemyShot.Chance(.78, 1, false, 300, 5, false, false, false, false, false, 0, 1), 1e-9);
            Assert.AreEqual(.78 * .85, EnemyShot.Chance(.78, 1, true, 150, 5, false, false, false, false, false, 0, 1), 1e-9);
        }

        [Test]
        public void RunsFromGrenade_AndDies()
        {
            var w = new Field(4); var e = w.Enemy(); w.Stand(0, -40);
            w.grenades.Add(new AiGrenade { X = 1, Z = 1, Fuse = 2 });
            w.Run(.2, () => false);
            Assert.AreEqual("flee", e.State);
            w.grenades.Clear(); w.Run(3, () => e.State != "flee");
            Assert.That(Math.Sqrt(e.X * e.X + e.Z * e.Z), Is.GreaterThan(5));
            bool died = false; e.Died += _ => died = true;
            Assert.IsFalse(e.Damage(w, 60, 0, -40)); Assert.That(e.State, Is.EqualTo("combat").Or.EqualTo("flee"));
            Assert.IsTrue(e.Damage(w, 60, 0, -40)); Assert.IsTrue(died && e.Dead);
        }
    }
}
