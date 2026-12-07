// What an enemy brain needs from the world, in the old game's coordinates (x east, y up, z = −Unity z). The Unity side
// (BQ.Gameplay.EnemyDirector) fills it each frame; tests fill it by hand.
using System;
using System.Collections.Generic;

namespace BQ.Core.Ai
{
    /// <summary>The player as the enemies sense him (x.player of the old game).</summary>
    public sealed class AiPlayer
    {
        public double X, Y, Z;                 // feet
        public double HeadX, HeadY, HeadZ;     // eye
        public double Vx, Vz;
        public double EyeH = 1.62;
        public bool Crouch, Prone, Sprinting, Dead, Hidden;
        public double LeanT;
    }

    /// <summary>A noise (x.sounds): gunshot, explosion, step, impact, throw.</summary>
    public struct AiSound
    {
        public int Seq; public double X, Y, Z, Radius, T; public string Type, Src;
    }

    /// <summary>A live grenade the enemies may run from.</summary>
    public struct AiGrenade
    {
        public double X, Z, Fuse; public bool Smoke; public object Owner;
    }

    public interface IAiWorld
    {
        double Time { get; }
        AiPlayer Player { get; }
        EnemyStats Stats { get; }               // Ss()
        string DiffKey { get; }
        double FogFar { get; }                  // x.world.fogFar (0 = none)
        bool SafeStart { get; }                 // x.safeT > 0
        double Rand();                          // Math.random()
        bool Blocked(double x, double y, double z, double tx, double ty, double tz);   // ms()
        bool Smoke(double x, double y, double z, double tx, double ty, double tz);     // jo()
        bool Bullet(double x, double y, double z, double dx, double dy, double dz, double len, out BQ.Core.Player.BoxWorld.BulletHit hit);   // ao()
        double Ground(double x, double z);
        bool Walkable(double x, double z);      // $i() where there is no nav grid
        NavGrid Nav { get; }                    // pi (null: straight lines, Walkable)
        CoverGrid Covers { get; }               // x.coverGrid (null: no cover)
        int PathBudget { get; set; }            // x.pathBudget: A* searches left this frame
        int CoverBudget { get; set; }           // x.coverBudget: cover searches left this frame
        /// <summary>Ig + ro: push a soldier body (r .33, 1.7 m tall) out of boxes and stand it on the ground / box top.</summary>
        void Settle(ref double x, ref double y, ref double z);
        IReadOnlyList<AiSound> Sounds { get; }
        int SoundSeq { get; }
        IReadOnlyList<AiGrenade> Grenades { get; }
        IReadOnlyList<EnemyBrain> Enemies { get; }
        /// <summary>An enemy rifle round (M2): hit → the player takes the damage; the world draws the tracer / impact.</summary>
        void EnemyShot(EnemyBrain e, EnemyShot.Result r);
        /// <summary>The player's squad takes the round instead (the old x.psq.absorb, before M2): true = the round is spent on a mate.</summary>
        bool Absorb(EnemyBrain e, bool sniper) => false;
        void Noise(double x, double y, double z, double radius, string type, string src);   // Er()
        double NextEnemyGrenade { get; set; }   // x.nextEnemyGrenade: one enemy grenade every 14–22 s map-wide
        /// <summary>w2(): an enemy frag leaves the hand (old coordinates, velocity, fuse).</summary>
        void EnemyGrenade(EnemyBrain e, double x, double y, double z, double vx, double vy, double vz, double fuse);
    }

    static class AiMath
    {
        public static double G(double x, double z) => Math.Sqrt(x * x + z * z);
        /// <summary>dr(): wrap to (−π, π].</summary>
        public static double Wrap(double a) { while (a > Math.PI) a -= 2 * Math.PI; while (a <= -Math.PI) a += 2 * Math.PI; return a; }
        /// <summary>_h(): the old yaw from (x,z) facing (tx,tz); forward is (−sin yaw, −cos yaw).</summary>
        public static double YawTo(double x, double z, double tx, double tz) => Math.Atan2(-(tx - x), -(tz - z));
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
    }
}
