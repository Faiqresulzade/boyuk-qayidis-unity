// "Your name on the wall" (2.9.12) — 1:1 port of the old rules (data/export/formulas/walls.js). The week key is part of
// the shared Firebase path (old and new players write to the same week), so it must match the old game exactly.
//   __wlWeek(t)  ISO-8601 week of the LOCAL calendar date of t: "YYYY-Www"
//   __wlClean(s) keep [A-Za-z0-9ƏəÖöÜüİıIiŞşÇçĞğ _.-], collapse white space, trim, first 14 UTF-16 units; at least 2;
//                bad-word check (__wlBad, case-insensitive) on the "flat" form (JS-lowercased, only a-z ə ö ü ı ş ç ğ 0-9,
//                0→o 1→i 3→e 4→a 5→s) and on the lowercased name
//   __wlCan()    7-day streak claimed in the current ISO week and the name not set yet this week
using System;
using System.Text;
using System.Text.RegularExpressions;

namespace BQ.Core
{
    public static class Walls
    {
        public const int MaxLen = 14, MinLen = 2;

        /// <summary>ISO week key of a local calendar date (old __wlWeek, which reads getFullYear/Month/Date in local time).</summary>
        public static string WeekKey(int year, int month, int day)
        {
            var u = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc);
            int dn = ((int)u.DayOfWeek + 6) % 7;                    // Monday = 0
            u = u.AddDays(-dn + 3);                                  // Thursday of this week
            int y = u.Year;
            var f = new DateTime(y, 1, 4, 0, 0, 0, DateTimeKind.Utc);
            double w = 1 + Js.Round(((u - f).TotalDays - 3 + ((int)f.DayOfWeek + 6) % 7) / 7);
            return y + "-W" + ((int)w).ToString("00");
        }

        public static string WeekKey(DateTime local) => WeekKey(local.Year, local.Month, local.Day);

        static bool Allowed(char c) =>
            (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == ' ' || c == '_' || c == '.' || c == '-' ||
            "ƏəÖöÜüİıŞşÇçĞğ".IndexOf(c) >= 0;

        static bool FlatAllowed(char c) => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || "əöüışçğ".IndexOf(c) >= 0;

        /// <summary>The old bad-word pattern (data/export/vectors/walls.json "bad"), compiled once by the caller.</summary>
        public static Regex BadWords(string source) => new Regex(source, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public enum CleanError { None, TooShort, NotAllowed }

        /// <summary>__wlClean: (name, error).</summary>
        public static (string name, CleanError err) Clean(string s, Regex bad)
        {
            var sb = new StringBuilder();
            foreach (char c in s ?? "") if (Allowed(c)) sb.Append(c);
            // collapse runs of JS white space (only ' ' can be left after the filter) and trim
            var t = Regex.Replace(sb.ToString(), " +", " ");
            t = Js.Trim(t);
            if (t.Length > MaxLen) t = t.Substring(0, MaxLen);
            if (t.Length < MinLen) return (null, CleanError.TooShort);
            string lower = Js.ToLower(t);
            var flat = new StringBuilder();
            foreach (char c in lower)
            {
                if (!FlatAllowed(c)) continue;
                flat.Append(c == '0' ? 'o' : c == '1' ? 'i' : c == '3' ? 'e' : c == '4' ? 'a' : c == '5' ? 's' : c);
            }
            if (bad != null && (bad.IsMatch(flat.ToString()) || bad.IsMatch(lower))) return (null, CleanError.NotAllowed);
            return (t, CleanError.None);
        }

        /// <summary>__wlCan: the 7-day streak was claimed (got) in the current ISO week and no name was set this week.</summary>
        public static bool CanWrite(int streak, string got, string weekSet, DateTime nowLocal)
        {
            if (streak < 7 || string.IsNullOrEmpty(got)) return false;
            var p = got.Split('-');
            string gotWeek = WeekKey(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]));
            string now = WeekKey(nowLocal);
            return now == gotWeek && weekSet != now;
        }
    }
}
