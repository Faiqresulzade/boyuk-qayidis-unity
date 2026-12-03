// Enemy difficulty and squad scaling — 1:1 port of the old game (data/export/formulas/difficulty.js):
//   Ss()    = __lvE(__nbD(__Ss0()))
//   __Ss0   = yg[diffKey]; on Mincivan: acc×0.8, dmg×0.85, detect×1.1
//   __nbD   = new-player ease: level 1 (fewer than 2 maps done): acc×0.6 dmg×0.65 react×1.3 detect×1.25 atk=max(2,atk-1)
//             level 2 (fewer than 5): acc×0.8 dmg×0.82 react×1.12 detect×1.1; never in co-op
//   __lvE   = map-order ease f: order 1..5 → 0.9, other orders → 0.85, order 0 or co-op → 1
//             acc×f dmg×f react×(2−f) detect×(2−f)
//   __sqF   = (1 + 0.3·N)/1.9 with N = squad size (co-op: 4); 1 for heli/tank/uav maps and the sniper variant
//   __wv(n) = max(1, round(n·sqF·1.15))
//   __more  = extra soldiers per group: n = max(0, round(len·((1+k)·F − 1))), k = {easy .4, normal .65, hard .9}·nbMore
using System;
using System.Collections.Generic;

namespace BQ.Core
{
    /// <summary>One row of the old `yg` table (and its eased copies).</summary>
    public sealed class EnemyStats
    {
        public string Name;
        public double Acc, Dmg, React, Detect, Hp;
        public double Atk;          // grenade/attack aggressiveness; JS `d.atk||3`

        public EnemyStats Clone() => (EnemyStats)MemberwiseClone();

        public override string ToString() => $"{Name}: acc {Acc} dmg {Dmg} react {React} detect {Detect} hp {Hp} atk {Atk}";
    }

    /// <summary>What the difficulty depends on at mission start.</summary>
    public struct DifficultyContext
    {
        public string DiffKey;          // "easy" | "normal" | "hard"
        public string MapId;            // e.g. "mincivan"
        public int MapOrder;            // map.order (campaign 1..17, special 99+, inf regions their own order)
        public bool Coop;
        public int NewPlayerLevel;      // __NB.lv: 0, 1 or 2 (see NewPlayerLevelFor)
        public bool Heli, Tank, Uav;    // vehicle maps
        public string Variant;          // "std" | "night" | "sniper"
        public int SquadSize;           // __sqN(): 2, 4, or 6/8/10 when unlocked by ad for this mission
    }

    public static class Difficulty
    {
        /// <summary>__nbSet: level from the number of maps done (keys of bq_done with a true value).</summary>
        public static int NewPlayerLevelFor(int mapsDone, bool coop) => coop ? 0 : mapsDone < 2 ? 1 : mapsDone < 5 ? 2 : 0;

        /// <summary>__nbMore</summary>
        public static double NewPlayerMore(int level) => level == 1 ? 0.4 : level == 2 ? 0.7 : 1;

        /// <summary>__lvF</summary>
        public static double LevelFactor(int mapOrder, bool coop) => coop || mapOrder == 0 ? 1 : mapOrder <= 5 ? 0.9 : 0.85;

        /// <summary>Ss(): the enemy stats in effect. `table` = yg (data/export/tables/enemies_*.json).</summary>
        public static EnemyStats Resolve(IReadOnlyDictionary<string, EnemyStats> table, DifficultyContext c)
        {
            if (!table.TryGetValue(c.DiffKey ?? "normal", out var d)) throw new ArgumentException("unknown difficulty " + c.DiffKey);
            d = d.Clone();
            if (c.MapId == "mincivan") { d.Acc *= 0.8; d.Dmg *= 0.85; d.Detect *= 1.1; }
            int L = c.Coop ? 0 : c.NewPlayerLevel;                  // __nbSet sets 0 in co-op
            if (L == 1) { d.Acc *= 0.6; d.Dmg *= 0.65; d.React *= 1.3; d.Detect *= 1.25; d.Atk = Math.Max(2, (d.Atk == 0 ? 3 : d.Atk) - 1); }
            else if (L == 2) { d.Acc *= 0.8; d.Dmg *= 0.82; d.React *= 1.12; d.Detect *= 1.1; }
            double f = LevelFactor(c.MapOrder, c.Coop);
            if (f != 1) { d.Acc *= f; d.Dmg *= f; d.React *= 2 - f; d.Detect *= 2 - f; }
            return d;
        }

        /// <summary>__sqF</summary>
        public static double SquadFactor(DifficultyContext c)
        {
            if (c.Heli || c.Tank || c.Uav || c.Variant == "sniper") return 1;
            return (1 + 0.3 * (c.Coop ? 4 : c.SquadSize)) / 1.9;
        }

        /// <summary>__wv: wave size</summary>
        public static int Wave(int n, DifficultyContext c) => Math.Max(1, Js.RoundInt(n * SquadFactor(c) * 1.15));

        /// <summary>__more: how many extra soldiers a group of `listLength` gets (only groups with group id ≠ 0 and
        /// at least 2 soldiers, and only if the group has "base" soldiers: not garrison/static/mg/sniper/fixed height).
        /// Placement (random ring 2.5–5.5 m around a base soldier, skipped if not walkable or in water) is gameplay code.</summary>
        public static int ExtraSoldiers(int listLength, DifficultyContext c)
        {
            double k;
            switch (c.DiffKey) { case "easy": k = 0.4; break; case "hard": k = 0.9; break; default: k = 0.65; break; }
            k *= NewPlayerMore(c.Coop ? 0 : c.NewPlayerLevel);
            double F = SquadFactor(c);
            return Math.Max(0, Js.RoundInt(listLength * ((1 + k) * F - 1)));
        }

        /// <summary>__sqN (squad size the player gets): bq_squadn is 2 or 4; 6/8/10 only when unlocked by ad.</summary>
        public static int SquadSize(int storedSquadN, int paidForThisMission)
        {
            if (paidForThisMission > 4) return paidForThisMission;
            return storedSquadN == 2 ? 2 : 4;
        }
    }
}
