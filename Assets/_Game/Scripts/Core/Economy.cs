// Coins, score and XP — 1:1 port of the old game (formulas/economy.js + the victory code, 2.9.16):
//   kill            __SH.KILL[diff] (easy 2, normal 2, hard 3) — no analytics event for kills
//   win             round(__SH.WIN[diff] (120/180/260) × __infRK(map)); "double" ad pays the same again
//   victory score   round((score + max(0, 2400 − t)·2 + (hard 3000 | normal 1000 | easy 0)) × __infRK(map)), t = round(mission seconds)
//   XP              round(scoreSinceLastAward × rate × (variant ? 1.5 : 1)); rate: victory .1, death .04
//   __infRK         campaign/special 1; endless region k: min(2.5, 1 + .03·(k − 1)), ×2 on the main mission of a heavy region
//   __coin          balance = max(0, balance + round(n))
//   new shop        200 + 100·min(15, maps done) coins; rank ≥ 4 owns + equips PKM, rank ≥ 9 also SVD (players from before the shop)
//   upgrades        level cost __SH.UPC = 150, 300, 500, 800, 1200; vehicles 2500 each; shop ad +150 coins, 60 s cooldown
using System;
using System.Collections.Generic;

namespace BQ.Core
{
    public static class Economy
    {
        public static readonly IReadOnlyDictionary<string, int> KillCoinsBy = new Dictionary<string, int> { { "easy", 2 }, { "normal", 2 }, { "hard", 3 } };
        public static readonly IReadOnlyDictionary<string, int> WinCoinsBy = new Dictionary<string, int> { { "easy", 120 }, { "normal", 180 }, { "hard", 260 } };
        public static readonly int[] UpgradeCost = { 150, 300, 500, 800, 1200 };
        public const int VehiclePrice = 2500, ShopAdCoins = 150, ShopAdCooldownMs = 60000;
        public const double XpRateWin = 0.1, XpRateDeath = 0.04;

        public static int KillCoins(string diff) => KillCoinsBy.TryGetValue(diff ?? "", out var c) ? c : 2;

        /// <summary>__infRK. infK = region number (0 / not endless = 1×); mid = mission id (null or "main" for the main mission).</summary>
        public static double InfFactor(bool inf, int infK, bool heavy, string mid)
        {
            if (!inf) return 1;
            double f = Math.Min(2.5, 1 + 0.03 * (infK - 1));
            bool main = string.IsNullOrEmpty(mid) || mid == "main";
            return f * (heavy && main ? 2 : 1);
        }

        public static int WinCoins(string diff, double infFactor) => Js.RoundInt((WinCoinsBy.TryGetValue(diff ?? "", out var c) ? c : 180) * infFactor);

        public static int VictoryScore(double score, double missionSeconds, string diff, double infFactor)
        {
            int a = Js.RoundInt(missionSeconds);
            double o = Math.Max(0, 2400 - a) * 2 + (diff == "hard" ? 3000 : diff == "normal" ? 1000 : 0);
            return Js.RoundInt((score + o) * infFactor);
        }

        public static int Xp(double scoreSinceLastAward, double rate, bool variant) => Ranks.WinXp(scoreSinceLastAward, rate, variant);

        public static int AddCoins(int balance, double n) => Math.Max(0, balance + Js.RoundInt(n));

        /// <summary>__shS for a profile without bq_shop: starting coins and the weapons rank already gave.</summary>
        public static (int coins, List<string> own) NewShop(int mapsDoneKeys, int rankLevel)
        {
            var own = new List<string>();
            if (rankLevel >= 4) own.Add("pkm");
            if (rankLevel >= 9) own.Add("svd");
            return (200 + Math.Min(15, mapsDoneKeys) * 100, own);
        }

        public static int UpgradePrice(int currentLevel) => currentLevel >= 0 && currentLevel < UpgradeCost.Length ? UpgradeCost[currentLevel] : -1;
    }
}

namespace BQ.Core
{
    /// <summary>The weapon numbers the shop upgrades touch (old game Hr / PWS entries).</summary>
    public sealed class WeaponStats
    {
        public string Id, Name; public double Dmg, Hip, Ads, Recoil, Reload, Rate; public int MagSize, ReserveMax, Noise;
        public WeaponStats Clone() => (WeaponStats)MemberwiseClone();
    }

    /// <summary>__shopStats: upgrade levels u = [damage, magazine, accuracy, reload], each 0..5.</summary>
    public static class WeaponUpgrades
    {
        public static WeaponStats Apply(WeaponStats b, int[] u)
        {
            var o = b.Clone();
            if (u == null) return o;
            o.Dmg *= 1 + .08 * u[0];
            if (o.MagSize > 1) o.MagSize = Js.RoundInt(o.MagSize * (1 + .1 * u[1]));
            else if (u[1] >= 3) o.MagSize = 2;
            double a = 1 - .07 * u[2];
            o.Hip *= a; o.Ads *= a; o.Recoil *= a;
            o.Reload *= 1 - .07 * u[3];
            return o;
        }

        /// <summary>The sidearm: the Zəfər pistol replaces the suppressed pistol when it is chosen (pi) and owned; its upgrades are kept apart.</summary>
        public static WeaponStats Pistol(WeaponStats pistol, WeaponStats zafar, string zafarName, string pi, bool ownZafar, System.Collections.Generic.IDictionary<string, int[]> up)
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
