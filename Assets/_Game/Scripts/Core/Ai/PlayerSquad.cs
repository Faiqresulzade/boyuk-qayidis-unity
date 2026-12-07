// T5.4 / C1, C3, C4 — the player's own squad (the old PSq, __bqxOrd, __rvDown / __rvTick / __rvUp), engine-free:
//  • 2–10 mates (Kamran, Elvin, …) on formation slots behind the player (the old slots, turned with the player's yaw);
//  • orders cycle İZLƏ → QAL (hold: every mate keeps the spot he stands on) → HÜC (attack: four spots around the ground point the
//    camera looks at, 6–90 m; 35 m ahead if the ray finds no ground) → İZLƏ; a follow / attack order more than 75 m from the player
//    is dropped ("Çox uzaqlaşdın"), hold is not;
//  • each mate picks the nearest enemy within 80 m that is fighting (combat / flee or hurt) and in sight, every .35 s; walks to his
//    slot (3.6 m/s, 5.4 beyond 9 m) unless engaged close by; aims when engaged and standing; fires bursts of 2–4 (.11 s apart,
//    .6–1.5 s between): a hit chance of max(.07, .4 − d / 170) (× .7 on a crouched enemy), 26–38 damage;
//  • a mate left 45 m behind out of the player's view (or stuck 2 s) is put back on his slot near the player;
//    (new: round the houses on the map's nav grid — A* when the straight way is blocked — and sliding along a wall);
//  • enemy rounds may go to the nearest mate instead of the player (absorb), blasts hurt them; at 45 hp the radio "Yaralandım",
//    at 0 he is down: crawls 5–8 s toward the player, calls every 12 s when the player is 12 m off, bleeds out after 60 s;
//    3 s of REVIVE within 3.5 m with a medkit brings him back at 50 hp (+200).
using System;
using System.Collections.Generic;

namespace BQ.Core.Ai
{
    /// <summary>What the squad needs of the world (old coordinates).</summary>
    public interface ISquadWorld
    {
        double Time { get; }
        double PlayerX { get; } double PlayerY { get; } double PlayerZ { get; } double PlayerYaw { get; }
        /// <summary>$i && !Ta && !v3: walkable, dry and not inside a solid box at body height.</summary>
        bool Free(double x, double z);
        /// <summary>v3: inside a solid box at body height.</summary>
        bool InBox(double x, double z);
        double Ground(double x, double z);
        /// <summary>ro: the ground or a box top under (x, z) no higher than top.</summary>
        double Support(double x, double z, double top);
        bool Blocked(double x, double y, double z, double tx, double ty, double tz);
        IReadOnlyList<EnemyBrain> Enemies { get; }
        /// <summary>The map's nav grid (null: straight lines only, as the old squad walked).</summary>
        NavGrid Nav => null;
        /// <summary>Ig: push the body (r .33, 1.7 m tall) out of the boxes it walked into (with a nav grid Free follows the grid, as the enemies).</summary>
        void Settle(ref double x, ref double z, double y) { }
        string DiffKey { get; }
        double Rand();
    }

    public sealed class PlayerSquad
    {
        public static readonly string[] Names = { "Kamran", "Elvin", "Ramil", "Tural", "Orxan", "Murad", "Rauf", "Elçin", "Vüsal", "Səbuhi" };
        public static readonly double[][] Slots =
        {
            new[] { -2.4, 2.8 }, new[] { 2.6, 3.4 }, new[] { 0, 5.4 }, new[] { -3.6, 6.2 }, new[] { 3.9, 6.8 },
            new[] { -1.7, 8.3 }, new[] { 1.9, 9.0 }, new[] { -4.7, 9.6 }, new[] { 4.6, 10.2 }, new[] { 0, 11.6 }
        };
        static readonly double[][] AttackSpots = { new[] { -2.0, 0 }, new[] { 2.0, 1 }, new[] { 0, -2.5 }, new[] { 3.5, -2 } };
        public const double LeashOrder = 75, PickRange = 80, BleedOut = 60, ReviveReach = 3.5, ReviveHold = 3;

        public sealed class Member
        {
            public string Name; public int Index;
            public double X, Y, Z, Yaw, Vx, Vz, Hp = 100, FireT, ThinkT, StuckT, DeathT, HitT = -99, CrawlT, CallT;
            public int Burst;
            public bool Dead, Down, Gone, Wound, Aim, Crouch;
            public EnemyBrain Tgt;
            /// <summary>The way round the houses to his spot (the nav grid's A*; the old squad walked straight and stuck on walls).</summary>
            public List<double[]> Path; public int PathI; public double PathGx, PathGz, PathAge;
            /// <summary>Standing in the fight (not down / gone).</summary>
            public bool Up => !Dead;
        }

        public sealed class Order { public string K; public double Cx, Cz; public double[][] Pts; }

        public readonly List<Member> M = new List<Member>();
        public Order Ord;
        public double Hot = -99;
        /// <summary>The order the button shows: "follow" / "hold" / "attack".</summary>
        public string OrderKey => Ord != null ? Ord.K : "follow";
        public string OrderLabel => Ord == null ? "İZLƏ" : Ord.K == "hold" ? "QAL" : "HÜC";

        /// <summary>A radio line (the HUD's radio).</summary>
        public event Action<string> Radio;
        /// <summary>A mate's round: the mate, the target, muzzle (x, y, z), the end point, hit, damage.</summary>
        public event Action<Member, EnemyBrain, double[], double[], bool, double> Fired;

        public PlayerSquad(int n)
        {
            n = Math.Max(0, Math.Min(Names.Length, n));
            for (int i = 0; i < n; i++) M.Add(new Member { Name = Names[i], Index = i });
        }

        /// <summary>The old team size: 1 on the sniper variant / single-mate maps, none on the heli / tank / UAV maps, else __sqN.</summary>
        public static int SizeFor(int squadN, bool vehicleMap, bool sniperVariant, int coopPlayers = 0)
        {
            if (vehicleMap) return 0;
            if (sniperVariant) return 1;
            if (coopPlayers > 1) return Math.Max(1, squadN - (Math.Min(4, coopPlayers) - 1));   // __coBots
            return squadN;
        }

        static double Rt(ISquadWorld w, double a, double b) => a + (b - a) * w.Rand();
        static double Hyp(double a, double b) => Math.Sqrt(a * a + b * b);

        void Basis(ISquadWorld w, out double fx, out double fz, out double rx, out double rz)
        { double y = w.PlayerYaw; fx = -Math.Sin(y); fz = -Math.Cos(y); rx = Math.Cos(y); rz = -Math.Sin(y); }

        /// <summary>The spot of mate i: the order's point, else his slot behind the player.</summary>
        public void Slot(ISquadWorld w, int i, out double gx, out double gz)
        {
            if (Ord != null && Ord.Pts.Length > 0) { var p = Ord.Pts[i % Ord.Pts.Length]; gx = p[0]; gz = p[1]; return; }
            Basis(w, out double fx, out double fz, out double rx, out double rz);
            var s = Slots[i % Slots.Length];
            gx = w.PlayerX + rx * s[0] - fx * s[1]; gz = w.PlayerZ + rz * s[0] - fz * s[1];
        }

        /// <summary>bc: (x, z) or the nearest point out of a box (rings of .75 m, 16 angles, out to 9 m).</summary>
        static void OutOfBox(ISquadWorld w, ref double x, ref double z)
        {
            if (!w.InBox(x, z)) return;
            for (double e = .75; e <= 9; e += .75)
                for (int i = 0; i < 16; i++)
                {
                    double a = i / 16.0 * Math.PI * 2, rx = x + Math.Cos(a) * e, rz = z + Math.Sin(a) * e;
                    if (!w.InBox(rx, rz)) { x = rx; z = rz; return; }
                }
        }

        /// <summary>place: put the mate on (gx, gz) (or a free spot 2.4–4.6 m around the player), on the ground, facing the player's way.</summary>
        public void Place(ISquadWorld w, Member a, double gx, double gz)
        {
            double px = gx, pz = gz; OutOfBox(w, ref px, ref pz);
            bool Ok(double u, double v) => w.Free(u, v) && Hyp(u - w.PlayerX, v - w.PlayerZ) > 1.6;
            if (!Ok(px, pz))
            {
                bool f = false;
                foreach (double r in new[] { 2.4, 3.4, 4.6 })
                    for (int k = 0; k < 12 && !f; k++)
                    {
                        double an = k / 12.0 * Math.PI * 2 + a.Index, u = w.PlayerX + Math.Cos(an) * r, v = w.PlayerZ + Math.Sin(an) * r;
                        OutOfBox(w, ref u, ref v);
                        if (Ok(u, v)) { px = u; pz = v; f = true; }
                    }
                if (!f) { if (a.Y == 0) a.Y = w.PlayerY; return; }
            }
            a.X = px; a.Z = pz; a.Y = w.Support(px, pz, w.PlayerY + .4); a.Yaw = w.PlayerYaw; a.Vx = a.Vz = 0; a.Aim = false;
        }

        /// <summary>regroup: the order dropped, every standing mate on his slot.</summary>
        public void Regroup(ISquadWorld w)
        {
            Ord = null;
            for (int i = 0; i < M.Count; i++) { var a = M[i]; if (a.Dead) continue; Slot(w, i, out double gx, out double gz); Place(w, a, gx, gz); }
        }

        /// <summary>seen: in front of the player (cos > .25) within 120 m.</summary>
        public bool Seen(ISquadWorld w, Member a)
        {
            Basis(w, out double fx, out double fz, out _, out _);
            double dx = a.X - w.PlayerX, dz = a.Z - w.PlayerZ, d = Hyp(dx, dz); if (d == 0) d = 1;
            return (dx * fx + dz * fz) / d > .25 && d < 120;
        }

        public EnemyBrain Pick(ISquadWorld w, Member a)
        {
            EnemyBrain best = null; double bd = 1e9;
            foreach (var e in w.Enemies)
            {
                if (e.Dead) continue;
                double d = Hyp(e.X - a.X, e.Z - a.Z);
                if (d > PickRange || d >= bd) continue;
                double full = (e.Role == "mg" ? 130 : 100) * (w.DiffKey == "hard" ? 1.3 : 1);
                if (!(e.State == "combat" || e.State == "flee" || e.Health < full - 1)) continue;
                if (w.Blocked(a.X, a.Y + 1.45, a.Z, e.X, e.EyeY - .25, e.Z)) continue;
                bd = d; best = e;
            }
            return best;
        }

        public int Standing { get { int n = 0; foreach (var a in M) if (!a.Dead) n++; return n; } }

        /// <summary>__bqxOrd: the next order. The camera ray (old coordinates) gives the attack point. Returns false with no one standing.</summary>
        public bool NextOrder(ISquadWorld w, double cx, double cy, double cz, double dx, double dy, double dz)
        {
            if (Standing == 0) { Radio?.Invoke("Dəstədə ayaqda olan yoxdur"); return false; }
            string k = OrderKey, nx = k == "follow" ? "hold" : k == "hold" ? "attack" : "follow";
            if (nx == "follow") { Ord = null; Radio?.Invoke("Dəstə: Səni izləyirik, komandir."); return true; }
            if (nx == "hold")
            {
                var pts = new double[M.Count][]; for (int i = 0; i < M.Count; i++) pts[i] = new[] { M[i].X, M[i].Z };
                Ord = new Order { K = "hold", Cx = w.PlayerX, Cz = w.PlayerZ, Pts = pts };
                Radio?.Invoke("Dəstə: Mövqedə qalırıq."); return true;
            }
            double hx = 0, hz = 0; bool found = false;
            for (double d = 6; d < 90; d += 2)
            {
                double px = cx + dx * d, py = cy + dy * d, pz = cz + dz * d;
                if (w.Ground(px, pz) >= py) { hx = px; hz = pz; found = true; break; }
            }
            if (!found) { double l = Hyp(dx, dz); if (l == 0) l = 1; hx = w.PlayerX + dx / l * 35; hz = w.PlayerZ + dz / l * 35; }
            var ap = new double[AttackSpots.Length][]; for (int i = 0; i < ap.Length; i++) ap[i] = new[] { hx + AttackSpots[i][0], hz + AttackSpots[i][1] };
            Ord = new Order { K = "attack", Cx = hx, Cz = hz, Pts = ap };
            Radio?.Invoke($"Dəstə: Hücuma keçirik — {Math.Round(Hyp(hx - w.PlayerX, hz - w.PlayerZ))} m irəli!");
            return true;
        }

        public void Update(ISquadWorld w, double dt)
        {
            if (Ord != null && Ord.K != "hold" && Hyp(Ord.Cx - w.PlayerX, Ord.Cz - w.PlayerZ) > LeashOrder)
            { Ord = null; Radio?.Invoke("Dəstə: Çox uzaqlaşdın — yanına gəlirik."); }
            for (int i = 0; i < M.Count; i++)
            {
                var a = M[i];
                if (a.Dead) { a.DeathT += dt; if (a.Down && !a.Gone) DownTick(w, a, dt); continue; }
                if (w.Time - a.HitT > 10 && a.Hp < 100) a.Hp = Math.Min(100, a.Hp + dt * 3);
                a.ThinkT -= dt; if (a.ThinkT <= 0) { a.ThinkT = .35; a.Tgt = Pick(w, a); }
                var T = a.Tgt != null && !a.Tgt.Dead ? a.Tgt : null;
                if (T == null) a.Tgt = null; else Hot = w.Time;

                Slot(w, i, out double gx, out double gz);
                double dx = gx - a.X, dz = gz - a.Z, d = Hyp(dx, dz), pd = Hyp(w.PlayerX - a.X, w.PlayerZ - a.Z);
                if (pd > 45 && !Seen(w, a) && Ord == null) { Place(w, a, gx, gz); continue; }
                double vx = 0, vz = 0; bool eng = T != null;
                if (d > 1.3 && !(eng && d < 7 && pd < 14))
                {
                    double sp = Math.Min(d > 9 ? 5.4 : 3.6, d * 2);
                    Steer(w, a, gx, gz, d, dt, out double sx, out double sz);
                    double sl = Hyp(sx - a.X, sz - a.Z); if (sl < 1e-6) sl = 1e-6;
                    double ux = (sx - a.X) / sl, uz = (sz - a.Z) / sl, nx = a.X + ux * sp * dt, nz = a.Z + uz * sp * dt;
                    // blocked straight on: slide along the wall (x or z alone)
                    if (!w.Free(nx, nz)) { if (Math.Abs(ux) > .2 && w.Free(nx, a.Z)) nz = a.Z; else if (Math.Abs(uz) > .2 && w.Free(a.X, nz)) nx = a.X; }
                    if (w.Free(nx, nz)) { vx = (nx - a.X) / dt; vz = (nz - a.Z) / dt; a.X = nx; a.Z = nz; a.StuckT = 0; }
                    else if ((a.StuckT += dt) > 2 && !Seen(w, a) && Ord == null) { Place(w, a, gx, gz); a.StuckT = 0; continue; }
                }
                // keep 1.5 m off the player and 1.1 m off each other
                double qx = a.X - w.PlayerX, qz = a.Z - w.PlayerZ, qd = Hyp(qx, qz);
                if (qd < 1.5)
                {
                    if (qd < .01) { qx = Math.Cos(i * 2.1); qz = Math.Sin(i * 2.1); qd = 1; }
                    double k = (1.5 - qd) / qd, nx = a.X + qx * k, nz = a.Z + qz * k;
                    if (w.InBox(nx, nz) || !w.Free(nx, nz))
                    {
                        double bd = 1e9; double bx = a.X, bz = a.Z;
                        for (int j = 0; j < 16; j++)
                        {
                            double an = j / 16.0 * Math.PI * 2, u = w.PlayerX + Math.Cos(an) * 1.6, v = w.PlayerZ + Math.Sin(an) * 1.6, dd = Hyp(u - a.X, v - a.Z);
                            if (w.Free(u, v) && dd < bd) { bd = dd; bx = u; bz = v; }
                        }
                        nx = bx; nz = bz;
                    }
                    a.X = nx; a.Z = nz;
                }
                foreach (var b in M)
                {
                    if (b == a || b.Dead) continue;
                    double ux = a.X - b.X, uz = a.Z - b.Z, ud = Hyp(ux, uz);
                    if (ud < 1.1 && ud > .01) { double k = Math.Min(1, dt * 6) * (1.1 - ud) / ud * .5, nx = a.X + ux * k, nz = a.Z + uz * k; if (!w.InBox(nx, nz)) { a.X = nx; a.Z = nz; } }
                }
                w.Settle(ref a.X, ref a.Z, a.Y);
                a.Y = w.Support(a.X, a.Z, Math.Max(a.Y, w.PlayerY) + .4);
                double spd = Hyp(vx, vz);
                double yt = T != null ? Math.Atan2(-(T.X - a.X), -(T.Z - a.Z)) : spd > .3 ? Math.Atan2(-vx, -vz) : w.PlayerYaw;
                a.Yaw += Wrap(yt - a.Yaw) * Math.Min(1, dt * 7);
                a.Vx = vx; a.Vz = vz;
                a.Aim = eng && spd < .6; a.Crouch = a.Aim && i != 1;
                if (a.Aim && (a.FireT -= dt) <= 0)
                {
                    if (a.Burst <= 0) a.Burst = 2 + (int)(w.Rand() * 3);
                    a.Burst--; a.FireT = a.Burst > 0 ? .11 : Rt(w, .6, 1.5);
                    Shoot(w, a, T);
                }
            }
        }

        /// <summary>Where to head for now: the spot itself when the way is straight (or there is no nav grid), else the next waypoint of
        /// an A* path (made again when the spot moves 3 m or every 2 s).</summary>
        static void Steer(ISquadWorld w, Member a, double gx, double gz, double d, double dt, out double sx, out double sz)
        {
            sx = gx; sz = gz;
            var nav = w.Nav;
            if (nav == null || d < 2 || nav.Line(a.X, a.Z, gx, gz)) { a.Path = null; return; }
            a.PathAge += dt;
            if (a.Path == null || Hyp(a.PathGx - gx, a.PathGz - gz) > 3 || a.PathAge > 2)
            { a.Path = nav.Path(a.X, a.Z, gx, gz, 1500); a.PathI = 0; a.PathGx = gx; a.PathGz = gz; a.PathAge = 0; }
            if (a.Path == null || a.Path.Count == 0) return;
            while (a.PathI < a.Path.Count - 1 && Hyp(a.Path[a.PathI][0] - a.X, a.Path[a.PathI][1] - a.Z) < .8) a.PathI++;
            sx = a.Path[a.PathI][0]; sz = a.Path[a.PathI][1];
        }

        /// <summary>The mate's mood for the body: "aim", "ready" (a fight within 20 s), "port" (running), "relaxed".</summary>
        public string Mode(ISquadWorld w, Member a)
        {
            double sp = Hyp(a.Vx, a.Vz);
            if (a.Aim) return "aim";
            return a.Tgt != null || w.Time - Hot < 20 ? (sp > 4 ? "port" : "ready") : sp > 4 ? "port" : "relaxed";
        }

        static double Wrap(double v) { while (v > Math.PI) v -= 2 * Math.PI; while (v <= -Math.PI) v += 2 * Math.PI; return v; }

        void Shoot(ISquadWorld w, Member a, EnemyBrain T)
        {
            double yy = a.Y + (a.Crouch ? 1 : 1.42), bx = a.X - Math.Sin(a.Yaw) * .75, bz = a.Z - Math.Cos(a.Yaw) * .75, ty = T.Y + (T.Crouch ? .9 : 1.25);
            if (w.Blocked(bx, yy, bz, T.X, ty, T.Z)) { a.Tgt = null; return; }
            double d = Hyp(T.X - a.X, T.Z - a.Z);
            bool hit = w.Rand() < Math.Max(.07, .4 - d / 170) * (T.Crouch ? .7 : 1);
            double ex = T.X + (hit ? Rt(w, -.2, .2) : Rt(w, -1.5, 1.5)), ez = T.Z + (hit ? Rt(w, -.2, .2) : Rt(w, -1.5, 1.5)), ey = ty + Rt(w, -.5, .4);
            Fired?.Invoke(a, T, new[] { bx, yy, bz }, new[] { ex, ey, ez }, hit, hit ? Rt(w, 26, 38) : 0);
        }

        /// <summary>absorb: an enemy round goes to the nearest standing mate instead of the player when the mate is clearly nearer
        /// (or a bit nearer, 30 %). Returns the mate (null: the round is the player's), whether it hurt him and the end point.</summary>
        public Member Absorb(ISquadWorld w, EnemyBrain en, bool sniper, double acc, double dmg, double mx, double my, double mz, out bool hit)
        {
            hit = false;
            double ex = en.X, ez = en.Z, pd = Hyp(w.PlayerX - ex, w.PlayerZ - ez), bd = 1e9; Member best = null;
            foreach (var a in M) { if (a.Dead) continue; double d = Hyp(a.X - ex, a.Z - ez); if (d < bd) { bd = d; best = a; } }
            if (best == null || !(bd < pd * .75 || (bd < pd * 1.15 && w.Rand() < .3))) return null;
            if (w.Blocked(mx, my, mz, best.X, best.Y + 1.2, best.Z)) return null;
            double p = Math.Min(.6, (sniper ? .55 : .2) * acc * (1 + Math.Max(0, 1 - bd / 60)));
            if (w.Rand() < p) { hit = true; Hurt(w, best, sniper ? 55 : dmg * 1.6 + 6); }
            return best;
        }

        public void Hurt(ISquadWorld w, Member a, double dm)
        {
            if (a.Dead) return;
            a.Hp -= dm; a.HitT = w.Time;
            if (a.Hp <= 45 && !a.Wound && a.Hp > 0) { a.Wound = true; Radio?.Invoke($"{a.Name}: Yaralandım! Döyüşü davam etdirirəm!"); }
            if (a.Hp <= 0) GoDown(w, a);
        }

        /// <summary>blast: R metres around (x, y, z); the player's own 45, others' 120, × (1 − d / R)^1.2, × .25 behind cover.</summary>
        public void Blast(ISquadWorld w, double x, double y, double z, double r, bool byPlayer)
        {
            foreach (var a in M)
            {
                if (a.Dead) continue;
                double dx = a.X - x, dy = a.Y + 1 - y, dz = a.Z - z, d = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (d < r) Hurt(w, a, (byPlayer ? 45 : 120) * Math.Pow(1 - d / r, 1.2) * (w.Blocked(x, y + .4, z, a.X, a.Y + 1, a.Z) ? .25 : 1));
            }
        }

        void GoDown(ISquadWorld w, Member a)
        {
            a.Dead = true; a.Down = true; a.Hp = 0; a.DeathT = 0; a.Gone = false; a.Aim = false; a.Tgt = null; a.Vx = a.Vz = 0;
            a.CrawlT = 5 + w.Rand() * 3; a.CallT = 9;
            Radio?.Invoke($"{a.Name}: Yaralandım! Kömək edin! ({BleedOut:0} saniyə — yanına gəl, QALDIR düyməsini saxla)");
        }

        void DownTick(ISquadWorld w, Member a, double dt)
        {
            if (a.DeathT > BleedOut) { a.Gone = true; a.Down = false; a.Vx = a.Vz = 0; Radio?.Invoke($"{a.Name} şəhid oldu. Allah rəhmət eləsin."); return; }
            a.Vx = a.Vz = 0;
            if (a.CrawlT > 0)
            {
                a.CrawlT -= dt;
                double dx = w.PlayerX - a.X, dz = w.PlayerZ - a.Z, d = Hyp(dx, dz);
                if (d > 3) { a.Vx = dx / d * .32; a.Vz = dz / d * .32; a.X += a.Vx * dt; a.Z += a.Vz * dt; a.Y = w.Ground(a.X, a.Z); a.Yaw = Math.Atan2(-dx, -dz); }
            }
            if ((a.CallT -= dt) <= 0)
            {
                a.CallT = 12;
                if (Hyp(w.PlayerX - a.X, w.PlayerZ - a.Z) > 12) Radio?.Invoke($"{a.Name}: Kömək! Qan itirirəm — {Math.Max(0, (int)(BleedOut - a.DeathT))} saniyə!");
            }
        }

        /// <summary>__bqxDown: the nearest downed (not gone) mate within 3.5 m of the player.</summary>
        public Member DownNear(ISquadWorld w)
        {
            Member b = null; double bd = ReviveReach;
            foreach (var a in M) { if (!a.Down || a.Gone) continue; double d = Hyp(a.X - w.PlayerX, a.Z - w.PlayerZ); if (d < bd) { bd = d; b = a; } }
            return b;
        }

        /// <summary>__rvUp: back in line at 50 hp (the caller takes the medkit and gives the +200).</summary>
        public void Revive(ISquadWorld w, Member a)
        {
            a.Dead = false; a.Down = false; a.Gone = false; a.Hp = 50; a.Wound = true; a.DeathT = 0; a.HitT = w.Time; a.Tgt = null;
            Radio?.Invoke($"{a.Name}: Sağ ol, komandir! Sıradayam.");
        }
    }
}
