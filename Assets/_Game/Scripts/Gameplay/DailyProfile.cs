// T9.3 — the daily system's state (PlayerPrefs for now, beside Profile) over the Core rules (BQ.Core.Daily, a 1:1 port with its
// 120-day parity test): the streak (claimed once a day, day N of 7, +300 after 3+ days away), today's three tasks (progress from
// won missions, claimed for their coins), the mission of the day (+300 once), and the crate that starts after a win (3 h the
// first time, 4 h after; 150–400 coins). The menu's panel (GameFlow) shows and claims them; the win screen reports the win.
using System;
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using UnityEngine;

namespace BQ.Gameplay
{
    public static class DailyProfile
    {
        const string KDay = "bq.dy.day", KGot = "bq.dy.got", KStreak = "bq.dy.streak", KMis = "bq.dy.mis", KCrate = "bq.dy.crate", KCrateSeen = "bq.dy.crateSeen";
        static string KProg(string id) => "bq.dy.p." + id;
        static string KClaim(string id) => "bq.dy.c." + id;

        /// <summary>The mission pool of the day (set by the menu from the catalog: the maps in order, their playable missions but endless).</summary>
        public static List<(string map, string mid)> Pool;

        /// <summary>The clock (tests set it).</summary>
        public static Func<DateTime> Now = () => DateTime.Now;
        public static string Today => Daily.DayKey(Now());

        /// <summary>A new day clears the tasks' progress and claims.</summary>
        public static void EnsureDay()
        {
            if (PlayerPrefs.GetString(KDay, "") == Today) return;
            foreach (var t in Daily.Tasks) { PlayerPrefs.DeleteKey(KProg(t.Id)); PlayerPrefs.DeleteKey(KClaim(t.Id)); }
            PlayerPrefs.SetString(KDay, Today); PlayerPrefs.Save();
        }

        public static List<string> Tasks { get { EnsureDay(); return Daily.PickTasks(Today, Profile.MapsDone); } }
        public static int Progress(string id) => Math.Min(Daily.Task(id).N, PlayerPrefs.GetInt(KProg(id), 0));
        public static bool Claimed(string id) => PlayerPrefs.GetInt(KClaim(id), 0) == 1;
        public static bool CanClaim(string id) => !Claimed(id) && Progress(id) >= Daily.Task(id).N;

        public static int Claim(string id)
        {
            if (!CanClaim(id)) return 0;
            int c = Daily.Task(id).Coins; PlayerPrefs.SetInt(KClaim(id), 1); Profile.AddCoins(c); PlayerPrefs.Save(); return c;
        }

        public static StreakState Streak => Daily.Streak(PlayerPrefs.GetString(KGot, ""), Today, PlayerPrefs.GetInt(KStreak, 0));

        public static int ClaimStreak()
        {
            var s = Streak; if (!s.Can) return 0;
            int c = Daily.StreakCoins(s); PlayerPrefs.SetString(KGot, Today); PlayerPrefs.SetInt(KStreak, s.Day); Profile.AddCoins(c); PlayerPrefs.Save(); return c;
        }

        /// <summary>Today's mission from the pool (map, mission id), as the old __dyMission.</summary>
        public static (string map, string mid)? Mission(IReadOnlyList<(string map, string mid)> pool) =>
            Daily.PickMission(Today, pool, Profile.MapsDone, Profile.IsDone);

        public static bool MissionDoneToday => PlayerPrefs.GetString(KMis, "") == Today;

        // ---- the crate (unix ms as a string)
        static long Ms(DateTime t) => (long)(t.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        public static long CrateReadyAt => long.TryParse(PlayerPrefs.GetString(KCrate, ""), out var v) ? v : 0;
        public static bool HasCrate => CrateReadyAt > 0;
        public static TimeSpan CrateLeft => TimeSpan.FromMilliseconds(Math.Max(0, CrateReadyAt - Ms(Now())));
        public static int OpenCrate()
        {
            if (!HasCrate || CrateLeft > TimeSpan.Zero) return 0;
            int c = Daily.CrateCoins(UnityEngine.Random.Range(0, 6)); PlayerPrefs.DeleteKey(KCrate); Profile.AddCoins(c); PlayerPrefs.Save(); return c;
        }

        /// <summary>A won mission: the tasks' progress, the mission of the day (+300 once), a crate if none is waiting. Returns the bonus coins.</summary>
        public static int OnWin(Hud.MissionResult r, string map, string mid, string diff, int silent, IReadOnlyList<(string map, string mid)> pool)
        {
            EnsureDay();
            var today = pool != null ? Mission(pool) : null;
            bool daily = today != null && today.Value.map == map && today.Value.mid == (mid ?? "main");
            var w = new DailyWin { Kills = r.Kills, Heads = r.Heads, Silent = silent, Map = map, Diff = diff ?? "normal", Daily = daily };
            foreach (var id in Daily.PickTasks(Today, Profile.MapsDone))
                PlayerPrefs.SetInt(KProg(id), Math.Min(Daily.Task(id).N, PlayerPrefs.GetInt(KProg(id), 0) + Daily.TaskProgress(id, w)));
            int bonus = 0;
            if (daily && !MissionDoneToday) { bonus = Daily.DailyMissionCoins; Profile.AddCoins(bonus); PlayerPrefs.SetString(KMis, Today); }
            if (!HasCrate) { bool seen = PlayerPrefs.GetInt(KCrateSeen, 0) == 1; PlayerPrefs.SetString(KCrate, (Ms(Now()) + Daily.CrateDelayMs(seen)).ToString()); PlayerPrefs.SetInt(KCrateSeen, 1); }
            PlayerPrefs.Save();
            return bonus;
        }

        /// <summary>The tasks' names (the old __dyT texts).</summary>
        public static string TaskName(string id)
        {
            switch (id)
            {
                case "win1": return "1 missiya qazan"; case "win3": return "3 missiya qazan";
                case "kill30": return "30 düşmən zərərsizləşdir"; case "kill60": return "60 düşmən zərərsizləşdir";
                case "day1": return "Günün missiyasını keç"; case "head8": return "8 başdan atış";
                case "silent5": return "5 anbarı aşkar olunmadan partlat"; case "at1": return "1 antiterror missiyası";
                case "xt1": return "1 xüsusi tapşırıq"; case "hard1": return "Çətin səviyyədə qələbə"; case "coop1": return "Birgə missiya qazan";
            }
            return id;
        }
    }
}
