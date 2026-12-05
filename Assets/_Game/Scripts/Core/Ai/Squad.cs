// A squad of enemies (the old DM class): shared intel on the player, engagement, morale, who may move, and the roles.
// The old assignRoles also picks flankers (W4 flank points) — that and cover come with T5.1b; here: fallback on low morale,
// defend when the intel is far from home, search when the intel is old, otherwise the boldest mobile member assaults and
// the rest hold.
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
            movers.RemoveWhere(s => s.Dead || (s.Tac != "move" && s.Tac != "push" && s.Tac != "flankMove"));
            if (movers.Count >= i) return false;
            movers.Add(t); return true;
        }

        public void DoneMove(EnemyBrain t) => movers.Remove(t);

        /// <summary>Per frame: stable time (intel position unchanged), role assignment.</summary>
        public void Update(IAiWorld world, double dt)
        {
            w = world;
            if (!Engaged) return;
            double dx = IntelX - lastIx, dz = IntelZ - lastIz;
            if (dx * dx + dz * dz > 9) { StableT = 0; lastIx = IntelX; lastIz = IntelZ; } else StableT += dt;
            RoleT -= dt;
            if (RoleT <= 0) { RoleT = 2.5; AssignRoles(world); }
            if (Alive().All(m => m.State != "combat") && IntelAge(world) > 30) { Engaged = false; State = "calm"; movers.Clear(); IntelT = -99; StableT = 0; }
        }
        double lastIx, lastIz;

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
            var bold = i.OrderByDescending(h => h.Aggr).ToList();
            int nAssault = Math.Max(1, i.Count / 2);
            for (int d = 0; d < bold.Count; d++) bold[d].SetRole(world, d < nAssault && bold[d].Health > 50 ? "assault" : "hold");
        }

        static double Rt(IAiWorld w, double a, double b) => a + w.Rand() * (b - a);
    }
}
