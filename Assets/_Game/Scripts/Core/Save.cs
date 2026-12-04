// Save store + migration from the old WebView game (Q5, ARXITEKTURA §12).
// Design: the Unity save keeps the old key -> JSON-string layout (bq_shop, bq_done, bq_rank, ...) exactly, so migration is
// lossless and every format documented in data/export/save/ stays valid; game systems read typed views on top of it.
// Persisted as one JSON file {"v":1,"kv":{...}} by an ISaveIO (atomic write + backup on the device side).
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BQ.Core
{
    public interface ISaveIO
    {
        string Read();              // null when there is no save yet
        void Write(string json);    // must be atomic (write temp + replace, keep one backup)
    }

    public sealed class SaveStore
    {
        public const int FormatVersion = 1;
        readonly SortedDictionary<string, string> _kv = new SortedDictionary<string, string>(StringComparer.Ordinal);

        public IEnumerable<string> Keys => _kv.Keys;
        public int Count => _kv.Count;
        public bool Has(string key) => _kv.ContainsKey(key);
        public string Get(string key) => _kv.TryGetValue(key, out var v) ? v : null;
        public void Set(string key, string raw) { if (raw == null) _kv.Remove(key); else _kv[key] = raw; }
        public void Remove(string key) => _kv.Remove(key);

        /// <summary>Old Oo.get(n): JSON.parse(localStorage["bq_"+n]) with a fallback.</summary>
        public JToken GetJson(string key, JToken fallback = null)
        {
            var raw = Get(key);
            if (raw == null) return fallback;
            try { return JToken.Parse(raw); } catch (JsonException) { return fallback; }
        }

        public void SetJson(string key, JToken value) => Set(key, value?.ToString(Formatting.None));

        public string Serialize() => new JObject { ["v"] = FormatVersion, ["kv"] = JObject.FromObject(_kv) }.ToString(Formatting.None);

        public static SaveStore Deserialize(string json)
        {
            var s = new SaveStore();
            if (string.IsNullOrEmpty(json)) return s;
            var o = JObject.Parse(json);
            if (o["kv"] is JObject kv) foreach (var p in kv.Properties()) s.Set(p.Name, (string)p.Value);
            return s;
        }

        // ---- typed views used everywhere (formats: data/export/save/keys_static.json)
        public HashSet<string> DoneKeys()
        {
            var d = GetJson("bq_done") as JObject;
            var set = new HashSet<string>(d?.Properties().Where(p => Truthy(p.Value)).Select(p => p.Name) ?? Enumerable.Empty<string>());
            var legacy = GetJson("bq_shusha");
            if (legacy != null && Truthy(legacy)) set.Add("shusha");
            return set;
        }

        public int Coins => (int)((GetJson("bq_shop") as JObject)?["c"]?.Value<double?>() ?? 0);
        public int RankXp => (int)((GetJson("bq_rank") as JObject)?["xp"]?.Value<double?>() ?? 0);

        internal static bool Truthy(JToken t)
        {
            switch (t?.Type)
            {
                case JTokenType.Boolean: return (bool)t;
                case JTokenType.Integer: return (long)t != 0;
                case JTokenType.Float: return (double)t != 0 && !double.IsNaN((double)t);
                case JTokenType.String: return ((string)t).Length > 0;
                case JTokenType.Object: case JTokenType.Array: return true;
                default: return false;
            }
        }
    }

    public sealed class MigrationResult
    {
        public SaveStore Save;
        public readonly List<string> Notes = new List<string>();
        public int Coins, MapsDone, KeysDone, RankXp, RankLevel, WeaponsOwned, VehiclesOwned, SkinsOwned;
        public int? OldRankXp;          // set when __rkMig converted an old (v<2) rank
    }

    public static class Migration
    {
        /// <summary>Keys not carried over: browser/SDK state and short-lived online state.</summary>
        static bool Dropped(string key) =>
            !key.StartsWith("bq_", StringComparison.Ordinal) || key == "bq_mock_uid" || key.StartsWith("bq_room:", StringComparison.Ordinal);

        /// <summary>Old localStorage (bq_migrate.json or the WebView LevelDB) -> Unity save. Keeps every bq_* value as it is,
        /// folds the 1.x Shusha flag into bq_done, converts an old rank (v&lt;2) with __rkMig, and summarises for the
        /// "welcome back" screen and analytics.</summary>
        public static MigrationResult FromOld(IReadOnlyDictionary<string, string> old, IReadOnlyList<Rank> ranks, int[] oldRankXp, int[] oldRankMap)
        {
            var r = new MigrationResult { Save = new SaveStore() };
            foreach (var kv in old)
            {
                if (Dropped(kv.Key)) { r.Notes.Add("dropped " + kv.Key); continue; }
                r.Save.Set(kv.Key, kv.Value);
            }
            var s = r.Save;
            // 1.x: bq_shusha=true -> bq_done.shusha (rw() does this on every read; we make it permanent)
            var legacy = s.GetJson("bq_shusha");
            if (legacy != null && SaveStore.Truthy(legacy))
            {
                var d = s.GetJson("bq_done") as JObject ?? new JObject();
                d["shusha"] = true;
                s.SetJson("bq_done", d);
                s.Remove("bq_shusha");
                r.Notes.Add("bq_shusha folded into bq_done");
            }
            // rank: v<2 -> __rkMig
            if (s.GetJson("bq_rank") is JObject rk && rk["v"]?.Value<int?>() != 2)
            {
                int xp = (int)(rk["xp"]?.Value<double?>() ?? 0);
                int nx = Ranks.MigrateOldXp(xp, oldRankXp, oldRankMap, ranks);
                s.SetJson("bq_rank", new JObject { ["xp"] = nx, ["v"] = 2, ["old"] = xp });
                r.OldRankXp = xp;
                r.Notes.Add($"rank migrated {xp} -> {nx}");
            }
            // coins: a corrupt/negative value must not break the shop
            if (s.GetJson("bq_shop") is JObject shop)
            {
                var c = shop["c"];
                if (c == null || (c.Type != JTokenType.Integer && c.Type != JTokenType.Float) || (double)c < 0)
                {
                    shop["c"] = Math.Max(0, (int)(c?.Type == JTokenType.Integer || c?.Type == JTokenType.Float ? (double)c : 0));
                    s.SetJson("bq_shop", shop);
                    r.Notes.Add("coins repaired");
                }
                r.WeaponsOwned = (shop["own"] as JObject)?.Properties().Count(p => SaveStore.Truthy(p.Value)) ?? 0;
                r.VehiclesOwned = (shop["veh"] as JObject)?.Properties().Count(p => SaveStore.Truthy(p.Value)) ?? 0;
            }
            if (s.GetJson("bq_sk") is JObject sk) r.SkinsOwned = (sk["own"] as JObject)?.Properties().Count(p => SaveStore.Truthy(p.Value)) ?? 0;
            var done = s.DoneKeys();
            r.KeysDone = done.Count;
            r.MapsDone = done.Count(k => k.IndexOf(':') < 0);
            r.Coins = s.Coins;
            r.RankXp = s.RankXp;
            r.RankLevel = Ranks.Level(ranks, r.RankXp);
            return r;
        }
    }
}
