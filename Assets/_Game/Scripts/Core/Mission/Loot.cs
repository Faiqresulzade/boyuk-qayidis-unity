// E9 — the mission's crates (the old crates / crateItems / lootFrom), engine-free: a crate holds items {k, n} (a545 rifle rounds,
// a9 pistol rounds, frag, smoke, rocket, sam, att …); taking from it moves what the player can carry (the reserve up to the gun's
// ReserveMax, grenades up to 4 / smoke up to 3) and leaves the rest in it. Rockets, missiles and attachments wait for their weapons.
using System;
using System.Collections.Generic;
using BQ.Core.Player;
using Newtonsoft.Json.Linq;

namespace BQ.Core.Mission
{
    public sealed class Crate
    {
        public double X, Y, Z; public bool Auto;
        public readonly List<(string k, int n, string a)> Items = new List<(string, int, string)>();
        public bool Empty => Items.Count == 0;

        public static List<Crate> From(JObject mission)
        {
            var l = new List<Crate>();
            foreach (var c in (mission["crates"] as JArray ?? new JArray()))
            {
                if (!(c is JObject o) || o["x"] == null) continue;
                var cr = new Crate { X = (double)o["x"], Z = (double)o["z"], Y = (double?)o["y"] ?? 0, Auto = (bool?)o["auto"] ?? false };
                foreach (var it in (o["items"] as JArray ?? new JArray())) cr.Items.Add(((string)it["k"], (int?)it["n"] ?? 1, (string)it["a"]));
                l.Add(cr);
            }
            return l;
        }

        public const int FragMax = 4, SmokeMax = 3;

        /// <summary>A fallen enemy's pockets (the old corpse loot): a rifleman 30 rounds of 5.45 and 6 of 9 mm; the machine gunner / sniper
        /// their own guns and 7.62 (not ours yet); then a grenade (30 %) or else a smoke (12 %). <paramref name="r"/> gives 0..1.</summary>
        public static Crate ForCorpse(string role, double x, double z, Func<double> r)
        {
            var c = new Crate { X = x, Z = z };
            if (role == "mg") { c.Items.Add(("wpn", 1, "pkm")); c.Items.Add(("a762", 100, null)); }
            else if (role == "sniper") { c.Items.Add(("wpn", 1, "svd")); c.Items.Add(("a762", 20, null)); }
            else { c.Items.Add(("a545", 30, null)); c.Items.Add(("a9", 6, null)); }
            if (r() < .3) c.Items.Add(("frag", 1, null)); else if (r() < .12) c.Items.Add(("smoke", 1, null));
            return c;
        }

        /// <summary>What the player can carry from it; returns the taken lines ("5.45 ×90", "qumbara ×2").</summary>
        public List<string> TakeInto(Gunner g, Grenades n, Func<string, GunDef> armory = null)
        {
            var got = new List<string>();
            // the weapons first: a PKM taken makes its 7.62 carryable in the same go
            for (int i = Items.Count - 1; i >= 0; i--) if (Items[i].k == "wpn") { var line = TakeItem(i, g, n, armory); if (line != null) got.Insert(0, line); }
            for (int i = Items.Count - 1; i >= 0; i--) { if (Items[i].k == "wpn") continue; var line = TakeItem(i, g, n, armory); if (line != null) got.Insert(0, line); }
            return got;
        }

        /// <summary>Whether the player can carry this kind at all (rounds, grenades, rockets, missiles, weapons); sights wait (T4.5).</summary>
        public static bool Carryable(string k) => k == "a545" || k == "a9" || k == "frag" || k == "smoke" || k == "rocket" || k == "sam" || k == "wpn" || k == "a762";
        /// <summary>With the player's guns: 7.62 only with a 7.62 gun carried (the old greyed "silahı yoxdur").</summary>
        public static bool Carryable(string k, Gunner g) => k == "a762" ? g != null && g.Pools.ContainsKey("762") : Carryable(k);

        /// <summary>The item's name in the bag ("5.45×39 güllə", "PKM pulemyotu", …).</summary>
        public static string NameOf(string k, string a)
        {
            switch (k)
            {
                case "a545": return "5.45×39 güllə"; case "a9": return "9×18 güllə"; case "a762": return "7.62 güllə";
                case "frag": return "Qumbara"; case "smoke": return "Tüstü qumbarası"; case "rocket": return "RPG raketi"; case "sam": return "İqla raketi";
                case "wpn": return a == "pkm" ? "PKM pulemyotu" : a == "svd" ? "SVD snayper tüfəngi" : "Silah (" + a + ")";
                case "att": return a == "x2" ? "2× nişangah" : a == "grip" ? "Tutacaq" : a == "reddot" ? "Kollimator" : a == "supp" ? "Səsboğucu" : "Əlavə (" + a + ")";
            }
            return k;
        }

        /// <summary>One item into the player's pockets, as much as fits (the rest stays); the taken line or null (nothing fit / not carryable).</summary>
        public string TakeItem(int i, Gunner g, Grenades n, Func<string, GunDef> armory = null)
        {
            if (i < 0 || i >= Items.Count) return null;
            var (k, cnt, a) = Items[i]; int take = 0; string name;
            if (k == "a545" || k == "a9")
            {
                string gid = k == "a545" ? "rifle" : "pistol";
                int wi = Array.FindIndex(g.Guns, x => x.Id == gid);
                if (wi >= 0) { var am = g.Ammo[wi]; take = Math.Min(cnt, Math.Max(0, g.Guns[wi].ReserveMax - am.Reserve)); am.Reserve += take; }
                name = k == "a545" ? "5.45" : "9 mm";
            }
            else if (k == "frag") { take = Math.Min(cnt, Math.Max(0, FragMax - n.Frags)); n.Frags += take; name = "qumbara"; }
            else if (k == "smoke") { take = Math.Min(cnt, Math.Max(0, SmokeMax - n.Smokes)); n.Smokes += take; name = "tüstü"; }
            else if (k == "rocket" || k == "sam")
            {
                int wi = Array.FindIndex(g.Guns, x => x.Id == (k == "rocket" ? "rpg" : "sam"));
                if (wi < 0) return null;
                var am = g.Ammo[wi]; int room = Math.Max(0, g.Guns[wi].ReserveMax + g.Guns[wi].MagSize - am.Mag - am.Reserve);
                take = Math.Min(cnt, room); for (int q = 0; q < take; q++) { if (am.Mag < g.Guns[wi].MagSize) am.Mag++; else am.Reserve++; }
                name = k == "rocket" ? "RPG raketi" : "İqla raketi";
            }
            else if (k == "a762")
            {
                if (!g.Pools.TryGetValue("762", out var p)) return null;
                take = Math.Min(cnt, Math.Max(0, Gunner.PoolMax - p.Reserve)); p.Reserve += take; name = "7.62";
            }
            else if (k == "wpn")
            {
                var def = armory?.Invoke(a); if (def == null || !g.AddPrimary(def)) return null;
                take = cnt; name = def.Name;
                if (take <= 0) return null;
                Items.RemoveAt(i); return name;
            }
            else return null;   // att: the sights come with T4.5
            if (take <= 0) return null;
            if (take >= cnt) Items.RemoveAt(i); else Items[i] = (k, cnt - take, a);
            return $"{name} ×{take}";
        }
    }
}
