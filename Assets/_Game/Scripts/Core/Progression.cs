// Ranks, XP and weapon upgrades — 1:1 port of the old game (data/export/formulas/economy.js):
//   __rkLvl(xp)  = highest i with xp >= __RK[i][1]                      (19 ranks, tables/ranks_*.json)
//   XP for a win = round((score − score already counted) · rate · (variant ? 1.5 : 1))
//   rank rewards = __RKC[level] coins for every level crossed
//   upgrades (ap) for [dmg, mag, acc, reload] levels 0..5:
//     dmg ×(1 + .08·u0); mag: magSize>1 → round(magSize·(1 + .1·u1)), else u1≥3 → 2 (single-shot weapons get a 2nd);
//     hip, ads, recoil ×(1 − .07·u2); reload ×(1 − .07·u3)
//   rank perks in __rkApply: L≥2 2× optic, L≥3 grenades 4 / smokes 3, L≥6 3× optic, L≥10 rifle reserve +60 and +1 RPG,
//     L≥12 +1 drone strike, L≥13 max health ×1.15 (L≥14 ×1.25)
using System;
using System.Collections.Generic;

namespace BQ.Core
{
    public sealed class Rank
    {
        public string Name;
        public int Xp;
        public string Reward;
    }

    public static class Ranks
    {
        public static int Level(IReadOnlyList<Rank> ranks, int xp)
        {
            int l = 0;
            for (int i = 0; i < ranks.Count; i++) if (xp >= ranks[i].Xp) l = i;
            return l;
        }

        public static int WinXp(double scoreDelta, double rate, bool variant) => Js.RoundInt(scoreDelta * rate * (variant ? 1.5 : 1));

        /// <summary>Coins paid for crossing from level l0 to l1 (__RKC).</summary>
        public static int RankCoins(IReadOnlyDictionary<int, int> rkc, int l0, int l1)
        {
            int c = 0;
            for (int q = l0 + 1; q <= l1; q++) if (rkc.TryGetValue(q, out var v)) c += v;
            return c;
        }

        public static double MaxHealthFactor(int level) => level >= 14 ? 1.25 : level >= 13 ? 1.15 : 1;

        /// <summary>__rkMig: XP of the old 11-rank system (bq_rank v&lt;2) -> 19-rank XP, keeping the position inside the
        /// rank. oldXp = __RKO (thresholds), oldMap = __RKOM (old rank -> new rank index).</summary>
        public static int MigrateOldXp(int xp, int[] oldXp, int[] oldMap, IReadOnlyList<Rank> ranks)
        {
            int l = 0;
            for (int i = 0; i < oldXp.Length; i++) if (xp >= oldXp[i]) l = i;
            double a = oldXp[l], b = l + 1 < oldXp.Length ? oldXp[l + 1] : a + 8000;
            double f = Math.Min(0.999, Math.Max(0, (xp - a) / (b - a)));
            int n = oldMap[l];
            double A = ranks[n].Xp, B = n + 1 < ranks.Count ? ranks[n + 1].Xp : A + 50000;
            return Js.RoundInt(A + f * (B - A));
        }
    }

    /// <summary>The weapon numbers upgrades touch (a subset of the old weapon objects).</summary>
    public sealed class WeaponStats
    {
        public string Id, Name;
        public double Dmg, Hip, Ads, Recoil, Reload, Rate;
        public int MagSize, ReserveMax, Noise;
        public WeaponStats Clone() => (WeaponStats)MemberwiseClone();
    }

    public static class Upgrades
    {
        public const int MaxLevel = 5;

        /// <summary>ap(o,u) from __shopStats: applied to a clean copy of the base stats at every mission start.</summary>
        public static WeaponStats Apply(WeaponStats baseStats, int[] u)
        {
            var o = baseStats.Clone();
            if (u == null || u.Length < 4) return o;
            o.Dmg *= 1 + 0.08 * u[0];
            if (o.MagSize > 1) o.MagSize = Js.RoundInt(o.MagSize * (1 + 0.1 * u[1]));
            else if (u[1] >= 3) o.MagSize = 2;
            double a = 1 - 0.07 * u[2];
            o.Hip *= a; o.Ads *= a; o.Recoil *= a;
            o.Reload *= 1 - 0.07 * u[3];
            return o;
        }

        /// <summary>The sidearm: the Zəfər pistol (__ZAF) replaces the suppressed pistol when chosen (pi) and owned; it has its own upgrades.</summary>
        public static WeaponStats Pistol(WeaponStats pistol, WeaponStats zafar, string zafarName, string pi, bool ownZafar, IDictionary<string, int[]> up)
        {
            bool z = pi == "zafar" && ownZafar;
            var b = pistol.Clone();
            if (z)
            {
                b.Noise = zafar.Noise; b.MagSize = zafar.MagSize; b.ReserveMax = zafar.ReserveMax; b.Rate = zafar.Rate; b.Dmg = zafar.Dmg;
                b.Hip = zafar.Hip; b.Ads = zafar.Ads; b.Recoil = zafar.Recoil; b.Reload = zafar.Reload; b.Name = zafarName;
            }
            up.TryGetValue(z ? "zafar" : "pistol", out var u);
            return Apply(b, u);
        }
    }
}
