// One enemy soldier's mind — the old Pl class (perceive / hear / investigate / enterCombat / damage / burst / update),
// engine-free, in old coordinates. Perception, hearing, the states idle / patrol / investigate / flee / combat, the fire
// token, bursts, magazines and reloads, fleeing grenades, flinch and suppression are the old rules line for line.
// Combat tactics as the old combat() / decide(): cover points (findCover: advance / retreat / flank / normal scoring),
// move → hide → peek → return, overwatch with strafing, push, search, flank moves; mg and sniper stay put (combatStatic).
// Paths on the old nav grid (NavGrid, A* with the per-frame budgets), unstick. Not ported yet: garrison windows,
// rescue / drag of the wounded, enemy grenades, ally-attack and retreat orders, animation-driven hit spheres.
using System;
using System.Collections.Generic;

namespace BQ.Core.Ai
{
    public sealed class EnemyBrain
    {
        public static readonly Dictionary<string, double> RangeOf = new Dictionary<string, double> { { "rifle", 95 }, { "mg", 130 }, { "sniper", 210 } };   // X4

        public readonly int Id; public readonly string Role; public readonly bool Static, Wave;
        public readonly double HomeX, HomeZ, HomeYaw;
        public readonly double Aggr, React, Patience;
        public readonly double[][] Patrol;
        public Squad Squad;
        public object Tag;                                   // the Unity soldier
        public double? FixedY;                               // t.y: placed on a roof / tower
        public double[][] Windows;                           // garrison: this floor's windows [x, z, nx, nz] (null: no garrison)
        double[] winMove; double winT = 3;

        public double X, Y, Z, Vx, Vz, Yaw, TargetYaw, AimPitch;
        public string State, Tac = "none", Role2 = "hold";
        public double Awareness, LastX, LastY, LastZ, LastSeenT = -99; public double? SeenStart;
        public bool CanSee, WasSeeing, Dead, Crouch, HasTok;
        public double CrouchT, Health, ReactT, BurstCd, FireT, Suppression, NextThink, ReloadT, AlertIn = -1, DecideT, HideT;
        public int BurstLeft, BurstIdx, Mag, Grenades, LastSoundSeq;
        public double InvX, InvZ, InvT, FleeX, FleeZ, FleeT, PanicT, LookT, LookBase, WanderT, AimHold, Flinch, ExclaimT, SignalT, RoleSince, TokT, TokScore;
        public double MuzzleX, MuzzleY, MuzzleZ;
        public bool OutRange;
        public double AimT;                                  // sniper: time on target (the glint shows while > 0)
        public double ThrowT = -1; double[] throwJob;        // a grenade throw in progress (released at .55 s)
        public int Shots;                                    // rounds fired (for the driver's sound / flash)
        public bool Moving => AiMath.G(Vx, Vz) > .3;
        List<double[]> path; int pathIdx; double[] pendingGoal; double progD = 1e9, progT, waitT, pathT = -9; int patrolIdx, stuckN;
        public CoverPoint Cover;
        public double PeekT, StrafeT, StrafeLeft, FlankedT = -99; public int PeekN; int strafeDir = 1;
        public double HomeXNow, HomeZNow;
        bool HasPath => path != null;
        public double DeathYaw;                              // fall direction (old yaw) when killed

        public EnemyBrain(IAiWorld w, int id, string role, double x, double z, double yaw = 0, bool isStatic = false, bool wave = false, double? aggr = null, double[][] patrol = null)
        {
            Id = id; Role = role ?? "rifle";
            Static = isStatic || Role == "sniper" || Role == "mg";
            Wave = wave; HomeX = HomeXNow = x; HomeZ = HomeZNow = z; HomeYaw = yaw; Patrol = patrol;
            Aggr = aggr ?? Rt(w, .1, 1); React = Rt(w, .85, 1.25); Patience = Rt(w, .7, 1.35);
            X = x; Z = z; Y = w.Ground(x, z); Yaw = TargetYaw = LookBase = yaw;
            Reset(w);
        }

        public void Reset(IAiWorld w)
        {
            Dead = false;
            Health = (Role == "mg" ? 130 : 100) * (w.DiffKey == "hard" ? 1.3 : 1);
            State = Patrol != null ? "patrol" : "idle";
            Awareness = 0; LastX = X; LastY = Y; LastZ = Z; LastSeenT = -99; CanSee = false;
            path = null; pathIdx = 0; patrolIdx = 0; Tac = "none"; Cover = null; stuckN = 0; Crouch = false; CrouchT = 0; ReactT = 0;
            BurstLeft = BurstIdx = 0; BurstCd = FireT = 0; Suppression = 0; NextThink = Rt(w, 0, .2);
            LastSoundSeq = w.SoundSeq; Grenades = Static ? 0 : w.DiffKey == "hard" ? 2 : 1;
            Mag = MagSize; ReloadT = 0; AlertIn = -1; Role2 = "hold"; RoleSince = w.Time;
            waitT = Rt(w, 0, 2); Flinch = 0; AimPitch = 0; ExclaimT = 0; LookT = 0; LookBase = Yaw; WanderT = Rt(w, 4, 12); DecideT = 0; SignalT = 0; AimHold = 0; PanicT = 0;
            if (Wave)   // a wave soldier comes fighting, knowing where the player is
            { State = "combat"; Awareness = 1; LastX = w.Player.X; LastY = w.Player.Y; LastZ = w.Player.Z; LastSeenT = w.Time - 3; Role2 = "assault"; }
        }

        int MagSize => Role == "mg" ? 80 : Role == "sniper" ? 5 : 30;
        public double EyeY => Y + AiMath.Lerp(1.62, 1.12, CrouchT);
        public double EffRange() => (RangeOf.TryGetValue(Role, out var r) ? r : 95) * (Windows != null ? 1.1 : 1);
        public double DistP(IAiWorld w) => AiMath.G(w.Player.X - X, w.Player.Z - Z);
        public double SightRange(IAiWorld w)
        {
            double t = w.FogFar > 0 ? w.FogFar : 100, e = Math.Min(t * .95, Role == "sniper" ? 190 : 120);
            return State == "combat" ? e * 1.25 : e;
        }

        // ---------------------------------------------------------------- senses

        public void Perceive(IAiWorld w, double t)
        {
            var e = w.Player;
            WasSeeing = CanSee; CanSee = false;
            if (e.Dead || e.Hidden) return;
            double i = EyeY, s = e.HeadX, r = e.HeadY, a = e.HeadZ, o = s - X, l = a - Z, c = AiMath.G(o, l), h = SightRange(w);
            if (c > h) { Decay(w, t); return; }
            if (w.SafeStart && c > 30) { Decay(w, t); return; }
            double d = Math.Atan2(-o, -l), u = Math.Abs(AiMath.Wrap(d - Yaw));
            double f = State == "combat" ? 1.9 : Role == "sniper" ? .75 : 1.1;
            bool p = c < 3.2 && !e.Crouch && !e.Prone;
            if (u > f && !p) { Decay(w, t); return; }
            double m = e.X + (s - e.X) * .5, g = e.Z + (a - e.Z) * .5;
            bool clear = (!w.Blocked(X, i, Z, s, r - .05, a) || !w.Blocked(X, i, Z, m, e.Y + e.EyeH * .55, g)) && !w.Smoke(X, i, Z, s, r, a);
            if (!clear) { Decay(w, t); return; }
            if (!WasSeeing && w.Time - LastSeenT > .6) SeenStart = w.Time;
            CanSee = true; LastSeenT = w.Time; LastX = e.X; LastY = e.Y; LastZ = e.Z;
            if (State == "combat") { Squad.Report(w, e.X, e.Y, e.Z); return; }
            bool b = AiMath.G(e.Vx, e.Vz) > .8;
            double v = .8 + 3.6 * (c / h);
            if (e.Prone) v *= b ? 2.2 : 3.2; else if (e.Crouch) v *= b ? 1.5 : 2;
            if (Math.Abs(e.LeanT) > .5) v *= 1.3;
            if (e.Sprinting) v *= .55;
            if (u > .6) v *= 1.5;
            double fog = (w.FogFar > 0 ? w.FogFar : 150) < 95 ? 1.8 : 1;
            v *= fog * w.Stats.Detect;
            if (State == "investigate") v *= .6;
            if (p) v = .5;
            Awareness += t / v;
            if (Awareness >= 1) { EnterCombat(w, true); Squad.Report(w, e.X, e.Y, e.Z); }
            else if (Awareness > .35 && State != "investigate") Investigate(w, e.X, e.Z);
            else if (Awareness > .15) TargetYaw = d;
        }

        /// <summary>How long a calm enemy at distance c needs to notice the player (seconds; the old v), for tests.</summary>
        public static double NoticeTime(double c, double sight, bool prone, bool crouch, bool moving, bool lean, bool sprint, bool offCentre, double fogFar, double detect, bool investigating, bool close)
        {
            double v = .8 + 3.6 * (c / sight);
            if (prone) v *= moving ? 2.2 : 3.2; else if (crouch) v *= moving ? 1.5 : 2;
            if (lean) v *= 1.3; if (sprint) v *= .55; if (offCentre) v *= 1.5;
            v *= ((fogFar > 0 ? fogFar : 150) < 95 ? 1.8 : 1) * detect;
            if (investigating) v *= .6;
            return close ? .5 : v;
        }

        void Decay(IAiWorld w, double t)
        {
            if (State != "combat" && w.Time - LastSeenT > 2.5) Awareness = Math.Max(0, Awareness - t * .07);
        }

        public void Hear(IAiWorld w)
        {
            var t = w.Sounds;
            for (int k = 0; k < t.Count; k++)
            {
                var i = t[k];
                if (i.Seq <= LastSoundSeq) continue;
                double s = AiMath.G(i.X - X, i.Z - Z);
                if (s > i.Radius) continue;
                double r = s * .12;
                if (i.Type == "gunshot")
                {
                    if (i.Src == "player")
                    {
                        LastX = i.X + Rt(w, -r, r); LastY = i.Y - 1.5; LastZ = i.Z + Rt(w, -r, r);
                        if (i.Radius > 40 || s < i.Radius * .5)
                        {
                            LastSeenT = Math.Max(LastSeenT, w.Time - 2); EnterCombat(w, false);
                            if (Squad.IntelAge(w) > 1.5) Squad.Report(w, LastX, LastY, LastZ, false);
                        }
                        else { Awareness = Math.Min(.95, Awareness + .5); Investigate(w, LastX, LastZ); }
                    }
                    else if (State != "combat" && s < 70) { Awareness = Math.Max(Awareness, .7); Investigate(w, i.X + Rt(w, -6, 6), i.Z + Rt(w, -6, 6)); }
                }
                else if (i.Type == "explosion")
                {
                    if (State != "combat")
                    {
                        Awareness = Math.Max(Awareness, .8); LastX = i.X; LastY = i.Y; LastZ = i.Z;
                        if (s < 45) { EnterCombat(w, false); if (Squad.IntelAge(w) > 3) Squad.Report(w, i.X + Rt(w, -8, 8), i.Y, i.Z + Rt(w, -8, 8), false); }
                        else Investigate(w, i.X, i.Z);
                    }
                }
                else if ((i.Type == "step" || i.Type == "impact" || i.Type == "throw") && State != "combat")
                {
                    Awareness = Math.Min(.9, Awareness + (i.Type == "impact" ? .45 : .3));
                    LastX = i.X; LastY = i.Y; LastZ = i.Z;
                    if (Awareness > .3) Investigate(w, i.X, i.Z);
                }
            }
            LastSoundSeq = w.SoundSeq;
        }

        double Known(IAiWorld w)
        {
            if (Squad.IntelT > LastSeenT + .4) { LastX = Squad.IntelX; LastY = Squad.IntelY; LastZ = Squad.IntelZ; return w.Time - Squad.IntelT; }
            return w.Time - LastSeenT;
        }

        // ---------------------------------------------------------------- state changes

        public void Investigate(IAiWorld w, double x, double z)
        {
            if (State == "combat") return;
            State = "investigate"; InvX = x; InvZ = z; InvT = Rt(w, 6, 10) * Patience; path = null; pathT = -9;
            TargetYaw = AiMath.YawTo(X, Z, x, z);
        }

        /// <summary>Spotted (true: by sight — the HUD's "spotted" and the alert sting) or alerted.</summary>
        public event Action<EnemyBrain> Spotted;

        public void EnterCombat(IAiWorld w, bool seen)
        {
            bool e = State == "combat";
            State = "combat"; Awareness = 1; AlertIn = -1;
            if (e) return;
            if (!Static && w.Time - Squad.SignalAt > 8) { Squad.SignalAt = w.Time; SignalT = 1.1; }
            ReactT = Rt(w, .6, 1.1) * w.Stats.React * React;
            ExclaimT = 2.2; Tac = "none"; DecideT = Rt(w, 0, .4);
            if (!seen) return;
            Spotted?.Invoke(this);
            foreach (var r in w.Enemies)
                if (!r.Dead && r.Squad != Squad && r.State != "combat" && Dist3(r) < 26) r.Squad.Report(w, LastX, LastY, LastZ, false);
        }

        double Dist3(EnemyBrain o) { double a = o.X - X, b = o.Y - Y, c = o.Z - Z; return Math.Sqrt(a * a + b * b + c * c); }

        /// <summary>calmDown(): back to investigating the last-known spot (static ones idle, half aware).</summary>
        public void CalmDown(IAiWorld w)
        {
            if (Dead || Static) { if (!Dead) { State = "idle"; Awareness = .5; } return; }
            ReleaseCover(); Tac = "none"; Squad.DoneMove(this);
            State = "investigate"; InvX = LastX; InvZ = LastZ; InvT = 5; Awareness = .5;
        }

        public void SetRole(IAiWorld w, string t)
        {
            if (t == Role2) return;
            Role2 = t; RoleSince = w.Time;
            if (t == "flank" || t == "fallback" || t == "search") { Tac = "none"; DecideT = 0; ReleaseCover(); Squad.DoneMove(this); }
        }

        public void Suppress(IAiWorld w, double t, double? x, double? z)
        {
            if (Dead) return;
            Suppression = Math.Min(1, Suppression + t);
            if (State == "combat") return;
            Awareness = Math.Min(1, Awareness + .45);
            if (x.HasValue) { LastX = x.Value; LastY = Y; LastZ = z.Value; }
            if (Awareness >= .99) { EnterCombat(w, false); Squad.Report(w, LastX, LastY, LastZ, false); }
            else Investigate(w, LastX, LastZ);
        }

        /// <summary>damage(): health, flinch, suppression, a push away from the shot, intel on the shooter, fallback / flee when
        /// hurt. Returns true when this killed him.</summary>
        public bool Damage(IAiWorld w, double amount, double? fromX, double? fromZ, bool explosion = false, bool silent = false)
        {
            if (Dead) return false;
            Health -= amount; Flinch = 1;
            if (Health <= 0) { Die(w, fromX, fromZ, silent); return true; }
            Suppression = Math.Min(1, Suppression + .55);
            if (fromX.HasValue && !Static)
            {
                double i = X - fromX.Value, s = Z - fromZ.Value, r = Math.Sqrt(i * i + s * s); if (r == 0) r = 1;
                double a = Math.Min(2.2, amount / 18); Vx += i / r * a; Vz += s / r * a;
            }
            if (fromX.HasValue)
            {
                LastX = fromX.Value; LastY = w.Player.Y; LastZ = fromZ.Value;
                if (Squad.IntelAge(w) > 2) Squad.Report(w, fromX.Value + Rt(w, -3, 3), w.Player.Y, fromZ.Value + Rt(w, -3, 3), false);
            }
            EnterCombat(w, false);
            if (Tac == "peek" || Tac == "overwatch" || Tac == "push" || Tac == "none") { Tac = "none"; ReleaseCover(); }
            if (Health < 40 && !Static && Role2 != "fallback") SetRole(w, "fallback");
            if (!Static && Health < 45 && fromX.HasValue && State == "combat" && w.Rand() < .45)
            {
                State = "flee"; FleeX = fromX.Value; FleeZ = fromZ.Value; FleeT = PanicT = Rt(w, 2.2, 3.5); ReleaseCover(); path = null; Squad.DoneMove(this);
            }
            return false;
        }

        public event Action<EnemyBrain> Died;

        void Die(IAiWorld w, double? fromX, double? fromZ, bool silent)
        {
            Dead = true; Health = 0; ReleaseCover(); throwJob = null; ThrowT = -1;
            DeathYaw = fromX.HasValue ? Math.Atan2(X - fromX.Value, Z - fromZ.Value) : Yaw;
            Squad.OnDeath(this);
            Died?.Invoke(this);
            foreach (var l in w.Enemies)
            {
                if (l == this || l.Dead) continue;
                double c = l.Dist3(this);
                if (c < 10 && l.State == "combat") { l.Suppression = Math.Min(1, l.Suppression + .5); l.Flinch = .7; }
                if (c < 14 && l.State != "combat")
                {
                    l.Awareness = Math.Max(l.Awareness, silent ? .6 : 1); l.LastX = X; l.LastY = Y; l.LastZ = Z;
                    if (!silent || c < 6) { l.EnterCombat(w, false); l.Squad.Report(w, X, Y, Z, false); } else l.Investigate(w, X, Z);
                }
            }
        }

        // ---------------------------------------------------------------- the frame

        public void Update(IAiWorld w, double t)
        {
            if (Dead) return;
            var e = w.Player;
            double i = AiMath.G(e.X - X, e.Z - Z);
            bool far = i > 170 && State != "combat";
            NextThink -= t;
            if (NextThink <= 0) { double r = far ? .8 : .14; Perceive(w, r); Hear(w); NextThink = r * Rt(w, .8, 1.2); }
            if (far) { Turn(t); return; }
            Suppression = Math.Max(0, Suppression - t * .35); ExclaimT -= t; SignalT -= t; PanicT -= t;
            if (ReloadT > 0) { ReloadT -= t; if (ReloadT <= 0) Mag = MagSize; }
            if (ThrowT >= 0) StepThrow(w, t);
            if (AlertIn > 0)
            {
                AlertIn -= t;
                if (AlertIn <= 0 && State != "combat")
                {
                    LastX = Squad.IntelX + Rt(w, -3, 3); LastY = Squad.IntelY; LastZ = Squad.IntelZ + Rt(w, -3, 3);
                    LastSeenT = w.Time - 1.5; EnterCombat(w, false);
                }
                else if (State == "idle" || State == "patrol") { TargetYaw = AiMath.YawTo(X, Z, Squad.IntelX, Squad.IntelZ); Vx = Vz = 0; }
            }
            if (!Static && State != "flee")
                foreach (var o in w.Grenades)
                    if (AiMath.G(o.X - X, o.Z - Z) < 6.5 && o.Fuse > .35 && o.Owner != this && !o.Smoke)
                    {
                        State = "flee"; FleeX = o.X; FleeZ = o.Z; FleeT = o.Fuse + .4; ReleaseCover(); path = null; Squad.DoneMove(this); break;
                    }
            switch (State)
            {
                case "idle": Idle(w, t); break;
                case "patrol":
                {
                    Crouch = false;
                    if (waitT > 0) { waitT -= t; LookT -= t; if (LookT <= 0) { LookT = Rt(w, 1.5, 3); TargetYaw += Rt(w, -1, 1); } break; }
                    if (path == null) { var p = Patrol[patrolIdx]; GoTo(w, p[0], p[1]); }
                    if (FollowPath(w, t, 1.6 * (.9 + React * .1))) { path = null; patrolIdx = (patrolIdx + 1) % Patrol.Length; waitT = Rt(w, 2, 6) * Patience; }
                    break;
                }
                case "investigate":
                    Crouch = Awareness > .75 && Aggr < .5; InvT -= t;
                    if (Static) TargetYaw = AiMath.YawTo(X, Z, InvX, InvZ);
                    else
                    {
                        if (path == null && AiMath.G(InvX - X, InvZ - Z) > 2) GoTo(w, InvX, InvZ);
                        if (FollowPath(w, t, Crouch ? 1.8 : 2.4)) { LookT -= t; if (LookT <= 0) { LookT = Rt(w, 1, 2); TargetYaw += Rt(w, -1.5, 1.5); } }
                    }
                    if (InvT <= 0)
                    {
                        State = Patrol != null ? "patrol" : "idle"; path = null; Crouch = false;
                        if (Patrol == null && !Static && AiMath.G(HomeXNow - X, HomeZNow - Z) > 2.5) GoTo(w, HomeXNow, HomeZNow);
                    }
                    break;
                case "flee":
                {
                    FleeT -= t;
                    double r = X - FleeX, a = Z - FleeZ, o = AiMath.G(r, a); if (o == 0) o = 1;
                    Vx = r / o * 5.2; Vz = a / o * 5.2; TargetYaw = Math.Atan2(-r, -a); Crouch = false;
                    if (FleeT <= 0 || o > 11) { State = "combat"; Tac = "none"; DecideT = 0; Vx = Vz = 0; }
                    break;
                }
                case "combat": Combat(w, t, i); break;
            }
            Move(w, t);
            Turn(t);
        }

        void Turn(double t)
        {
            Yaw += AiMath.Wrap(TargetYaw - Yaw) * Math.Min(1, t * (State == "combat" ? 9 : 4));
            CrouchT = AiMath.Lerp(CrouchT, Crouch ? 1 : 0, Math.Min(1, t * 8));
            Flinch = Math.Max(0, Flinch - t * 4); AimHold -= t;
        }

        void Idle(IAiWorld w, double t)
        {
            Crouch = false; LookT -= t;
            if (LookT <= 0) { LookT = Rt(w, 2, 5); TargetYaw = LookBase + Rt(w, -1.1, 1.1); }
            if (Static) return;
            if (path != null) { if (FollowPath(w, t, 1.1)) { path = null; TargetYaw = LookBase + Rt(w, -.6, .6); } return; }
            WanderT -= t;
            if (WanderT <= 0)
            {
                WanderT = Rt(w, 7, 15);
                bool e = AiMath.G(X - HomeXNow, Z - HomeZNow) > 2;
                double i = e ? HomeXNow : HomeXNow + Rt(w, -3, 3), s = e ? HomeZNow : HomeZNow + Rt(w, -3, 3);
                if (Free(w, i, s) && Line(w, X, Z, i, s)) { path = new List<double[]> { new[] { i, s } }; pathIdx = 0; progD = 1e9; progT = w.Time; }
            }
        }

        void Combat(IAiWorld w, double t, double e)
        {
            double i = Known(w);
            if (Static) { CombatStatic(w, t, i); return; }
            var s = Squad; double a = AiMath.G(LastX - X, LastZ - Z);
            if (Grenades > 0 && (!CanSee || s.StableT > 9) && i < 7 && s.StableT > 3.5 && a > 8 && a < 28 && w.Time > w.NextEnemyGrenade && w.Rand() < t * .6)
                ThrowAt(w, LastX, LastZ, a);
            DecideT -= t;
            switch (Tac)
            {
                case "none":
                    Crouch = Suppression > .4;
                    if (CanSee) TryShoot(w, t);
                    if (DecideT <= 0) Decide(w, i, a);
                    break;
                case "move":
                {
                    Crouch = Suppression > .35 && Aggr < .85;
                    double o = (Suppression > .45 || !CanSee ? 5.2 : 4.3) * (Crouch ? .78 : 1);
                    if (CanSee && e < 40 && Role2 != "flank") { TryShoot(w, t); o *= .72; }
                    if (FollowPath(w, t, o)) { s.DoneMove(this); Tac = "hide"; HideT = HideTime(w); PeekN = 0; }
                    else if (w.Time - pathT > 14) { s.DoneMove(this); Tac = "none"; DecideT = 0; }
                    break;
                }
                case "flankMove":
                    Crouch = e < 30 && !CanSee;
                    if (CanSee && e < 16)
                    {
                        TryShoot(w, t); Vx *= .5; Vz *= .5;
                        if (ReactT <= 0 && BurstIdx > 2) { SetRole(w, "assault"); Tac = "none"; break; }
                    }
                    if (FollowPath(w, t, Crouch ? 3.8 : 5)) { s.DoneMove(this); Tac = Cover != null ? "hide" : "none"; HideT = .3; Role2 = "assault"; RoleSince = w.Time; }
                    else if (w.Time - pathT > 22) { s.DoneMove(this); SetRole(w, "assault"); }
                    break;
                case "hide":
                    Crouch = true; HideT -= t;
                    if (Suppression > .5) HideT = Math.Max(HideT, .35);
                    LookAtKnown();
                    if (CoverCompromised(w)) { Tac = "none"; DecideT = 0; ReleaseCover(); break; }
                    if (HideT <= 0)
                    {
                        Tac = "peek"; PeekT = Role2 == "suppress" ? Rt(w, 2.6, 4.2) : Rt(w, 1.3, 2.4) * Patience;
                        if (Cover != null && !Cover.Low) { path = new List<double[]> { new[] { Cover.X + Cover.Px * 1.2, Cover.Z + Cover.Pz * 1.2 } }; pathIdx = 0; }
                        ReactT = Math.Max(ReactT, Rt(w, .15, .35) * w.Stats.React);
                    }
                    break;
                case "peek":
                {
                    Crouch = false; PeekT -= t;
                    if (Cover != null && !Cover.Low) FollowPath(w, t, 2.5);
                    if (CanSee) TryShoot(w, t); else if (Role2 == "suppress" && i < 2.5) BlindFire(w, t); else LookAtKnown();
                    if (CanSee && !HasTok) PeekT -= t;
                    bool o = CanSee && BurstLeft <= 0 && BurstIdx > 0 && BurstCd > .3 && Role2 != "suppress";
                    if (PeekT <= 0 || o || Suppression > .75)
                    {
                        PeekN++; BurstIdx = 0;
                        if ((Role2 == "assault" && PeekN >= 1 && a > 9) || (!CanSee && PeekN >= 2 && i > 4)) { Tac = "none"; DecideT = 0; break; }
                        Tac = "hide"; HideT = HideTime(w) + Suppression * 1.2;
                        if (Cover != null && !Cover.Low) { path = new List<double[]> { new[] { Cover.X, Cover.Z } }; pathIdx = 0; Tac = "return"; }
                    }
                    break;
                }
                case "return":
                    Crouch = false; if (FollowPath(w, t, 3)) Tac = "hide";
                    break;
                case "overwatch":
                    Crouch = !CanSee || Suppression > .3 || Aggr < .6;
                    HideT -= t; StrafeT -= t;
                    if (CanSee) TryShoot(w, t); else if (Role2 == "suppress" && i < 2.5) BlindFire(w, t); else LookAtKnown();
                    if (CanSee && !HasTok) Crouch = true;
                    if (StrafeT <= 0) { StrafeT = Rt(w, 1.8, 3.2); strafeDir = w.Rand() < .5 ? -1 : 1; StrafeLeft = Rt(w, .5, .9); }
                    if (StrafeLeft > 0)
                    {
                        StrafeLeft -= t;
                        double o = AiMath.YawTo(X, Z, LastX, LastZ) + Math.PI / 2 * strafeDir, l = -Math.Sin(o) * 2.6, c = -Math.Cos(o) * 2.6;
                        if (Free(w, X + l * .4, Z + c * .4)) { Vx = l; Vz = c; Crouch = false; }
                    }
                    if (HideT <= 0) { Tac = "none"; DecideT = 0; }
                    break;
                case "push":
                    Crouch = false; HideT -= t;
                    if (CanSee) TryShoot(w, t);
                    if (a > 6.5 && FollowPath(w, t, 2.2)) path = null;
                    if (a <= 6.5) { Vx = Vz = 0; }
                    if (HideT <= 0 || (!CanSee && i > 1.5)) { Tac = "none"; DecideT = .2; }
                    break;
                case "searchMove":
                    Crouch = Aggr < .45;
                    if (CanSee) { Tac = "none"; DecideT = 0; s.RoleT = 0; break; }
                    if (FollowPath(w, t, 2.3))
                    {
                        LookT -= t; if (LookT <= 0) { LookT = Rt(w, .8, 1.6); TargetYaw += Rt(w, -1.6, 1.6); }
                        HideT -= t;
                        if (HideT <= 0)
                        {
                            double o = Rt(w, 0, Math.PI * 2), l = Rt(w, 4, 11), c = LastX + Math.Cos(o) * l, h = LastZ + Math.Sin(o) * l;
                            if (Free(w, c, h)) GoTo(w, c, h);
                            HideT = Rt(w, 2, 4);
                        }
                    }
                    break;
            }
        }

        /// <summary>throwAt(): a frag at the last-known spot (±1.5 m), flight time clamp(d/14, .8, 1.6) s, fuse that + .8–1.3 s;
        /// thrown .55 s later; assaulters hiding nearby hold in cover. (The old aimed at a house's door / ground-floor window
        /// when the player was inside one — not yet.)</summary>
        void ThrowAt(IAiWorld w, double tx, double tz, double e)
        {
            Grenades--; w.NextEnemyGrenade = w.Time + Rt(w, 14, 22);
            double i = X, s = Y + 1.7, r = Z, a = tx + Rt(w, -1.5, 1.5), o = tz + Rt(w, -1.5, 1.5), l = w.Ground(a, o), c = AiMath.Clamp(e / 14, .8, 1.6);
            double d = c, u = (a - i) / d, p = (o - r) / d, f = (l + .2 - s + .5 * 18 * d * d) / d;   // Y4
            throwJob = new[] { i, s, r, u, f, p, d + Rt(w, .8, 1.3) };
            ThrowT = 0; Crouch = false; Squad.StableT = 0;
            foreach (var m in Squad.Alive()) if (m != this && m.Role2 == "assault" && m.Tac == "hide") { m.HideT = .5; m.PeekN = 5; }
        }

        void StepThrow(IAiWorld w, double t)
        {
            ThrowT += t;
            if (throwJob != null && ThrowT >= .55)
            {
                var e = throwJob; throwJob = null;
                w.EnemyGrenade(this, e[0], e[1], e[2], e[3], e[4], e[5], e[6]);
                Flinch = .6;
            }
            if (ThrowT >= 1) ThrowT = -1;
        }

        double HideTime(IAiWorld w) => (Role2 == "suppress" ? Rt(w, .4, .9) : Role2 == "assault" ? Rt(w, .5, 1.2) : Rt(w, .9, 1.9)) * Patience;

        bool CoverCompromised(IAiWorld w)
        {
            var t = Cover; if (t == null) return true;
            double i = LastX - t.X, s = LastZ - t.Z, r = AiMath.G(i, s); if (r == 0) r = 1;
            if ((i * -t.Nx + s * -t.Nz) / r < .05 || (CanSee && !t.Low)) return true;
            return CanSee && t.Low && CrouchT > .8 && w.Rand() < .02;
        }

        /// <summary>The old decide(): flank / search / fallback / assault orders first, then stay in a good cover, defend the
        /// squad's home, take the best cover near, or overwatch. Every call spends a cover budget (none left: overwatch).</summary>
        void Decide(IAiWorld w, double t, double e)
        {
            var i = Squad; string s = Role2;
            DecideT = Rt(w, .25, .5);
            if (w.CoverBudget <= 0) { Tac = "overwatch"; HideT = Rt(w, .6, 1.2); return; }
            w.CoverBudget--;
            if (s == "flank")
            {
                if (!i.RequestMove(this)) { Tac = "overwatch"; HideT = Rt(w, 1, 2); return; }
                var o = i.FlankPoint(w, LastX, LastZ, this);
                if (o != null && FindCoverAndGo(w, "flank", o)) { Tac = "flankMove"; return; }
                if (o != null) { ReleaseCover(); GoTo(w, o[0], o[1]); Tac = "flankMove"; return; }
                i.DoneMove(this); SetRole(w, "assault"); s = Role2;
            }
            if (s == "search") { GoTo(w, LastX + Rt(w, -3, 3), LastZ + Rt(w, -3, 3)); Tac = "searchMove"; HideT = Rt(w, 1.5, 3); return; }
            if (s == "fallback")
            {
                if (FindCoverAndGo(w, "retreat")) { i.RequestMove(this); return; }
                Tac = "overwatch"; HideT = Rt(w, 2, 3); return;
            }
            if (s == "assault")
            {
                if (e < 13 && CanSee && HasTok && Aggr > .65 && Health > 60) { GoTo(w, LastX, LastZ); Tac = "push"; HideT = Rt(w, 1.8, 2.8); return; }
                if ((e > 9 || e > EffRange() * .85) && i.RequestMove(this))
                {
                    if (FindCoverAndGo(w, "advance")) { SignalT = .9; return; }
                    i.DoneMove(this);
                    if (e > 20)
                    {
                        double o = Math.Atan2(LastX - X, LastZ - Z) + Rt(w, -.6, .6), l = Rt(w, 5, 9), c = X + Math.Sin(o) * l, h = Z + Math.Cos(o) * l;
                        if (Free(w, c, h)) { GoTo(w, c, h); Tac = "push"; HideT = Rt(w, 1.5, 2.5); return; }
                    }
                }
            }
            if (Cover != null && !CoverCompromised(w) && AiMath.G(Cover.X - X, Cover.Z - Z) < 1.5) { Tac = "hide"; HideT = HideTime(w) * .6; return; }
            if (i.State == "defend" && AiMath.G(X - i.HomeX, Z - i.HomeZ) > 16)
            {
                if (FindCoverAndGo(w, "normal", new[] { i.HomeX, i.HomeZ })) return;
                GoTo(w, i.HomeX + Rt(w, -4, 4), i.HomeZ + Rt(w, -4, 4)); Tac = "move"; return;
            }
            if (!FindCoverAndGo(w, "normal")) { Tac = "overwatch"; HideT = Rt(w, 2, 3.5); }
        }

        static readonly double[] su = new double[7]; static readonly CoverPoint[] mp = new CoverPoint[7];

        /// <summary>findCover(kind, around): the 7 best-scored free cover points within 24 (flank 30, retreat 34) m whose cover
        /// faces the last-known spot (≥ 6 m from it), then the best one the spot cannot see at crouch height; one whose peek
        /// spot cannot see the spot either scores −9 (suppressors −20).</summary>
        CoverPoint FindCover(IAiWorld w, string t, double[] e)
        {
            var u = w.Covers; if (u == null) return null;
            double ix = LastX, iz = LastZ, s = LastY + 1.5, r = AiMath.G(X - ix, Z - iz);
            int a = 0; double o = t == "retreat" ? 34 : t == "flank" ? 30 : 24, l = e != null ? e[0] : X, c = e != null ? e[1] : Z;
            var held = new List<CoverPoint>();
            foreach (var A in w.Enemies) if (A != this && !A.Dead && A.Cover != null) held.Add(A.Cover);
            long g = (long)Math.Floor((l - o) / CoverGrid.C), y = (long)Math.Floor((l + o) / CoverGrid.C), b = (long)Math.Floor((c - o) / CoverGrid.C), v = (long)Math.Floor((c + o) / CoverGrid.C);
            for (long T = g; T <= y; T++)
                for (long A = b; A <= v; A++)
                {
                    var z = u.Cell(T, A); if (z == null) continue;
                    foreach (var M in z)
                    {
                        if ((M.Occ != null && M.Occ != this && !M.Occ.Dead) || (M.Bad > 0 && M.Bad > w.Time)) continue;
                        double S = AiMath.G(M.X - l, M.Z - c); if (S > o) continue;
                        double k = ix - M.X, C = iz - M.Z, I = AiMath.G(k, C);
                        if (I < 6 || (k * -M.Nx + C * -M.Nz) / I < .3) continue;
                        double D = -S * (e != null ? 1.1 : .7);
                        if (t == "advance") D += (r - I) * 1.3 - (I < 9 ? 12 : 0);
                        else if (t == "retreat") D += (I - r) * 1.5;
                        else D -= Math.Abs(I - 18) * .4;
                        foreach (var W in held) { double X_ = W.X - M.X, st = W.Z - M.Z; if (X_ * X_ + st * st < 16) D -= 7; }
                        foreach (var W in w.Grenades) if (AiMath.G(W.X - M.X, W.Z - M.Z) < 7) D -= 30;
                        if (a < 7 || D > su[a - 1])
                        {
                            int B = a < 7 ? a++ : 6;
                            while (B > 0 && su[B - 1] < D) { su[B] = su[B - 1]; mp[B] = mp[B - 1]; B--; }
                            su[B] = D; mp[B] = M;
                        }
                    }
                }
            CoverPoint best = null; double bs = -1e9;
            for (int T = 0; T < a; T++)
            {
                double A = su[T]; var z = mp[T]; mp[T] = null;
                double E = w.Ground(z.X, z.Z);
                if (!Free(w, z.X, z.Z) || !w.Blocked(ix, s, iz, z.X, E + .95, z.Z)) continue;
                double M = A, S = z.Low ? z.X : z.X + z.Px * 1.2, k = z.Low ? z.Z : z.Z + z.Pz * 1.2;
                if (w.Blocked(S, E + 1.5, k, ix, s, iz)) M -= Role2 == "suppress" ? 20 : 9;   // the peek spot cannot see the spot
                if (M > bs) { bs = M; best = z; }
            }
            return best;
        }

        bool FindCoverAndGo(IAiWorld w, string t = "normal", double[] e = null)
        {
            var i = FindCover(w, t, e);
            ReleaseCover();
            if (i == null) return false;
            Cover = i; i.Occ = this; GoTo(w, i.X, i.Z); Tac = "move"; return true;
        }

        public void ReleaseCover() { if (Cover != null && Cover.Occ == this) Cover.Occ = null; Cover = null; }

        /// <summary>combatWindow(): a garrison soldier at a window — ducks under fire, rises to shoot what he sees, ducks
        /// between bursts; unseen for 3–5 s he moves to the window that best faces the last-known spot.</summary>
        void CombatWindow(IAiWorld w, double t, double e)
        {
            if (winMove != null) return;
            HideT -= t;
            if (Suppression > .6) { Crouch = true; HideT = Math.Max(HideT, Rt(w, .9, 1.6)); }
            if (HideT > 0) { Crouch = true; LookAtKnown(); return; }
            Crouch = false;
            if (CanSee)
            {
                TryShoot(w, t);
                if (BurstLeft <= 0 && BurstCd > .4) { Crouch = true; HideT = Rt(w, .7, 1.6) * Patience; }
                winT = Rt(w, 2.5, 4); return;
            }
            if (e < 1.5) BlindFire(w, t); else LookAtKnown();
            winT -= t;
            if (winT <= 0) { winT = Rt(w, 3, 5); SwitchWindow(w); }
        }

        void SwitchWindow(IAiWorld w)
        {
            double[] s = null; double r = .25;
            foreach (var a in Windows)
            {
                double o = LastX - a[0], l = LastZ - a[1], c = AiMath.G(o, l); if (c == 0) c = 1;
                double h = (a[2] * o + a[3] * l) / c - AiMath.G(a[0] - X, a[1] - Z) * .02;
                if (h <= r) continue;
                if (AiMath.G(a[0] - X, a[1] - Z) < .5) { s = null; break; }
                if (!w.Blocked(X, Y + 1, Z, a[0], Y + 1, a[1])) { r = h; s = a; }
            }
            if (s != null) { winMove = s; Crouch = false; }
        }

        void CombatStatic(IAiWorld w, double t, double e)
        {
            if (Windows != null) { CombatWindow(w, t, e); return; }
            if (Role == "mg")
            {
                HideT -= t;
                if (HideT <= 0)
                {
                    Crouch = false;
                    if (CanSee) { TryShoot(w, t); if (BurstLeft <= 0 && BurstCd > .5) { Crouch = true; HideT = BurstCd; } }
                    else if (e < 2) BlindFire(w, t);
                    else LookAtKnown();
                }
                if (Suppression > .7) { Crouch = true; HideT = Math.Max(HideT, 1); }
            }
            else
            {
                Crouch = Role != "sniper" && !CanSee && Suppression > .4;
                if (CanSee) TryShoot(w, t); else { AimT = 0; LookAtKnown(); }
            }
        }

        // ---------------------------------------------------------------- shooting

        void TryShoot(IAiWorld w, double t)
        {
            if (!CanSee) { if (ReactT < .3) ReactT = Rt(w, .35, .7) * w.Stats.React * React; AimT = 0; return; }
            AimYawTo(w.Player.X, w.Player.Y + 1.2, w.Player.Z); AimHold = .6;
            OutRange = DistP(w) > EffRange();
            if (OutRange || !HasTok) { AimT = 0; return; }
            if (ReactT > 0) { ReactT -= t; return; }
            if (Role == "sniper") { AimT += t; if (AimT > 2.4) { ShootOnce(w, true); AimT = -2.2; } return; }
            Burst(w, t, 1);
        }

        void BlindFire(IAiWorld w, double t)
        {
            AimYawTo(LastX, LastY + 1.1, LastZ); AimHold = .6;
            if (!HasTok || w.Time - LastSeenT > 2.5 || AiMath.G(LastX - X, LastZ - Z) > EffRange() * .8) return;
            Burst(w, t, .22, true);
        }

        void Burst(IAiWorld w, double t, double acc, bool blind = false)
        {
            BurstCd -= t; FireT -= t;
            if (ReloadT > 0) { if (Cover != null) Crouch = true; return; }
            if (ThrowT >= 0) return;
            bool s = Role2 == "suppress" || Role == "mg";
            if (BurstLeft <= 0 && BurstCd <= 0) { BurstLeft = Role == "mg" ? (int)Math.Floor(Rt(w, 6, 11)) : (int)Math.Floor(s ? Rt(w, 4, 8) : Rt(w, 3, 6)); BurstIdx = 0; }
            if (BurstLeft > 0 && FireT <= 0)
            {
                ShootOnce(w, false, acc, blind);
                BurstLeft--; BurstIdx++;
                if (--Mag <= 0) { ReloadT = Role == "mg" ? Rt(w, 4, 5.5) : Rt(w, 2.4, 3.1); BurstLeft = 0; BurstCd = 0; }
                FireT = Role == "mg" ? .1 : Rt(w, .12, .16);
                if (BurstLeft <= 0) BurstCd = Role == "mg" ? Rt(w, 1.2, 2) : s ? Rt(w, .5, 1) : Rt(w, .7, 1.4);
            }
        }

        void ShootOnce(IAiWorld w, bool sniper, double acc = 1, bool blind = false)
        {
            MuzzleAt();
            bool moving = AiMath.G(Vx, Vz) > .5;
            Shots++;
            if (!w.Absorb(this, sniper))
            {
                var r = EnemyShot.Fire(w, this, (moving ? .45 : 1) * (Role == "mg" ? .55 : 1) * acc, 1, sniper, blind);
                w.EnemyShot(this, r);
            }
            w.Noise(X, Y + 1.5, Z, 90, "gunshot", "enemy");
        }

        /// <summary>The muzzle without a rig: .75 m ahead, 1.45 m up (crouched .95).</summary>
        public void MuzzleAt()
        {
            MuzzleX = X - Math.Sin(Yaw) * .75; MuzzleY = Y + AiMath.Lerp(1.45, .95, CrouchT); MuzzleZ = Z - Math.Cos(Yaw) * .75;
        }

        void AimYawTo(double x, double y, double z) { TargetYaw = AiMath.YawTo(X, Z, x, z); AimPitch = Math.Atan2(y - EyeY, AiMath.G(x - X, z - Z)); }
        void LookAtKnown() => TargetYaw = AiMath.YawTo(X, Z, LastX, LastZ);

        // ---------------------------------------------------------------- moving

        bool Free(IAiWorld w, double x, double z) => w.Nav != null ? w.Nav.Free(x, z) : w.Walkable(x, z);
        bool Line(IAiWorld w, double x, double z, double tx, double tz) => w.Nav == null || w.Nav.Line(x, z, tx, tz);

        /// <summary>goTo(): a straight line when close or clear, else an A* path; with no path budget left this frame the goal
        /// waits (pendingGoal) and followPath retries it.</summary>
        void GoTo(IAiWorld w, double t, double e)
        {
            if (AiMath.G(t - X, e - Z) < 1.2) { path = new List<double[]> { new[] { t, e } }; pathIdx = 0; pendingGoal = null; progD = 1e9; progT = w.Time; return; }
            if (w.PathBudget <= 0) { pendingGoal = new[] { t, e }; return; }
            w.PathBudget--; pendingGoal = null;
            path = Line(w, X, Z, t, e) || w.Nav == null ? new List<double[]> { new[] { t, e } } : (w.Nav.Path(X, Z, t, e) ?? new List<double[]> { new[] { t, e } });
            pathIdx = 0; pathT = w.Time; progD = 1e9; progT = w.Time;
        }

        bool FollowPath(IAiWorld w, double t, double e)
        {
            if (pendingGoal != null) { GoTo(w, pendingGoal[0], pendingGoal[1]); if (pendingGoal != null) return false; }
            if (path == null || pathIdx >= path.Count) { Vx = Vz = 0; return true; }
            var i = path[pathIdx]; double s = i[0], r = i[1], a = s - X, o = r - Z, l = AiMath.G(a, o);
            bool c = pathIdx == path.Count - 1;
            if (l < (c ? .55 : .7) || (c && l < 1.6 && !Free(w, s, r)))
            {
                pathIdx++; stuckN = 0; progD = 1e9; progT = w.Time;
                if (pathIdx >= path.Count) { Vx = Vz = 0; return true; }
                return false;
            }
            if (l < progD - .3) { progD = l; progT = w.Time; }
            else if (w.Time - progT > 1)
            {
                if (c && l < 1.7) { pathIdx = path.Count; Vx = Vz = 0; stuckN = 0; return true; }
                Unstick(w); return false;
            }
            double k = Math.Min(1, t * 8);
            Vx = AiMath.Lerp(Vx, a / l * e, k); Vz = AiMath.Lerp(Vz, o / l * e, k);
            if (!CanSee || State != "combat") TargetYaw = Math.Atan2(-a, -o);
            return false;
        }

        /// <summary>unstick(): 1st time a side step (1.5–3 m) then on; 2nd time a fresh path; 3rd time give the goal up (a cover
        /// is marked bad for 25 s) and do what the state does when it cannot get there.</summary>
        void Unstick(IAiWorld w)
        {
            stuckN++; progD = 1e9; progT = w.Time;
            var t = path != null && path.Count > 0 ? path[path.Count - 1] : null;
            if (stuckN == 1 && t != null)
            {
                for (int e = 0; e < 8; e++)
                {
                    double i = Rt(w, 0, Math.PI * 2), s = Rt(w, 1.5, 3), r = X + Math.Cos(i) * s, a = Z + Math.Sin(i) * s;
                    if (Free(w, r, a) && Line(w, X, Z, r, a)) { path = new List<double[]> { new[] { r, a }, t }; pathIdx = 0; return; }
                }
                GoTo(w, t[0], t[1]); return;
            }
            if (stuckN == 2 && t != null) { GoTo(w, t[0], t[1]); return; }
            if (Cover != null) { Cover.Bad = w.Time + 25; ReleaseCover(); }
            path = null; stuckN = 0;
            if (State == "combat") { Tac = "none"; DecideT = Rt(w, .2, .6); Squad.DoneMove(this); }
            else if (State == "patrol") { patrolIdx = (patrolIdx + 1) % Patrol.Length; waitT = 1; }
            else if (State == "investigate") { InvX = X; InvZ = Z; InvT = Math.Min(InvT, 2.5); HomeXNow = X; HomeZNow = Z; }
            else if (State == "idle") { WanderT = 30; HomeXNow = X; HomeZNow = Z; }
        }

        void Move(IAiWorld w, double t)
        {
            if (winMove != null)
            {
                double s = winMove[0] - X, r = winMove[1] - Z, a = AiMath.G(s, r);
                if (a < .15) { X = winMove[0]; Z = winMove[1]; Vx = Vz = 0; LookBase = TargetYaw = Math.Atan2(-winMove[2], -winMove[3]); winMove = null; HideT = .3; return; }
                double o = Math.Min(2.6, a / t); Vx = s / a * o; Vz = r / a * o; X += Vx * t; Z += Vz * t; TargetYaw = Math.Atan2(-s, -r);
                return;
            }
            if (Static) { Y = FixedY ?? w.Ground(X, Z); Vx = Vz = 0; return; }
            if (AiMath.G(Vx, Vz) > .01)
            {
                foreach (var o in w.Enemies)
                {
                    if (o == this || o.Dead) continue;
                    double l = X - o.X, c = Z - o.Z, h = l * l + c * c;
                    if (h >= .81 || h < 1e-6) continue;
                    double d = Math.Sqrt(h); Vx += l / d * 1.5; Vz += c / d * 1.5;
                }
                double s = X + Vx * t, r = Z + Vz * t;
                if (Free(w, s, r) || !Free(w, X, Z)) { X = s; Z = r; }
                else if (Free(w, s, Z)) X = s;
                else if (Free(w, X, r)) Z = r;
                double x = X, y = Y, z = Z; w.Settle(ref x, ref y, ref z); X = x; Y = y; Z = z;
            }
            if (State != "flee") { Vx *= .9; Vz *= .9; }
        }

        static double Rt(IAiWorld w, double a, double b) => a + w.Rand() * (b - a);
    }

    /// <summary>The fire token (p7): every .35 s the best `atk` enemies in combat, in range and with fresh sight, may shoot.
    /// Score −distance, +22 for holding it, +10 for fresh sight, +6 for an mg.</summary>
    public static class FireTokens
    {
        static double t;
        public static void Update(IAiWorld w, double dt)
        {
            t -= dt; if (t > 0) return; t = .35;
            var p = w.Player; int cap = w.Stats != null && w.Stats.Atk > 0 ? (int)w.Stats.Atk : 3;
            var s = new List<EnemyBrain>();
            foreach (var o in w.Enemies)
            {
                if (o.Dead || o.State != "combat" || p == null || p.Dead) { o.HasTok = false; continue; }
                double l = AiMath.G(p.X - o.X, p.Z - o.Z); bool c = w.Time - o.LastSeenT < 1.2;
                if (l > o.EffRange() || (!c && !(o.HasTok && w.Time - o.TokT < 2.5))) { o.HasTok = false; continue; }
                o.TokScore = -l + (o.HasTok ? 22 : 0) + (c ? 10 : 0) + (o.Role == "mg" ? 6 : 0);
                s.Add(o);
            }
            s.Sort((a, b) => b.TokScore.CompareTo(a.TokScore));
            for (int a = 0; a < s.Count; a++) { bool h = s[a].HasTok; s[a].HasTok = a < cap; if (s[a].HasTok && !h) s[a].TokT = w.Time; }
        }
        public static void Reset() => t = 0;
    }
}
