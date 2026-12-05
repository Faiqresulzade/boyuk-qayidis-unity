// The running map (T4.1): its MapInfo and the old game's collision world (BoxWorld) the player and the AI move in.
// Old coordinates (x east, y up, z south) are the game's own; Unity = (x, y, −z), yaw → −yaw (three.js looks down −z).
using BQ.Core.Player;
using BQ.Data;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class MapRuntime : MonoBehaviour
    {
        public MapInfo info;
        public BoxWorld World { get; private set; }
        public BQ.Core.Ai.NavGrid Nav { get; private set; }          // the old nav grid (null on maps imported before T5.1b)
        public BQ.Core.Ai.CoverGrid Covers { get; private set; }
        public static MapRuntime Current { get; private set; }

        public static Vector3 ToUnity(double x, double y, double z) => new Vector3((float)x, (float)y, (float)-z);
        public static void ToOld(Vector3 p, out double x, out double y, out double z) { x = p.x; y = p.y; z = -p.z; }

        void Awake()
        {
            Current = this;
            Load();
        }

        void OnDestroy() { if (Current == this) Current = null; }

        public BoxWorld Load()
        {
            if (World != null) return World;
            if (info == null || info.collisionJson == null || info.heightBytes == null)
            {
                Debug.LogWarning("[BQ] MapRuntime: xəritənin toqquşma datası yoxdur (MapImporter-i yenidən işlət)");
                return null;
            }
            var col = JObject.Parse(info.collisionJson.text);
            World = BoxWorld.FromCollision(col, info.heightBytes.bytes, info.waterBytes != null ? info.waterBytes.bytes : null);
            Nav = BQ.Core.Ai.NavGrid.FromCollision(col, info.walkBytes != null ? info.walkBytes.bytes : null);
            Covers = BQ.Core.Ai.CoverGrid.FromCollision(col, Nav);
            return World;
        }
    }
}
