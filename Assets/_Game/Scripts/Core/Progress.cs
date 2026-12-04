// Campaign progress and unlock rules — 1:1 port of the old game (data/export/formulas/save.js, release 2.9.16):
//   rw()      done = bq_done; legacy bq_shusha=true (1.x) adds done["shusha"]
//   __blk(e)  map e (campaign order) is blocked by the first earlier map whose main mission is not done, or whose side
//             missions (m.missions, never "endless") are not all done
//   S0()      campaign map -> "done" | "locked" | "open"
//   Px(m,t)   special maps: main is done/open (never locked); campaign/endless regions: S0. Then
//             main -> that; "endless" -> open only when the map is done; a side mission -> done if its key is done, else
//             open when the map is done or the map is xt / zr / jet / br, else locked
//   aw()      first open campaign map;  V6(m) -> first open side mission once the map is done, else "main"
//   keys      main = map id, side = "map:mid" (variants and copies use their base map's id)
using System.Collections.Generic;
using System.Linq;

namespace BQ.Core
{
    public sealed class MapRule
    {
        public string Id;
        public int CampaignIndex = -1;          // position in the campaign order (ts), -1 = not in it (special maps)
        public bool Special, Inf, Xt, Zr, Jet, Br, Heli, Tank, Uav;
        public List<string> Sides = new List<string>();     // m.missions ids (side missions)
        public List<string> Missions = new List<string>();  // Q3: "main", sides..., "endless" unless a vehicle/xt/br map
    }

    public enum Status { Locked, Open, Done }

    public sealed class ProgressRules
    {
        readonly List<MapRule> _campaign;
        readonly Dictionary<string, MapRule> _byId;

        public ProgressRules(IEnumerable<MapRule> maps)
        {
            var all = maps.ToList();
            _byId = all.ToDictionary(m => m.Id);
            _campaign = all.Where(m => m.CampaignIndex >= 0).OrderBy(m => m.CampaignIndex).ToList();
        }

        public IReadOnlyList<MapRule> Campaign => _campaign;
        public MapRule Map(string id) => _byId.TryGetValue(id, out var m) ? m : null;

        public static string Key(string mapId, string mid) => string.IsNullOrEmpty(mid) || mid == "main" ? mapId : mapId + ":" + mid;

        /// <summary>rw(): the done set the rules read.</summary>
        public static HashSet<string> EffectiveDone(IEnumerable<string> doneKeys, bool legacyShusha)
        {
            var d = new HashSet<string>(doneKeys ?? Enumerable.Empty<string>());
            if (legacyShusha) d.Add("shusha");
            return d;
        }

        /// <summary>__blk: what blocks campaign map number e (null = nothing).</summary>
        public (MapRule map, bool side)? Blocker(int e, ISet<string> done)
        {
            for (int j = 0; j < e && j < _campaign.Count; j++)
            {
                var m = _campaign[j];
                if (!done.Contains(m.Id)) return (m, false);
                if (m.Sides.Any(s => !done.Contains(m.Id + ":" + s))) return (m, true);
            }
            return null;
        }

        /// <summary>S0()[id] for a campaign map.</summary>
        public Status MapStatus(MapRule m, ISet<string> done)
        {
            if (done.Contains(m.Id)) return Status.Done;
            return Blocker(m.CampaignIndex, done) != null ? Status.Locked : Status.Open;
        }

        public Dictionary<string, Status> S0(ISet<string> done) => _campaign.ToDictionary(m => m.Id, m => MapStatus(m, done));

        /// <summary>Px(map, mid)</summary>
        public Status Mission(MapRule m, string mid, ISet<string> done)
        {
            Status e = m.Special ? (done.Contains(m.Id) ? Status.Done : Status.Open) : MapStatus(m, done);
            if (string.IsNullOrEmpty(mid) || mid == "main") return e;
            if (mid == "endless") return e == Status.Done ? Status.Open : Status.Locked;
            if (done.Contains(m.Id + ":" + mid)) return Status.Done;
            return e == Status.Done || m.Xt || m.Zr || m.Jet || m.Br ? Status.Open : Status.Locked;
        }

        /// <summary>aw(): first open campaign map, or null.</summary>
        public string FirstOpen(ISet<string> done) => _campaign.FirstOrDefault(m => MapStatus(m, done) == Status.Open)?.Id;

        /// <summary>V6(map): mission to preselect.</summary>
        public string NextMission(MapRule m, ISet<string> done)
        {
            if (MapStatus(m, done) != Status.Done) return "main";
            var t = m.Missions.FirstOrDefault(id => id != "main" && id != "endless" && Mission(m, id, done) == Status.Open);
            return t ?? "main";
        }

        /// <summary>Number of maps done (truthy keys without ':' are maps; the old __dyDone counts every truthy key).</summary>
        public static int DoneKeyCount(IEnumerable<string> doneKeys) => doneKeys?.Count() ?? 0;
    }
}
