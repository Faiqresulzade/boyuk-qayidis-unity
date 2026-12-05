// T4.1 — the old player's movement (2.9.16 `update()` + the camera part of `updateCamera()`), engine-free and exact:
// speeds, acceleration, eye heights, crouch / prone transitions, sprint rules, ADS / lean / water / wire factors,
// slope sliding, step-up and step-down, jump and gravity, fall damage, health regen, footstep cadence, head bob, lean,
// landing dip, FOV. Old coordinates (x east, y up, z south; yaw 0 looks −z). Parity vectors: data/export/vectors/
// player_motor.json (tools/export/vectors_player.js, the old update() on a flat empty world).
using System;

namespace BQ.Core.Player
{
    /// <summary>What the motor asks the world (the old ve / ro / uv / Ta / zH / Ig / Ev).</summary>
    public interface IMotorWorld
    {
        /// <summary>Terrain height (old ve).</summary>
        double Ground(double x, double z);
        /// <summary>Highest support under a cylinder of radius r at x, z for feet at y: the ground or the top of a solid
        /// box no higher than y + 0.5 (old ro).</summary>
        double Support(double x, double z, double y, double r);
        /// <summary>Terrain gradient (old uv): dx, dz and its length.</summary>
        void Slope(double x, double z, out double dx, out double dz, out double m);
        bool Water(double x, double z);
        bool Wire(double x, double z);
        /// <summary>Push a vertical cylinder (r, feet y0 … head y1) out of solid boxes (old Ig).</summary>
        void Collide(ref double x, ref double z, double r, double y0, double y1);
        /// <summary>Distance to the first box along a horizontal ray, or a negative number when nothing is within len (old Ev).</summary>
        double Ray(double x, double y, double z, double dx, double dz, double len);
        double MinX { get; }
        double MaxX { get; }
        double MinZ { get; }
        double MaxZ { get; }
    }

    /// <summary>One frame of input, as the old keys / touch stick give it.</summary>
    public struct MotorInput
    {
        public double Forward, Right;          // −1 … 1 (W/S, D/A)
        public bool HasAnalog; public double AnalogX, AnalogY, AnalogMag;   // touch stick (used when mag > 0.08)
        public bool Sprint;                    // Shift / touch sprint
        public bool Jump;                      // Space held
        public bool Aim;                       // right mouse / ADS button held
        public bool Fire;                      // left mouse (sprinting while firing turns into run-fire)
        public bool CanAim;                    // no knife / switch / reload in progress
        public bool CanFire;                   // the old "h": not reloading / throwing / knifing, mag not empty or holstered
    }

    public sealed class PlayerMotor
    {
        public const double Radius = 0.35, EyeStand = 1.65, EyeCrouch = 1.05, EyeProne = 0.42;
        public const double SpeedWalk = 5, SpeedSprint = 8.2, SpeedCrouch = 2.6, SpeedProne = 1.25, SpeedProneTps = 0.7;
        public const double AccelGround = 14, AccelAir = 3, JumpSpeed = 5.6, Gravity = 18, StepDown = 0.6, SlopeMax = 1.9;
        public const double FallSafe = 8, FallDamagePerM = 8, RegenDelay = 5, RegenRate = 18, RegenCap = 0.6, RunFireWindow = 0.35;

        // state (old field names in comments)
        public double X, Y, Z, Vx, Vy, Vz, Yaw, Pitch;
        public double EyeH = EyeStand, CrouchT, ProneT, AdsT, Lean, LeanT;
        public bool Crouch, Prone, OnGround = true, Sprinting, CanJump = true, InWater, InWire, Holstered, Tps, Dead;
        public double? FallStartY;
        public double Bob, StepAcc, LandT, Fatigue, SprintK, RunFireT;
        public bool RunFire;
        public double Health = 100, MaxHealth = 100, LastDmg = -99, Time, InvulnUntil = -1;

        /// <summary>A footstep: volume (0.05 crouch/prone, 0.2 sprint, 0.12 walk) and the noise radius enemies hear (0 = none).</summary>
        public event Action<double, double> Step;
        /// <summary>Landing after a fall (metres fallen).</summary>
        public event Action<double> Landed;
        public event Action<double> Damaged;

        public void Spawn(double x, double z, double yaw, IMotorWorld w)
        {
            X = x; Z = z; Y = w.Ground(x, z); Vx = Vy = Vz = 0; Yaw = yaw; Pitch = 0;
            Health = MaxHealth; Dead = false; LastDmg = -99;
            Crouch = Prone = false; CrouchT = ProneT = 0; Lean = LeanT = 0; FallStartY = null; OnGround = true;
        }

        static double Lerp(double a, double b, double t) => a + (b - a) * t;
        static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
        static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);

        /// <summary>The old takeDamage for the motor's own damage (falls): every hit counts twice.</summary>
        /// <summary>Helmet and vest (T4.7); null = none.</summary>
        public Armor Armor;

        /// <summary>The old takeDamage: the armour takes its share (hits with a body part, blasts), the rest × 2.</summary>
        public double TakeDamage(double amount, string part = null, bool blast = false)
        {
            if (Dead || Time < InvulnUntil) return 0;
            if (Armor != null && (part != null || blast)) amount = Armor.Reduce(amount, part, blast);
            amount *= 2;
            Health -= amount; LastDmg = Time;
            Damaged?.Invoke(amount);
            if (Health <= 0) { Health = 0; Dead = true; }
            return amount;
        }

        public void Update(double t, in MotorInput inp, IMotorWorld w)
        {
            Time += t;
            if (Dead) return;
            bool prone = Prone, crouch = Crouch && !prone;
            CrouchT = Lerp(CrouchT, crouch ? 1 : 0, Math.Min(1, t * 10));
            ProneT = Lerp(ProneT, prone ? 1 : 0, Math.Min(1, t * 4.5));
            EyeH = Lerp(Lerp(EyeStand, EyeCrouch, CrouchT), EyeProne, ProneT);
            double r = inp.Forward, a = inp.Right, o = 1;
            if (inp.HasAnalog && inp.AnalogMag > .08) { r = inp.AnalogY; a = inp.AnalogX; o = Math.Max(.35, inp.AnalogMag); }
            bool aim = inp.Aim && inp.CanAim && !Holstered;
            AdsT = Lerp(AdsT, aim ? 1 : 0, Math.Min(1, t * 12));
            bool c = inp.Sprint && r > 0 && !crouch && !prone && AdsT < .3 && OnGround && Math.Abs(LeanT) < .3;
            bool h = inp.Fire && inp.CanFire;
            RunFireT = c && h ? RunFireWindow : Math.Max(0, RunFireT - t);
            RunFire = c && RunFireT > 0;
            Sprinting = c && !RunFire;
            if (Sprinting && Crouch) Crouch = false;
            double d = Sprinting ? SpeedSprint : prone ? (Tps ? SpeedProneTps : SpeedProne) : crouch ? SpeedCrouch : SpeedWalk;
            if (Holstered && !prone) d *= 1.13;
            if (ProneT > .15 && ProneT < .85) d *= .3;
            if (Math.Abs(LeanT) > .3) d *= .7;
            if (AdsT > .5) d *= .6;
            InWater = w.Water(X, Z) && Y < w.Ground(X, Z) + .3;
            if (InWater) d *= .6;
            InWire = w.Wire(X, Z);
            if (InWire) d *= .32;
            double u = Math.Sin(Yaw), f = Math.Cos(Yaw), p = -u * r + f * a, m = -f * r - u * a, g = Hypot(p, m);
            if (g > 0) { p /= g; m /= g; }
            double k = OnGround ? AccelGround : AccelAir;
            Vx = Lerp(Vx, p * d * o, Math.Min(1, k * t));
            Vz = Lerp(Vz, m * d * o, Math.Min(1, k * t));
            w.Slope(X, Z, out double sdx, out double sdz, out double sm);
            bool nearGround = Math.Abs(Y - w.Ground(X, Z)) < .25;
            if (OnGround && nearGround && sm > SlopeMax) { Vx -= sdx / sm * 9 * t; Vz -= sdz / sm * 9 * t; }
            double px = X, pz = Z;
            bool Can(double nx, double nz)
            {
                if (w.Support(nx, nz, Y, Radius) > Y + .5) return false;
                double gN = w.Ground(nx, nz), gO = w.Ground(X, Z), dist = Hypot(nx - X, nz - Z);
                return !(OnGround && dist > 1e-4 && gN > Y + .02 && (gN - gO) / dist > SlopeMax);
            }
            double zx = X + Vx * t;
            if (Can(zx, Z)) X = zx; else Vx = 0;
            double zz = Z + Vz * t;
            if (Can(X, zz)) Z = zz; else Vz = 0;
            w.Collide(ref X, ref Z, Radius, Y, Y + EyeH + .1);
            X = Clamp(X, w.MinX + 2, w.MaxX - 2); Z = Clamp(Z, w.MinZ + 2, w.MaxZ - 2);
            double s = w.Support(X, Z, Y, Radius);
            if (OnGround)
            {
                if (s >= Y - StepDown)
                {
                    Y = Lerp(Y, s, Math.Min(1, t * 20));
                    if (Math.Abs(Y - s) < .02) Y = s;
                    Vy = 0;
                }
                else { OnGround = false; FallStartY = Y; }
                if (inp.Jump && CanJump && ProneT < .1 && CrouchT < .5) { Vy = JumpSpeed; OnGround = false; FallStartY = Y; CanJump = false; }
            }
            else
            {
                Vy -= Gravity * t; Y += Vy * t;
                if (Y <= s)
                {
                    double fall = (FallStartY ?? Y) - s;
                    Y = s; OnGround = true;
                    if (fall > FallSafe) { double dmg = (fall - FallSafe) * FallDamagePerM; if (dmg > 0) TakeDamage(dmg); }
                    if (fall > 1) Landed?.Invoke(fall);
                    LandT = Math.Min(.12, .03 + fall * .02);
                    Vy = 0;
                }
            }
            if (!inp.Jump) CanJump = true;
            double moved = Hypot(X - px, Z - pz);
            if (OnGround && moved > 0)
            {
                StepAcc += moved; Bob += moved * (Sprinting ? 1.5 : 1.9);
                double every = Sprinting ? 2.6 : 2.1;
                if (StepAcc > every)
                {
                    StepAcc = 0;
                    double vol = CrouchT > .5 || ProneT > .5 ? .05 : Sprinting ? .2 : .12;
                    Step?.Invoke(vol, !Crouch && !Prone ? (Sprinting ? 16 : 6) : 0);
                }
            }
            Fatigue = Clamp(Fatigue + (Sprinting && moved > 0 ? t / 9 : -t / 6), 0, 1);
            if (Time - LastDmg > RegenDelay && Health < MaxHealth * RegenCap) Health = Math.Min(MaxHealth * RegenCap, Health + RegenRate * t);
        }

        // ------------------------------------------------------------------ camera (the old updateCamera, movement part)
        public double HeadX, HeadY, HeadZ, CamX, CamY, CamZ, CamRoll, Fov;

        /// <summary>Head / eye after lean (clamped by walls), bob, landing dip; roll; FOV for the aspect and the weapon zoom
        /// (old: base = 2·atan(1.1918 / aspect) in 55…75°, ADS → base · zoom / 75, sprint +4°).</summary>
        public void UpdateCamera(double t, IMotorWorld w, double aspect, double zoom)
        {
            double i = OnGround ? Math.Min(1, Hypot(Vx, Vz) / 5) : 0;
            double s = Math.Sin(Bob * 2) * .045 * i * (1 - AdsT * .8);
            double r = Prone || Sprinting ? 0 : Lean;
            double a = Lerp(LeanT, r, Math.Min(1, t * 9));
            double o = Math.Cos(Yaw), l = -Math.Sin(Yaw), c = Y + EyeH;
            if (Math.Abs(a) > .01)
            {
                double b = Math.Sign(a), hit = w.Ray(X, c, Z, o * b, l * b, .62);
                double free = hit >= 0 ? Math.Max(0, hit - .18) / .44 : 1;
                if (Math.Abs(a) > free) a = b * free;
            }
            LeanT = a;
            double hh = a * .44;
            HeadX = X + o * hh; HeadY = c - Math.Abs(a) * .07; HeadZ = Z + l * hh;
            LandT = Math.Max(0, LandT - t * .6);
            double dip = Math.Sin(Math.Min(1, LandT / .12) * Math.PI) * LandT;
            CamX = HeadX; CamY = HeadY + s - dip; CamZ = HeadZ;
            CamRoll = Math.Sin(Bob) * .004 * i - a * .13;
            SprintK = Lerp(SprintK, Sprinting ? 1 : 0, Math.Min(1, t * 5));
            double fb = Clamp(2 * Math.Atan(1.1918 / Math.Max(1, aspect)) * 180 / Math.PI, 55, 75);
            Fov = Lerp(fb, fb * zoom / 75, AdsT) + SprintK * 4;
        }

        /// <summary>Mouse / touch look (old addLookDelta): sensitivity 0.0022 rad a pixel × the setting, ADS uses the
        /// ADS setting scaled by the weapon zoom; pitch −1.5 … 1.5 (−0.75 prone).</summary>
        public void Look(double dx, double dy, double sens, double sensAds, double zoom, bool invertY)
        {
            double s = .0022 * Lerp(sens, sensAds * Math.Min(1, zoom / 52), AdsT);
            Yaw -= dx * s;
            Pitch -= dy * s * (invertY ? -1 : 1);
            Pitch = Clamp(Pitch, ProneT > .5 ? -.75 : -1.5, 1.5);
        }
    }
}
