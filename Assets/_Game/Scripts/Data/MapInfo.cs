// A map and its missions as imported from data/export/maps/<id> (Faz 1). Layout geometry lives in the map scene;
// this asset carries the identity and the per-mission data the mission system reads (Faz 6).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BQ.Data
{
    public enum MapKind { Campaign, Special, Endless }

    [Serializable]
    public class MissionInfo
    {
        public string id;                 // "main", side ids, "endless"; variants: "main@night", "main@sniper"
        public string title;
        public int tod;                   // index into GameTables.tod
        public float rain;
        public int stageCount;
        public int enemySpawns;           // base spawn entries (before __more)
        public TextAsset json;            // data/export/maps/<id>/mission_<mid>.json copied into the project
    }

    [CreateAssetMenu(menuName = "BQ/Map Info")]
    public class MapInfo : ScriptableObject
    {
        public string id;                 // old map id (save, analytics, online all use it: never change)
        public string nameAz, nameEn;
        public MapKind kind;
        public int order;
        public string coords, date, occupied, liberated;
        public bool heli, tank, uav, xt, jet, br;
        public string scenePath;          // Assets/_Game/Maps/<id>/<id>.unity
        public List<MissionInfo> missions = new List<MissionInfo>();
        public TextAsset defJson;         // def_az.json
        public TextAsset worldJson;       // world.json
        // runtime collision world for the player / AI (BQ.Core.Player.BoxWorld): boxes + house pieces, height grid, water
        public TextAsset collisionJson;   // Data/collision.json (BoxWorld.CollisionJson)
        public TextAsset heightBytes;     // Data/height.bytes (height.f32: w × d float32, 1 m, row = z)
        public TextAsset waterBytes;      // Data/water.bytes (water.u8 on the height grid), may be null
        public TextAsset walkBytes;       // Data/walk.bytes (walk.u8: the old nav grid, 1 = blocked), may be null

        public MissionInfo Mission(string mid) => missions.Find(m => m.id == mid);
    }
}
