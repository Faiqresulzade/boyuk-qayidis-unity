// T2.5: data/export/tables (Faz 1, old game 2.9.16) -> Assets/_Game/Data/GameTables.asset.
// Numbers are copied as they are; nothing is typed by hand (Q2).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BQ.Data;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace BQ.EditorTools
{
    public static class DataImporter
    {
        public const string ExportDir = "data/export";
        public const string DataDir = "Assets/_Game/Data";
        public const string TablesAsset = DataDir + "/GameTables.asset";

        [MenuItem("Böyük Qayıdış/2. Cədvəlləri import et")]
        /// <summary>The 16 time-of-day presets straight from the export (also used by MapImporter, so lighting never depends on the asset).</summary>
        public static List<TodPreset> LoadTod()
        {
            var T = Load("tables/tod_az.json");
            return ((JArray)T["dc"]).Select(d => new TodPreset
            {
                sky = C(d["sky"]), horizon = C(d["hor"]), fog = C(d["fog"]), sunColor = C(d["sunCol"]),
                hemiSky = C(d["hemiSky"]), hemiGround = C(d["hemiGr"]),
                far = F(d["far"]), sun = F(d["sun"]), hemi = F(d["hemi"]), rain = F(d["rain"]),
                sunDirOld = d["sd"] is JArray sd ? new Vector3(F(sd[0]), F(sd[1]), F(sd[2])) : Vector3.up,
            }).ToList();
        }

        public static void ImportAll()
        {
            if (!Directory.Exists(ExportDir)) { Debug.LogError("[BQ] data/export yoxdur (Faz 1)."); return; }
            Directory.CreateDirectory(DataDir);
            var t = AssetDatabase.LoadAssetAtPath<GameTables>(TablesAsset);
            if (t == null) { t = ScriptableObject.CreateInstance<GameTables>(); AssetDatabase.CreateAsset(t, TablesAsset); }

            var W = Load("tables/weapons_az.json");
            var shop = W["__SH"]?["W"] as JObject;
            t.weapons = new List<WeaponRow>();
            foreach (var o in (JArray)W["Hr"]) t.weapons.Add(Weapon((string)o["id"], (JObject)o, "Hr", shop));
            foreach (var p in ((JObject)W["PWS"]).Properties()) t.weapons.Add(Weapon(p.Name, (JObject)p.Value, "PWS", shop));

            var E = Load("tables/enemies_az.json");
            t.difficulties = ((JObject)E["yg"]).Properties().Select(p => new DifficultyRow
            {
                key = p.Name, name = (string)p.Value["name"], acc = F(p.Value["acc"]), dmg = F(p.Value["dmg"]), react = F(p.Value["react"]),
                detect = F(p.Value["detect"]), hp = F(p.Value["hp"]), atk = F(p.Value["atk"]),
            }).ToList();

            var R = Load("tables/ranks_az.json");
            var rkc = (JObject)R["__RKC"];
            t.ranks = ((JArray)R["__RK"]).Select((r, i) => new RankRow
            {
                name = (string)r[0], xp = (int)r[1], reward = (string)r[2], coins = rkc?[i.ToString()] != null ? (int)rkc[i.ToString()] : 0,
            }).ToList();

            t.tod = LoadTod();

            var A = Load("tables/ads_az.json");
            t.adLimits = ((JObject)A["IH"]).Properties().Select(p => new AdLimit
            {
                kind = p.Name, perMission = (double)p.Value >= int.MaxValue ? int.MaxValue : (int)(double)p.Value,
            }).ToList();

            EditorUtility.SetDirty(t);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BQ] GameTables: {t.weapons.Count} silah, {t.difficulties.Count} çətinlik, {t.ranks.Count} rütbə, {t.tod.Count} vaxt preseti, {t.adLimits.Count} reklam limiti.");
        }

        static WeaponRow Weapon(string id, JObject o, string source, JObject shop) => new WeaponRow
        {
            id = id, name = (string)o["name"], source = source,
            magSize = I(o["magSize"]), reserveMax = I(o["reserveMax"]), res0 = I(o["res0"]), pellets = I(o["pellets"]),
            rate = F(o["rate"]), dmg = F(o["dmg"]), hip = F(o["hip"]), ads = F(o["ads"]), recoil = F(o["recoil"]),
            reload = F(o["reload"]), noise = F(o["noise"]), zoom = F(o["zoom"]),
            auto = o["auto"] != null && (bool)o["auto"], ap = F(o["ap"]), sound = (string)o["snd"] ?? "",
            pool = (string)o["pool"] ?? "", price = shop?[id]?["p"] != null ? (int)shop[id]["p"] : 0,
            rawJson = o.ToString(Newtonsoft.Json.Formatting.None),
        };

        internal static JObject Load(string rel) => JObject.Parse(File.ReadAllText(Path.Combine(ExportDir, rel)));
        internal static float F(JToken t) => t == null || t.Type == JTokenType.Null ? 0f : (float)(double)t;
        internal static int I(JToken t) => t == null || t.Type == JTokenType.Null ? 0 : (int)(double)t;
        static Color C(JToken t) => t != null && ColorUtility.TryParseHtmlString((string)t, out var c) ? c : Color.magenta;
    }
}
