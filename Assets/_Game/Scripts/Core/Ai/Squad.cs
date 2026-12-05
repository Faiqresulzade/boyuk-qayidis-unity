// A squad of enemies (the old DM class): shared intel on the player, engagement, morale, who may move, and the roles
// (assignRoles: fallback on low morale, defend when the intel is far from home, search when it is old, else one flanker,
// one suppressor when there is no mg, assault / hold by boldness and distance). A lone patrol survivor joins the nearest
// engaged squad; intel older than 24 s calms the squad down. Not ported: territory presence and the squad radio lines.
using System;
using System.Collections.Generic;
using System.Linq;

namespace BQ.Core.Ai
{
    public sealed class Squad
    {
        public readonly string Id;
        public readonly List<EnemyBrain> Members = new List<EnemyBrain>();
        public double IntelX, IntelY, IntelZ, IntelT = -99; public bool IntelSure;
        public bool Engaged; public double EngageT = -99;
        public double Morale = 1; public int Lost;
        public double RoleT, StableT, SignalAt = -99;
        public string State = "calm";
        public double HomeX, HomeZ; int homeN; public bool Wave;
        readonly HashSet<EnemyBrain> movers = new HashSet<EnemyBrain>();
        IAiWorld w;

        public Squad(string id) { Id = id; }

        public void Add(EnemyBrain e)
        {
            Members.Add(e); e.Squad = this;
            if (!e.Wave && homeN < 50) { int n = ++homeN; HomeX += (e.HomeX - HomeX) / n; HomeZ += (e.HomeZ - HomeZ) / n; }
            Wave |= e.Wave;
        }

        public IEnumerable<EnemyBrain> Alive() => Members.Where(m => !m.Dead);

        public void Report(IAiWorld world, double x, double y, double z, bool sure = true)
        {
            w = world;
            IntelX = x; IntelY = y; IntelZ = z; IntelT = world.Time; IntelSure = sure;
            if (!Engaged) Engage(world);
        }

        void Engage(IAiWorld world)
        {
            Engaged = true; EngageT = world.Time; State = "engaged";
            foreach (var t in Alive()) if (t.State != "combat") t.AlertIn = Rt(world, .35, 1.5) * t.React;
            RoleT = .6;
        }

        public double IntelAge(IAiWorld world) => world.Time - IntelT;

        public void OnDeath(EnemyBrain t) { Lost++; Morale -= .2 + (t.Role == "mg" ? .1 : 0); movers.Remove(t); RoleT = Math.Min(RoleT, .3); }

        public bool RequestMove(EnemyBrain t)
        {
            if (movers.Contains(t)) return true;
            int e = Alive().Count(s => !s.Static), i = Math.Max(1, e / 2);
            movers.RemoveWhere(s => s.Dead || (s.Tac != "move" && s.Tac != "flankMove"));
            if (movers.Count >= i) return false;
            movers.Add(t); return true;
        }

        public void DoneMove(EnemyBrain t) => movers.Remove(t);

        /// <summary>Per frame (DM.update): lone patrol survivor merges, morale regains .012/s, stable time of the intel spot
        /// (moved < 3 m), roles every 3.5–5 s, calm down after 24 s without news.</summary>
        public void Update(IAiWorld world, double dt)
        {
            w = world;
            if (!Engaged) return;
            var e = Alive().ToList();
            if (e.Count == 0) return;
            if (e.Count == 1 && Id.StartsWith("p") && world.Time - EngageT > 1)
            {
                var s = e[0]; Squad r = null; double a = 45;
                foreach (var o in world.Enemies.Select(x => x.Squad).Distinct())
                {
                    if (o == this || o == null || !o.Engaged || !o.Alive().Any()) continue;
                    double l = o.Alive().Min(c => AiMath.G(c.X - s.X, c.Z - s.Z));
                    if (l < a) { a = l; r = o; }
                }
                if (r != null) { Members.Remove(s); movers.Remove(s); r.Add(s); r.RoleT = .2; return; }
            }
            Morale = AiMath.Clamp(Morale + dt * .012, 0, 1);
            if (AiMath.G(IntelX - lastIx, IntelZ - lastIz) < 3) StableT += dt; else { StableT = 0; lastIx = IntelX; lastIz = IntelZ; }
            RoleT -= dt;
            if (RoleT <= 0) { RoleT = Rt(world, 3.5, 5); AssignRoles(world); }
            if (IntelAge(world) > 24)
            {
                Engaged = false; State = "calm"; Morale = Math.Max(Morale, .6);
                foreach (var m in e) m.CalmDown(world);
                movers.Clear(); IntelT = -99; StableT = 0;
            }
        }
        double lastIx, lastIz;

        public double[] Centroid()
        {
            double e = 0, i = 0; int n = 0;
            foreach (var a in Alive()) { e += a.X; i += a.Z; n++; }
            return new[] { e / Math.Max(1, n), i / Math.Max(1, n) };
        }

        /// <summary>W4: a flank spot 13–22 m from the target, swung 1.25 / 1.55 / 1.85 rad either side of the squad's bearing,
        /// free, nearest to the flanker (random ±6 m of preference).</summary>
        public double[] FlankPoint(IAiWorld world, double tx, double tz, EnemyBrain e)
        {
            var i = Centroid(); double s = i[0] - tx, r = i[1] - tz, a = AiMath.G(s, r); if (a == 0) a = 1;
            s /= a; r /= a;
            double o = AiMath.Clamp(a * .8, 13, 22), c = -1e9; double[] l = null;
            foreach (int h in new[] { -1, 1 })
                foreach (double d in new[] { 1.25, 1.55, 1.85 })
                {
                    double u = d * h, f = Math.Cos(u), p = Math.Sin(u), m = s * f - r * p, g = s * p + r * f, y = tx + m * o, b = tz + g * o;
                    bool free = world.Nav != null ? world.Nav.Free(y, b) : world.Walkable(y, b);
                    if (!free) continue;
                    double v = -AiMath.G(y - e.X, b - e.Z) * .6 + world.Rand() * 6;
                    if (v > c) { c = v; l = new[] { y, b }; }
                }
            return l;
        }

        void AssignRoles(IAiWorld world)
        {
            var e = Alive().Where(h => h.State == "combat").ToList(); var i = e.Where(h => !h.Static).ToList();
            if (i.Count == 0) return;
            if (Morale < .3 && Lost >= 2) { foreach (var h in i) h.SetRole(world, "fallback"); State = "fallback"; return; }
            if (!Wave && homeN > 0 && AiMath.G(IntelX - HomeX, IntelZ - HomeZ) > 48) { State = "defend"; foreach (var h in i) h.SetRole(world, "hold"); return; }
            if (IntelAge(world) > 5)
            {
                State = "search";
                i.Sort((a, b) => AiMath.G(a.X - IntelX, a.Z - IntelZ).CompareTo(AiMath.G(b.X - IntelX, b.Z - IntelZ)));
                for (int d = 0; d < i.Count; d++) i[d].SetRole(world, d < Math.Min(2, i.Count) ? "search" : "hold");
                return;
            }
            State = "engaged";
            bool r = e.Any(h => h.Role == "mg");
            var l = new Dictionary<EnemyBrain, string>();
            var c = i.FirstOrDefault(h => h.Role2 == "flank" && world.Time - h.RoleSince < 25);
            if (c != null) l[c] = "flank";
            else if (i.Count >= 3 && world.Time - EngageT > 4)
            {
                EnemyBrain h = null; double d = -1;
                foreach (var p in i)
                {
                    if (p.FlankedT > -99 && world.Time - p.FlankedT < (StableT > 8 ? 12 : 30)) continue;
                    double m = p.Aggr + world.Rand() * .3;
                    if (m > d) { d = m; h = p; }
                }
                if (h != null && d > .55) { l[h] = "flank"; h.FlankedT = world.Time; }
            }
            if (!r && i.Count >= 2)
            {
                EnemyBrain h = null; double d = -1e9;
                foreach (var p in i)
                {
                    if (l.ContainsKey(p)) continue;
                    double m = (p.CanSee || world.Time - p.LastSeenT < 3 ? 2 : 0) - p.Aggr + (p.Cover != null ? .5 : 0);
                    if (m > d) { d = m; h = p; }
                }
                if (h != null) l[h] = "suppress";
            }
            foreach (var u in i)
            {
                if (l.ContainsKey(u)) continue;
                double f = AiMath.G(u.X - IntelX, u.Z - IntelZ);
                l[u] = u.Aggr > .45 || f > 35 || u.Wave || StableT > 12 ? "assault" : "hold";
            }
            foreach (var kv in l) kv.Key.SetRole(world, kv.Value);
        }

        static double Rt(IAiWorld w, double a, double b) => a + w.Rand() * (b - a);
    }
}
