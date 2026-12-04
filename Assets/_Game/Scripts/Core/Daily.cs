// Daily system rules — 1:1 port of the old game (data/export/formulas/daily.js, 2.9.11+):
//   day key     "YYYY-MM-DD" in local time (__dyDay), day number = days since 1970-01-01 (__dyNum)
//   hash        FNV-1a over UTF-16 code units (__dyHash; NOT UTF-8 like the radio key)
//   tasks       fewer than 3 maps done: win1, kill30, day1; else h = hash(day+"t"):
//               ids = [A[h%2], "day1"], A = [win1, kill30]; r = B[(h>>>3) % |B|] pushed; if h%3==0, ids[1] =
//               B[(h>>>7)%|B|] (or the next one if that equals r). B = task list without the first three.
//   mission     fewer than 2 maps done: first pool entry not done yet (else pool[0]); else pool[hash(day+"m") % |pool|]
//   pool        campaign maps in order (incl. listed endless regions), their missions except "endless" and vehicle-owned
//               ones, only unlocked; then every xt and at mission except "endless"
//   streak      claimed today -> can't; gap 1 day -> day = streak%7 + 1, else day 1; reward __dyREW[day-1];
//               3+ days away (and had claimed before) -> +300 "comeback" coins
//   crate       after a win if no crate: ready in 3 h (first time) / 4 h; open = 150 + 50·random(0..5) coins
//   mission of the day win: +300 coins
using System;
using System.Collections.Generic;
using System.Linq;

namespace BQ.Core
{
    public sealed class DailyTaskDef
    {
        public string Id; public int N; public int Coins;
        public DailyTaskDef(string id, int n, int coins) { Id = id; N = n; Coins = coins; }
    }

    /// <summary>What a won mission reports to the daily tasks (old __dyWin `w`).</summary>
    public struct DailyWin
    {
        public int Kills, Heads, Silent;
        public string Map, Diff;
        public bool Coop, Daily;
    }

    public struct StreakState
    {
        public bool Can; public int Day; public int Gap;    // Gap 99 = never claimed; 0 when Can is false
    }

    public static class Daily
    {
        public static readonly int[] StreakRewards = { 100, 150, 200, 250, 300, 400, 1000 };
        public const int DailyMissionCoins = 300, ComebackCoins = 300;

        /// <summary>__dyT, in the old order (the order matters for task picking).</summary>
        public static readonly DailyTaskDef[] Tasks =
        {
            new DailyTaskDef("win1", 1, 150), new DailyTaskDef("kill30", 30, 200), new DailyTaskDef("day1", 1, 200),
            new DailyTaskDef("win3", 3, 350), new DailyTaskDef("kill60", 60, 350), new DailyTaskDef("head8", 8, 250),
            new DailyTaskDef("silent5", 5, 250), new DailyTaskDef("at1", 1, 300), new DailyTaskDef("xt1", 1, 300),
            new DailyTaskDef("hard1", 1, 400), new DailyTaskDef("coop1", 1, 300),
        };

        public static DailyTaskDef Task(string id) => Array.Find(Tasks, t => t.Id == id);

        /// <summary>Progress a won mission adds to a task (q.f(w)).</summary>
        public static int TaskProgress(string id, DailyWin w)
        {
            switch (id)
            {
                case "win1": case "win3": return 1;
                case "kill30": case "kill60": return w.Kills;
                case "day1": return w.Daily ? 1 : 0;
                case "head8": return w.Heads;
                case "silent5": return w.Silent;
                case "at1": return w.Map == "at" ? 1 : 0;
                case "xt1": return w.Map == "xt" ? 1 : 0;
                case "hard1": return w.Diff == "hard" ? 1 : 0;
                case "coop1": return w.Coop ? 1 : 0;
            }
            return 0;
        }

        public static string DayKey(DateTime local) => local.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        public static int DayNumber(string day)
        {
            var p = day.Split('-');
            var d = new DateTime(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]), 0, 0, 0, DateTimeKind.Unspecified);
            return (int)(d - new DateTime(1970, 1, 1)).TotalDays;
        }

        /// <summary>__dyHash: FNV-1a 32 over UTF-16 code units.</summary>
        public static uint Hash(string s)
        {
            uint h = 2166136261;
            foreach (char c in s) h = unchecked((h ^ c) * 16777619u);
            return h;
        }

        /// <summary>__dyTasks: today's three task ids. mapsDone = number of truthy keys in bq_done.</summary>
        public static List<string> PickTasks(string day, int mapsDone)
        {
            if (mapsDone < 3) return new List<string> { "win1", "kill30", "day1" };
            uint h = Hash(day + "t");
            var A = new[] { "win1", "kill30" };
            var B = Tasks.Skip(3).Select(q => q.Id).ToArray();
            var ids = new List<string> { A[h % 2], "day1" };
            string r = B[(h >> 3) % (uint)B.Length];
            ids.Add(r);
            if (h % 3 == 0)
            {
                string c = B[(h >> 7) % (uint)B.Length];
                ids[1] = c == r ? B[((h >> 7) + 1) % (uint)B.Length] : c;
            }
            return ids;
        }

        /// <summary>__dyMission: today's mission from the pool. `isDone(map, mid)` reads bq_done ("map" for main, "map:mid").</summary>
        public static (string map, string mid)? PickMission(string day, IReadOnlyList<(string map, string mid)> pool, int mapsDone,
            Func<string, bool> doneKey)
        {
            if (pool == null || pool.Count == 0) return null;
            if (mapsDone < 2)
            {
                foreach (var e in pool) if (!doneKey(e.mid == "main" ? e.map : e.map + ":" + e.mid)) return e;
                return pool[0];
            }
            return pool[(int)(Hash(day + "m") % (uint)pool.Count)];
        }

        /// <summary>__dyStreakState</summary>
        public static StreakState Streak(string got, string today, int streak)
        {
            if (got == today) return new StreakState { Can = false, Day = streak, Gap = 0 };
            int gap = string.IsNullOrEmpty(got) ? 99 : DayNumber(today) - DayNumber(got);
            return new StreakState { Can = true, Day = gap == 1 ? streak % 7 + 1 : 1, Gap = gap };
        }

        /// <summary>Coins for claiming the streak (reward + comeback bonus).</summary>
        public static int StreakCoins(StreakState s) =>
            !s.Can ? 0 : StreakRewards[s.Day - 1] + (s.Gap >= 3 && s.Gap < 99 ? ComebackCoins : 0);

        /// <summary>Crate timer after a win (ms): 3 h the first time, 4 h after.</summary>
        public static long CrateDelayMs(bool seenBefore) => (seenBefore ? 4 : 3) * 3_600_000L;

        /// <summary>Crate coins for a random index 0..5 (old: 150 + floor(random·6)·50).</summary>
        public static int CrateCoins(int randomIndex0to5) => 150 + Math.Max(0, Math.Min(5, randomIndex0to5)) * 50;
    }
}
