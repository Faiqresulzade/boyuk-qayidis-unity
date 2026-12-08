// B1 / B2 / B3 — the guns by the old ids (GameTables.weapons: the base Hr list and the shop's PWS entries) as Core GunDefs, with the
// old PWM handling (the scoped rifles: PSO, zoom 18.75). The loot's "wpn" (a fallen machine gunner's PKM, a sniper's SVD), the
// sniper variant's SVD and the shop go through Get.
using BQ.Core.Player;

namespace BQ.Gameplay
{
    public static class Arsenal
    {
        /// <summary>The old PWM table's scoped rifles (scope "pso", zoom 18.75).</summary>
        static readonly string[] Scoped = { "svd", "m24", "vashag", "istiqlal", "kar98", "galil", "awm" };
        /// <summary>The old PWM table's bullpups with their own optic (ADS ×.8): AUG zoom 40, Tavor 44.</summary>
        static bool Bullpup(string id) => id == "aug" || id == "tavor";

        /// <summary>The gun of this id (pkm, svd, m416 …; rpg, sam), or null when the tables do not have it.</summary>
        public static GunDef Get(string id)
        {
            if (id == "rpg") return GunDef.Rpg();
            if (id == "sam") return GunDef.Sam();
            var t = Profile.Tables; var w = t != null ? t.Weapon(id) : null;
            if (w == null) return null;
            var g = new GunDef
            {
                Id = "rifle", Name = string.IsNullOrEmpty(w.name) ? id : w.name, MagSize = w.magSize, ReserveMax = w.reserveMax, Pellets = w.pellets,
                Rate = w.rate, Dmg = w.dmg, Hip = w.hip, Ads = w.ads, Recoil = w.recoil, Reload = w.reload, Zoom = w.zoom, Noise = (int)w.noise,
                Auto = w.auto, Pool = string.IsNullOrEmpty(w.pool) ? null : w.pool, Sound = string.IsNullOrEmpty(w.sound) ? null : w.sound, Ap = w.ap,
                PSpread = w.pellets > 0 ? .05 : 0
            };
            if (System.Array.IndexOf(Scoped, id) >= 0) { g.Scope = "pso"; g.Zoom = 18.75; }
            if (Bullpup(id)) g.AdsMul = .8;
            return g;
        }

        /// <summary>The reserve a bought gun brings (the old res0), else its pool's.</summary>
        public static int Res0(string id) { var t = Profile.Tables; var w = t != null ? t.Weapon(id) : null; return w != null ? w.res0 : 0; }

        /// <summary>The stand-in's shape for a gun (until its model, T4.12): "mg", "sniper", "smg", "shotgun", "rpg", "sam", else "rifle".</summary>
        public static string Shape(GunDef g)
        {
            if (g == null) return "rifle";
            if (g.Id == "rpg" || g.Id == "sam") return g.Id;
            if (g.Pellets > 0) return "shotgun";
            if (g.Scope == "pso") return "sniper";
            if (g.MagSize >= 100) return "mg";
            if (g.Rate <= .06 || g.Dmg <= 28) return "smg";
            return "rifle";
        }
    }
}
