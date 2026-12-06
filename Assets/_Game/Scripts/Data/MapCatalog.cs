// T6.9 — the maps the game can start, in menu order (built by the project setup from the MapInfo assets whose scenes exist).
using System.Collections.Generic;
using UnityEngine;

namespace BQ.Data
{
    public class MapCatalog : ScriptableObject
    {
        public List<MapInfo> maps = new List<MapInfo>();
        public GameTables tables;   // the ranks (Profile) and the rest of the old tables
    }
}
