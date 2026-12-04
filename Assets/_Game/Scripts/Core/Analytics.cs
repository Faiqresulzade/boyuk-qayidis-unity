// Analytics rules of the old game (formulas/analytics.js + the 2.9.13 funnel code), engine-free:
//   bq_ax  {v,i,s,ad,ld,m,w,l,q,ads,dth} — install time, sessions, active days (last 60), mission results, deaths
//   app open (__axOpen): s++, new local day → ad[day] = 1 and bq_day {days, sess, adays, rank, done};
//     return steps only inside their window: d1 [1,3) d3 [3,7) d7 [7,14) d14 [14,30) d30 [30,45); s2 / s5 on that session
//   first-time steps (__evOnce) → bq_first {step}, flags kept in bq_ev1
//   mission result (__axMission): m++, win → w, quit → q (+ first "quit"), else l; m = 3 → "m3", m = 10 → "m10"
//   user property buckets (__axB): "0", "1", "3-4", "100+" …
//   FPS meter (__evFps): frames 0 < dt < 500 ms; worst 2-second window → fps_min
//   param values (__ev): "|" and "=" removed, at most 60 chars — the event and param names stay identical (GA4 dimensions)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BQ.Core
{
    public interface IAnalyticsSink
    {
        void Event(string name, IList<KeyValuePair<string, object>> param);
        void UserProperty(string key, string value);
    }

    public sealed class AxState
    {
        public int V = 1; public long I; public int S; public SortedDictionary<int, int> Ad = new SortedDictionary<int, int>(); public string Ld = "";
        public int M, W, L, Q, Ads, Dth;

        public static AxState FromJson(JToken j, long installFallbackMs)
        {
            var o = j as JObject;
            if (o == null || o["v"] == null || (double?)o["v"] == 0) return new AxState { I = installFallbackMs };
            var a = new AxState
            {
                V = (int)o["v"], I = (long)(double)o["i"], S = (int?)o["s"] ?? 0, Ld = (string)o["ld"] ?? "",
                M = (int?)o["m"] ?? 0, W = (int?)o["w"] ?? 0, L = (int?)o["l"] ?? 0, Q = (int?)o["q"] ?? 0, Ads = (int?)o["ads"] ?? 0, Dth = (int?)o["dth"] ?? 0
            };
            if (o["ad"] is JObject ad) foreach (var p in ad.Properties()) if (int.TryParse(p.Name, out int d)) a.Ad[d] = (int)p.Value;
            return a;
        }

        public JObject ToJson()
        {
            var ad = new JObject(); foreach (var kv in Ad) ad[kv.Key.ToString(CultureInfo.InvariantCulture)] = kv.Value;
            return new JObject { ["v"] = V, ["i"] = I, ["s"] = S, ["ad"] = ad, ["ld"] = Ld, ["m"] = M, ["w"] = W, ["l"] = L, ["q"] = Q, ["ads"] = Ads, ["dth"] = Dth };
        }
    }

    public sealed class FpsMeter
    {
        public int N; public double Ms, Last, Wm, Min = 999, Scale = 1; public int Wn;
        public FpsMeter(double nowMs) { Last = nowMs; }

        public void Tick(double nowMs)
        {
            double d = nowMs - Last; Last = nowMs;
            if (d > 0 && d < 500)
            {
                Ms += d; N++; Wm += d; Wn++;
                if (Wm >= 2e3) { double f = Wn / (Wm / 1e3); Min = Math.Min(Min, f); Wm = 0; Wn = 0; }
            }
        }

        public int FpsMin => Min < 999 ? Js.RoundInt(Min) : 0;
        public int Fps => Ms > 3e3 ? Js.RoundInt(N / (Ms / 1e3)) : 0;
        public int Secs => Js.RoundInt(Ms / 1e3);
    }

    public static class AnalyticsRules
    {
        public static readonly int[] MapsDoneBuckets = { 0, 1, 3, 5, 10, 15, 20 }, DaysBuckets = { 0, 1, 2, 3, 7, 14, 30 }, SessionBuckets = { 0, 1, 2, 3, 5, 10, 20, 50 },
            MissionBuckets = { 0, 1, 3, 5, 10, 25, 50, 100 }, CoinBuckets = { 0, 500, 1000, 2500, 5000, 10000 };

        /// <summary>__axB</summary>
        public static string Bucket(double n, int[] a)
        {
            for (int i = a.Length - 1; i >= 0; i--)
                if (n >= a[i]) return i == a.Length - 1 ? a[i] + "+" : a[i + 1] - 1 == a[i] ? a[i].ToString(CultureInfo.InvariantCulture) : a[i] + "-" + (a[i + 1] - 1);
            return "0";
        }

        /// <summary>__axDay: local calendar day as yyyymmdd.</summary>
        public static int DayKey(DateTime local) => local.Year * 10000 + local.Month * 100 + local.Day;

        public static int Days(long nowMs, long installMs) => (int)Math.Max(0, Math.Floor((nowMs - installMs) / 864e5));

        /// <summary>How the old bridge cleaned a parameter value (kept so values match the old reports).</summary>
        public static string Clean(object v)
        {
            string s = v is bool b ? (b ? "true" : "false") : v is double d ? (d == Math.Floor(d) && Math.Abs(d) < 1e15 ? ((long)d).ToString(CultureInfo.InvariantCulture) : d.ToString("R", CultureInfo.InvariantCulture)) : Convert.ToString(v, CultureInfo.InvariantCulture);
            s = s.Replace("|", "").Replace("=", "");
            return s.Length > 60 ? s.Substring(0, 60) : s;
        }

        /// <summary>The return step for a day count, or null outside every window.</summary>
        public static string ReturnStep(int days) =>
            days >= 1 && days < 3 ? "d1" : days >= 3 && days < 7 ? "d3" : days >= 7 && days < 14 ? "d7" : days >= 14 && days < 30 ? "d14" : days >= 30 && days < 45 ? "d30" : null;
    }

    /// <summary>The analytics state machine (bq_ax + bq_ev1). The platform layer sends what it emits.</summary>
    public sealed class AnalyticsCore
    {
        public readonly AxState Ax; public readonly HashSet<string> Once;
        readonly IAnalyticsSink _sink;
        bool _opened;

        public AnalyticsCore(AxState ax, IEnumerable<string> onceFlags, IAnalyticsSink sink) { Ax = ax; Once = new HashSet<string>(onceFlags ?? new string[0]); _sink = sink; }

        static List<KeyValuePair<string, object>> P(params object[] kv)
        {
            var o = new List<KeyValuePair<string, object>>();
            for (int i = 0; i < kv.Length; i += 2) if (kv[i + 1] != null) o.Add(new KeyValuePair<string, object>((string)kv[i], kv[i + 1]));
            return o;
        }

        public void Ev(string name, params object[] kv) => _sink?.Event(name, P(kv));

        /// <summary>__evOnce</summary>
        public void EvOnce(string step)
        {
            if (!Once.Add(step)) return;
            Ev("bq_first", "step", step);
        }

        public JObject OnceJson() { var o = new JObject(); foreach (var k in Once) o[k] = 1; return o; }

        /// <summary>The native layer reports the real Play install time; an earlier one replaces ours (__axInst).</summary>
        public void InstallTime(long t, long nowMs, int today, int rank, int mapsDone, int coins)
        {
            if (t > 1e12 && t < Ax.I) Ax.I = t;
            if (!_opened) Open(nowMs, today, rank, mapsDone, coins);
        }

        /// <summary>__axOpen: once per app start.</summary>
        public void Open(long nowMs, int today, int rank, int mapsDone, int coins)
        {
            if (_opened) return; _opened = true;
            Ax.S++;
            string t = today.ToString(CultureInfo.InvariantCulture);
            bool newDay = Ax.Ld != t;
            if (newDay) { Ax.Ad[today] = 1; Ax.Ld = t; if (Ax.Ad.Count > 60) Ax.Ad.Remove(Ax.Ad.Keys.First()); }
            int days = AnalyticsRules.Days(nowMs, Ax.I), ad = Ax.Ad.Count;
            if (newDay) Ev("bq_day", "days", days, "sess", Ax.S, "adays", ad, "rank", rank, "done", mapsDone);
            var step = AnalyticsRules.ReturnStep(days); if (step != null) EvOnce(step);
            if (Ax.S == 2) EvOnce("s2");
            if (Ax.S == 5) EvOnce("s5");
            UserProps(nowMs, rank, mapsDone, coins);
        }

        /// <summary>__axProps (weak / quality / lang are set by the platform layer).</summary>
        public void UserProps(long nowMs, int rank, int mapsDone, int coins)
        {
            if (_sink == null) return;
            _sink.UserProperty("rank", rank.ToString(CultureInfo.InvariantCulture));
            _sink.UserProperty("maps_done", AnalyticsRules.Bucket(mapsDone, AnalyticsRules.MapsDoneBuckets));
            _sink.UserProperty("days_in", AnalyticsRules.Bucket(AnalyticsRules.Days(nowMs, Ax.I), AnalyticsRules.DaysBuckets));
            _sink.UserProperty("sessions", AnalyticsRules.Bucket(Ax.S, AnalyticsRules.SessionBuckets));
            _sink.UserProperty("missions", AnalyticsRules.Bucket(Ax.M, AnalyticsRules.MissionBuckets));
            _sink.UserProperty("coins", AnalyticsRules.Bucket(coins, AnalyticsRules.CoinBuckets));
        }

        /// <summary>__axMission: res = "win" | "quit" | anything else (death, fail).</summary>
        public void Mission(string res)
        {
            Ax.M++;
            if (res == "win") Ax.W++;
            else if (res == "quit") { Ax.Q++; EvOnce("quit"); }
            else Ax.L++;
            if (Ax.M == 3) EvOnce("m3");
            if (Ax.M == 10) EvOnce("m10");
        }

        /// <summary>The death screen counts deaths and marks the first one (__axScreen "s-death").</summary>
        public void DeathScreen() { EvOnce("death"); Ax.Dth++; }
    }
}
