// One enemy soldier's mind — the old Pl class (perceive / hear / investigate / enterCombat / damage / burst / update),
// engine-free, in old coordinates. Perception, hearing, the states idle / patrol / investigate / flee / combat, the fire
// token, bursts, magazines and reloads, fleeing grenades, flinch and suppression are the old rules line for line.
// Combat tactics without cover points (T5.1b brings findCover / hide / peek / flank): tac none → decide → push (walk at
// the player while shooting), search (walk to the last-known spot), overwatch (hold, shoot what is seen); mg and sniper
// stay put (combatStatic).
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
        public int Shots;                                    // rounds fired (for the driver's sound / flash)
        public bool Moving => AiMath.G(Vx, Vz) > .3;
        double? pathX, pathZ; double progD = 1e9, progT, waitT; int patrolIdx;
        public double DeathYaw;                              // fall direction (old yaw) when killed

        public EnemyBrain(IAiWorld w, int id, string role, double x, double z, double yaw = 0, bool isStatic = false, bool wave = false, double? aggr = null, double[][] patrol = null)
        {
            Id = id; Role = role ?? "rifle";
            Static = isStatic || Role == "sniper" || Role == "mg";
            Wave = wave; HomeX = x; HomeZ = z; HomeYaw = yaw; Patrol = patrol;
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
            pathX = pathZ = null; patrolIdx = 0; Tac = "none"; Crouch = false; CrouchT = 0; ReactT = 0;
            BurstLeft = BurstIdx = 0; BurstCd = FireT = 0; Suppression = 0; NextThink = Rt(w, 0, .2);
            LastSoundSeq = w.SoundSeq; Grenades = Static ? 0 : w.DiffKey == "hard" ? 2 : 1;
            Mag = MagSize; ReloadT = 0; AlertIn = -1; Role2 = "hold"; RoleSince = w.Time;
            waitT = Rt(w, 0, 2); Flinch = 0; AimPitch = 0; ExclaimT = 0; LookT = 0; LookBase = Yaw; WanderT = Rt(w, 4, 12); DecideT = 0; SignalT = 0; AimHold = 0; PanicT = 0;
        }

        int MagSize => Role == "mg" ? 80 : Role == "sniper" ? 5 : 30;
        public double EyeY => Y + AiMath.Lerp(1.62, 1.12, CrouchT);
        public double EffRange() => RangeOf.TryGetValue(Role, out var r) ? r : 95;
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
            State = "investigate"; InvX = x; InvZ = z; InvT = Rt(w, 6, 10) * Patience; pathX = pathZ = null;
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

        public void SetRole(IAiWorld w, string t)
        {
            if (t == Role2) return;
            Role2 = t; RoleSince = w.Time;
            if (t == "flank" || t == "fallback" || t == "search") { Tac = "none"; DecideT = 0; Squad.DoneMove(this); }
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
            if (Tac == "overwatch" || Tac == "push" || Tac == "none") Tac = "none";
            if (Health < 40 && !Static && Role2 != "fallback") SetRole(w, "fallback");
            if (!Static && Health < 45 && fromX.HasValue && State == "combat" && w.Rand() < .45)
            {
                State = "flee"; FleeX = fromX.Value; FleeZ = fromZ.Value; FleeT = PanicT = Rt(w, 2.2, 3.5); pathX = pathZ = null; Squad.DoneMove(this);
            }
            return false;
        }

        public event Action<EnemyBrain> Died;

        void Die(IAiWorld w, double? fromX, double? fromZ, bool silent)
        {
            Dead = true; Health = 0;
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
                        State = "flee"; FleeX = o.X; FleeZ = o.Z; FleeT = o.Fuse + .4; pathX = pathZ = null; Squad.DoneMove(this); break;
                    }
            switch (State)
            {
                case "idle": Idle(w, t); break;
                case "patrol":
                {
                    Crouch = false;
                    if (waitT > 0 && pathX == null) { waitT -= t; LookT -= t; if (LookT <= 0) { LookT = Rt(w, 1.5, 3); TargetYaw += Rt(w, -1, 1); } break; }
                    if (pathX == null) { var p = Patrol[patrolIdx]; GoTo(w, p[0], p[1]); }
                    if (FollowPath(w, t, 1.6 * (.9 + React * .1))) { pathX = pathZ = null; patrolIdx = (patrolIdx + 1) % Patrol.Length; waitT = Rt(w, 2, 6) * Patience; }
                    break;
                }
                case "investigate":
                    Crouch = Awareness > .75 && Aggr < .5; InvT -= t;
                    if (Static) TargetYaw = AiMath.YawTo(X, Z, InvX, InvZ);
                    else
                    {
                        if (pathX == null && AiMath.G(InvX - X, InvZ - Z) > 2) GoTo(w, InvX, InvZ);
                        if (FollowPath(w, t, Crouch ? 1.8 : 2.4)) { LookT -= t; if (LookT <= 0) { LookT = Rt(w, 1, 2); TargetYaw += Rt(w, -1.5, 1.5); } }
                    }
                    if (InvT <= 0)
                    {
                        State = Patrol != null ? "patrol" : "idle"; pathX = pathZ = null; Crouch = false;
                        if (Patrol == null && !Static && AiMath.G(HomeX - X, HomeZ - Z) > 2.5) GoTo(w, HomeX, HomeZ);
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
            if (pathX != null) { if (FollowPath(w, t, 1.1)) { pathX = pathZ = null; TargetYaw = LookBase + Rt(w, -.6, .6); } return; }
            WanderT -= t;
            if (WanderT <= 0)
            {
                WanderT = Rt(w, 7, 15);
                bool e = AiMath.G(X - HomeX, Z - HomeZ) > 2;
                double i = e ? HomeX : HomeX + Rt(w, -3, 3), s = e ? HomeZ : HomeZ + Rt(w, -3, 3);
                if (w.Walkable(i, s) && !w.Blocked(X, Y + .6, Z, i, w.Ground(i, s) + .6, s)) { pathX = i; pathZ = s; progD = 1e9; progT = w.Time; }
            }
        }

        void Combat(IAiWorld w, double t, double distP)
        {
            double i = Known(w);
            if (Static) { CombatStatic(w, t, i); return; }
            double a = AiMath.G(LastX - X, LastZ - Z);
            DecideT -= t;
            switch (Tac)
            {
                case "none":
                    Crouch = Suppression > .4;
                    if (CanSee) TryShoot(w, t);
                    if (DecideT <= 0) Decide(w, i, a);
                    break;
                case "push":
                {
                    Crouch = false; HideT -= t;
                    if (CanSee && distP < 40) TryShoot(w, t);
                    bool done = FollowPath(w, t, CanSee ? 4.3 * .72 : 4.3);
                    if (done || HideT <= 0) { Squad.DoneMove(this); Tac = "none"; DecideT = 0; Vx *= .3; Vz *= .3; }
                    break;
                }
                case "searchMove":
                    Crouch = false;
                    if (CanSee) { TryShoot(w, t); Tac = "none"; DecideT = Rt(w, .2, .5); break; }
                    if (FollowPath(w, t, 2.6)) { HideT -= t; LookT -= t; if (LookT <= 0) { LookT = Rt(w, .8, 1.6); TargetYaw += Rt(w, -1.4, 1.4); } if (HideT <= 0) { Tac = "none"; DecideT = 0; } }
                    break;
                default:    // overwatch
                    HideT -= t; Crouch = Suppression > .3 || (!CanSee && Aggr < .5);
                    if (CanSee) TryShoot(w, t); else { LookAtKnown(); if (i < 2.5) BlindFire(w, t); }
                    if (HideT <= 0) { Tac = "none"; DecideT = 0; }
                    break;
            }
        }

        /// <summary>decide() without cover points: push in when bold, close, healthy and allowed to fire; move up when far;
        /// search the last-known spot; fall back away from it; otherwise overwatch.</summary>
        void Decide(IAiWorld w, double known, double e)
        {
            DecideT = Rt(w, .25, .5);
            switch (Role2)
            {
                case "search":
                    GoTo(w, LastX + Rt(w, -3, 3), LastZ + Rt(w, -3, 3)); Tac = "searchMove"; HideT = Rt(w, 1.5, 3); return;
                case "fallback":
                {
                    double ang = Math.Atan2(X - LastX, Z - LastZ) + Rt(w, -.5, .5), l = Rt(w, 8, 14);
                    double c = X + Math.Sin(ang) * l, h = Z + Math.Cos(ang) * l;
                    if (w.Walkable(c, h) && Squad.RequestMove(this)) { GoTo(w, c, h); Tac = "push"; HideT = Rt(w, 2, 3); return; }
                    Tac = "overwatch"; HideT = Rt(w, 2, 3); return;
                }
                case "assault":
                    if (e < 13 && CanSee && HasTok && Aggr > .65 && Health > 60) { GoTo(w, LastX, LastZ); Tac = "push"; HideT = Rt(w, 1.8, 2.8); return; }
                    if ((e > 9 || e > EffRange() * .85) && Squad.RequestMove(this))
                    {
                        Squad.DoneMove(this);
                        if (e <= 20) break;
                        double o = Math.Atan2(LastX - X, LastZ - Z) + Rt(w, -.6, .6), l = Rt(w, 5, 9);
                        double c = X + Math.Sin(o) * l, h = Z + Math.Cos(o) * l;
                        if (w.Walkable(c, h)) { GoTo(w, c, h); Tac = "push"; HideT = Rt(w, 1.5, 2.5); SignalT = .9; return; }
                    }
                    break;
            }
            if (Squad.State == "defend" && AiMath.G(X - Squad.HomeX, Z - Squad.HomeZ) > 16 && Squad.RequestMove(this))
            { GoTo(w, Squad.HomeX + Rt(w, -4, 4), Squad.HomeZ + Rt(w, -4, 4)); Tac = "push"; HideT = 6; return; }
            Tac = "overwatch"; HideT = Rt(w, 2, 3.5);
        }

        void CombatStatic(IAiWorld w, double t, double e)
        {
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
            if (ReloadT > 0) return;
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
            var r = EnemyShot.Fire(w, this, (moving ? .45 : 1) * (Role == "mg" ? .55 : 1) * acc, 1, sniper, blind);
            Shots++;
            w.EnemyShot(this, r);
            w.Noise(X, Y + 1.5, Z, 90, "gunshot", "enemy");
        }

        /// <summary>The muzzle without a rig: .75 m ahead, 1.45 m up (crouched .95).</summary>
        public void MuzzleAt()
        {
            MuzzleX = X - Math.Sin(Yaw) * .75; MuzzleY = Y + AiMath.Lerp(1.45, .95, CrouchT); MuzzleZ = Z - Math.Cos(Yaw) * .75;
        }

        void AimYawTo(double x, double y, double z) { TargetYaw = AiMath.YawTo(X, Z, x, z); AimPitch = Math.Atan2(y - EyeY, AiMath.G(x - X, z - Z)); }
        void LookAtKnown() => TargetYaw = AiMath.YawTo(X, Z, LastX, LastZ);

        // ---------------------------------------------------------------- moving (straight lines; the grid paths come with T5.1b)

        void GoTo(IAiWorld w, double x, double z) { pathX = x; pathZ = z; progD = 1e9; progT = w.Time; }

        bool FollowPath(IAiWorld w, double t, double speed)
        {
            if (pathX == null) { Vx = Vz = 0; return true; }
            double s = pathX.Value, r = pathZ.Value, a = s - X, o = r - Z, l = AiMath.G(a, o);
            if (l < .55 || (l < 1.6 && !w.Walkable(s, r))) { pathX = pathZ = null; Vx = Vz = 0; return true; }
            if (l < progD - .3) { progD = l; progT = w.Time; }
            else if (w.Time - progT > 1) { pathX = pathZ = null; Vx = Vz = 0; return true; }   // stuck: give up (unstick in T5.1b)
            double k = Math.Min(1, t * 8);
            Vx = AiMath.Lerp(Vx, a / l * speed, k); Vz = AiMath.Lerp(Vz, o / l * speed, k);
            if (!CanSee || State != "combat") TargetYaw = Math.Atan2(-a, -o);
            return false;
        }

        void Move(IAiWorld w, double t)
        {
            if (Static) { Y = w.Ground(X, Z); Vx = Vz = 0; return; }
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
                if (w.Walkable(s, r) || !w.Walkable(X, Z)) { X = s; Z = r; }
                else if (w.Walkable(s, Z)) X = s;
                else if (w.Walkable(X, r)) Z = r;
                Y = w.Ground(X, Z);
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
