// T9.1 — the player's profile (PlayerPrefs for now; the old save format / cloud come with T9.x / T12.7): coins, XP, the rank
// they give (Core Ranks, the old __RK table from GameTables) and the maps finished. A win banks its coins and XP once
// (AwardWin) and pays the coins of every rank crossed (the old __RKC).
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using BQ.Data;
using UnityEngine;

namespace BQ.Gameplay
{
    public static class Profile
    {
        const string KCoins = "bq.coins", KXp = "bq.xp", KDone = "bq.done";
        static GameTables tables;
        /// <summary>Set by GameFlow (the Boot scene's catalog); in the editor a map scene started on its own finds it itself.</summary>
        public static GameTables Tables
        {
            get
            {
#if UNITY_EDITOR
                if (tables == null) tables = UnityEditor.AssetDatabase.LoadAssetAtPath<GameTables>("Assets/_Game/Data/GameTables.asset");
#endif
                return tables;
            }
            set { tables = value; }
        }

        public static int Coins { get => PlayerPrefs.GetInt(KCoins, 0); private set => PlayerPrefs.SetInt(KCoins, Mathf.Max(0, value)); }
        public static int Xp { get => PlayerPrefs.GetInt(KXp, 0); private set => PlayerPrefs.SetInt(KXp, Mathf.Max(0, value)); }

        static List<Rank> Ranks => Tables == null ? new List<Rank>() : Tables.ranks.Select(r => new Rank { Name = r.name, Xp = r.xp, Reward = r.reward }).ToList();
        public static int Level => Ranks.Count == 0 ? 0 : BQ.Core.Ranks.Level(Ranks, Xp);
        public static string RankName { get { var r = Ranks; return r.Count == 0 ? "" : r[BQ.Core.Ranks.Level(r, Xp)].Name; } }
        /// <summary>XP to the next rank (0 at the top).</summary>
        public static int XpToNext { get { var r = Ranks; int l = r.Count == 0 ? 0 : BQ.Core.Ranks.Level(r, Xp); return l + 1 < r.Count ? r[l + 1].Xp - Xp : 0; } }

        /// <summary>A finished map ("fuzuli": its main mission) or side mission ("fuzuli:qrad"), as the old bq_done keys.</summary>
        public static bool IsDone(string key) => (PlayerPrefs.GetString(KDone, "")).Split(',').Contains(key);
        /// <summary>The maps whose main mission is finished (the old count of bq_done's map keys).</summary>
        public static int MapsDone => PlayerPrefs.GetString(KDone, "").Split(',').Count(k => k != "" && !k.Contains(":"));
        public static void AddCoins(int n) { Coins += n; PlayerPrefs.Save(); }

        public struct Award { public int XpGained, LevelFrom, LevelTo, RankCoins; public string NewRank, Reward; }

        /// <summary>Banks a win: the XP and coins, the rank coins of every level crossed, the map marked finished.</summary>
        public static Award AwardWin(Hud.MissionResult r, string mapId, string missionId = "main")
        {
            var ranks = Ranks; int l0 = ranks.Count == 0 ? 0 : BQ.Core.Ranks.Level(ranks, Xp);
            Xp += r.Xp; int l1 = ranks.Count == 0 ? 0 : BQ.Core.Ranks.Level(ranks, Xp);
            int rc = 0; if (Tables != null) for (int q = l0 + 1; q <= l1 && q < Tables.ranks.Count; q++) rc += Tables.ranks[q].coins;
            Coins += r.Coins + rc;
            string mid = string.IsNullOrEmpty(missionId) ? "main" : missionId.Split('@')[0];   // a variant counts as its base mission
            string key = string.IsNullOrEmpty(mapId) ? null : mid == "main" ? mapId : mapId + ":" + mid;
            if (key != null && !IsDone(key)) PlayerPrefs.SetString(KDone, string.Join(",", PlayerPrefs.GetString(KDone, "").Split(',').Where(s => s != "").Append(key)));
            PlayerPrefs.Save();
            return new Award
            {
                XpGained = r.Xp, LevelFrom = l0, LevelTo = l1, RankCoins = rc,
                NewRank = l1 > l0 ? ranks[l1].Name : null, Reward = l1 > l0 ? string.Join("; ", ranks.Skip(l0 + 1).Take(l1 - l0).Select(x => x.Reward).Where(x => !string.IsNullOrEmpty(x))) : null
            };
        }
    }
}
