// Game-wide numbers imported from the old game (data/export/tables, Faz 1) by BQ.Editor.DataImporter.
// Values are the old game's exactly; the importer never edits them by hand (Q2 parity).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BQ.Data
{
    [Serializable]
    public class WeaponRow
    {
        public string id;            // rifle, pistol, rpg, sam (base) / shop keys (pkm, svd, m416...)
        public string name;
        public string source;        // "Hr" (base), "PWS" (shop)
        public int magSize, reserveMax, res0, pellets;
        public float rate, dmg, hip, ads, recoil, reload, noise, zoom;
        public bool auto;
        public float ap;             // armour-piercing share (İstiqlal 0.6), 0 = none
        public string sound;         // sound family override ("mg"), empty = default
        public string pool;          // shared ammo pool ("762") or empty
        public int price;            // shop price (coins), 0 = base weapon
        [TextArea] public string rawJson;   // the full old object, for fields not mapped yet
    }

    [Serializable]
    public class DifficultyRow
    {
        public string key;           // easy / normal / hard
        public string name;
        public float acc, dmg, react, detect, hp, atk;
    }

    [Serializable]
    public class RankRow
    {
        public string name;
        public int xp;
        public string reward;
        public int coins;            // __RKC: coins paid when this rank is reached
    }

    /// <summary>One of the 16 time-of-day presets (old `dc`), as the old game runs them (after its 2.6.1 lighting lift).</summary>
    [Serializable]
    public class TodPreset
    {
        public Color sky, horizon, fog, sunColor, hemiSky, hemiGround;
        public float far, sun, hemi, rain;
        public Vector3 sunDirOld;    // old axes (x east, y up, z south); Unity direction = (x, y, -z)
        public Vector3 SunDirUnity => new Vector3(sunDirOld.x, sunDirOld.y, -sunDirOld.z);
    }

    [Serializable]
    public class AdLimit
    {
        public string kind;          // revive, double, supply, drone, heli, tank, btr, uav, squad, coins, crate, brrev, endless
        public int perMission;       // 1e9 in the old table = unlimited -> int.MaxValue
    }

    [CreateAssetMenu(menuName = "BQ/Game Tables")]
    public class GameTables : ScriptableObject
    {
        public string sourceVersion = "2.9.16 (versionCode 96)";
        public List<WeaponRow> weapons = new List<WeaponRow>();
        public List<DifficultyRow> difficulties = new List<DifficultyRow>();
        public List<RankRow> ranks = new List<RankRow>();
        public List<TodPreset> tod = new List<TodPreset>();
        public List<AdLimit> adLimits = new List<AdLimit>();

        public WeaponRow Weapon(string id) => weapons.Find(w => w.id == id);
        public DifficultyRow Difficulty(string key) => difficulties.Find(d => d.key == key);
    }
}
