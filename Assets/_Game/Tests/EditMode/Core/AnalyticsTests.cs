// Analytics rules (bq_ax / bq_ev1 / funnel steps / buckets / FPS meter) — cases written from the old game's source
// (data/export/formulas/analytics.js, the __axOpen block) and its saved bq_ax (save/localStorage_after.json).
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class AnalyticsTests
    {
        sealed class Sink : IAnalyticsSink
        {
            public readonly List<string> Ev = new List<string>(); public readonly Dictionary<string, string> Up = new Dictionary<string, string>();
            public void Event(string name, IList<KeyValuePair<string, object>> p) => Ev.Add(name + string.Concat(p.Select(kv => "|" + kv.Key + "=" + AnalyticsRules.Clean(kv.Value))));
            public void UserProperty(string k, string v) => Up[k] = v;
        }

        [Test]
        public void Buckets_AsOldGame()
        {
            var a = AnalyticsRules.MissionBuckets;   // 0,1,3,5,10,25,50,100
            Assert.AreEqual("0", AnalyticsRules.Bucket(0, a)); Assert.AreEqual("1-2", AnalyticsRules.Bucket(2, a)); Assert.AreEqual("3-4", AnalyticsRules.Bucket(3, a));
            Assert.AreEqual("10-24", AnalyticsRules.Bucket(24, a)); Assert.AreEqual("100+", AnalyticsRules.Bucket(500, a)); Assert.AreEqual("0", AnalyticsRules.Bucket(-1, a));
            var d = AnalyticsRules.DaysBuckets;      // 0,1,2,3,7,14,30
            Assert.AreEqual("0", AnalyticsRules.Bucket(0, d)); Assert.AreEqual("1", AnalyticsRules.Bucket(1, d)); Assert.AreEqual("3-6", AnalyticsRules.Bucket(6, d)); Assert.AreEqual("30+", AnalyticsRules.Bucket(30, d));
            Assert.AreEqual("500-999", AnalyticsRules.Bucket(999, AnalyticsRules.CoinBuckets));
        }

        [Test]
        public void ReturnSteps_OnlyInsideWindows()
        {
            var exp = new Dictionary<int, string> { { 0, null }, { 1, "d1" }, { 2, "d1" }, { 3, "d3" }, { 6, "d3" }, { 7, "d7" }, { 13, "d7" }, { 14, "d14" }, { 29, "d14" }, { 30, "d30" }, { 44, "d30" }, { 45, null }, { 400, null } };
            foreach (var kv in exp) Assert.AreEqual(kv.Value, AnalyticsRules.ReturnStep(kv.Key), "days=" + kv.Key);
        }

        [Test]
        public void SavedState_RoundTrips()
        {
            var raw = (string)TestData.Json("save/localStorage_after.json")["bq_ax"];
            var a = AxState.FromJson(JToken.Parse(raw), 0);
            Assert.AreEqual(1, a.S); Assert.AreEqual(5, a.M); Assert.AreEqual(5, a.Q); Assert.AreEqual("20261203", a.Ld); Assert.AreEqual(1, a.Ad[20261203]);
            Assert.IsTrue(JToken.DeepEquals(JToken.Parse(raw), a.ToJson()), a.ToJson().ToString());
            Assert.AreEqual(1234L, AxState.FromJson(null, 1234).I);
        }

        [Test]
        public void Open_DayEvent_ReturnStep_Sessions()
        {
            const long day = 86400000L, t0 = 1796326328073L;
            var sink = new Sink(); var ax = new AxState { I = t0, S = 1, Ld = "20261203" }; ax.Ad[20261203] = 1;
            var c = new AnalyticsCore(ax, new[] { "open" }, sink);
            c.Open(t0 + 2 * day + 5, 20261205, 3, 4, 750);
            CollectionAssert.AreEqual(new[] { "bq_day|days=2|sess=2|adays=2|rank=3|done=4", "bq_first|step=d1", "bq_first|step=s2" }, sink.Ev);
            Assert.AreEqual("3-4", sink.Up["maps_done"]); Assert.AreEqual("2", sink.Up["days_in"]); Assert.AreEqual("2", sink.Up["sessions"]); Assert.AreEqual("500-999", sink.Up["coins"]);
            c.Open(t0 + 3 * day, 20261206, 3, 4, 750);   // once per app start
            Assert.AreEqual(3, sink.Ev.Count);
            var c2 = new AnalyticsCore(ax, c.Once, sink = new Sink());
            c2.Open(t0 + 2 * day + 9, 20261205, 3, 4, 750);   // same day again: no bq_day, d1 already sent
            Assert.IsEmpty(sink.Ev); Assert.AreEqual(3, ax.S);
        }

        [Test]
        public void ActiveDays_KeepLast60()
        {
            var ax = new AxState { I = 0 };
            for (int i = 0; i < 70; i++) { var c = new AnalyticsCore(ax, null, null); c.Open(0, 20260000 + i, 0, 0, 0); }
            Assert.AreEqual(60, ax.Ad.Count); Assert.AreEqual(20260010, ax.Ad.Keys.First()); Assert.AreEqual(70, ax.S);
        }

        [Test]
        public void Mission_Counters_AndMilestones()
        {
            var sink = new Sink(); var c = new AnalyticsCore(new AxState(), null, sink);
            foreach (var r in new[] { "win", "quit", "death", "quit", "win", "fail", "win", "win", "win", "win" }) c.Mission(r);
            Assert.AreEqual(10, c.Ax.M); Assert.AreEqual(6, c.Ax.W); Assert.AreEqual(2, c.Ax.Q); Assert.AreEqual(2, c.Ax.L);
            CollectionAssert.AreEqual(new[] { "bq_first|step=quit", "bq_first|step=m3", "bq_first|step=m10" }, sink.Ev);
            c.DeathScreen(); c.DeathScreen();
            Assert.AreEqual(2, c.Ax.Dth); Assert.AreEqual("bq_first|step=death", sink.Ev.Last()); Assert.AreEqual(4, sink.Ev.Count);
        }

        [Test]
        public void FpsMeter_AsOldGame()
        {
            var f = new FpsMeter(0); double t = 0;
            for (int i = 0; i < 120; i++) f.Tick(t += 1000.0 / 60);   // 2 s at 60 fps
            f.Tick(t += 600);                                        // a 600 ms stall is ignored
            for (int i = 0; i < 60; i++) f.Tick(t += 1000.0 / 30);   // 2 s at 30 fps
            Assert.AreEqual(180, f.N); Assert.AreEqual(30, f.FpsMin); Assert.AreEqual(45, f.Fps); Assert.AreEqual(4, f.Secs);
            Assert.AreEqual(0, new FpsMeter(0).Fps); Assert.AreEqual(0, new FpsMeter(0).FpsMin);
        }

        [Test]
        public void Clean_AsOldBridge()
        {
            Assert.AreEqual("ab", AnalyticsRules.Clean("a|=b")); Assert.AreEqual(60, AnalyticsRules.Clean(new string('x', 99)).Length);
            Assert.AreEqual("0.5", AnalyticsRules.Clean(0.5)); Assert.AreEqual("3", AnalyticsRules.Clean(3.0)); Assert.AreEqual("true", AnalyticsRules.Clean(true));
        }
    }
}
