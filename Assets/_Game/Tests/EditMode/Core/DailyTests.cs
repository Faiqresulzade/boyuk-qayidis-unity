// Daily rules vs the old game's own results (tools/export/vectors_daily.js, fake clock, 120 days).
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class DailyTests
    {
        static JToken V => TestData.Json("vectors/daily.json");

        [Test]
        public void Hash_Utf16()
        {
            foreach (var h in (JArray)V["release"]["hash"])
                Assert.AreEqual((uint)(long)h[1], Daily.Hash((string)h[0]), (string)h[0]);
        }

        [Test]
        public void TaskDefs_AndRewards_AsOldGame()
        {
            var defs = (JArray)V["release"]["taskDefs"];
            Assert.AreEqual(defs.Count, Daily.Tasks.Length);
            for (int i = 0; i < defs.Count; i++)
            {
                Assert.AreEqual((string)defs[i]["id"], Daily.Tasks[i].Id);
                Assert.AreEqual((int)defs[i]["n"], Daily.Tasks[i].N);
                Assert.AreEqual((int)defs[i]["c"], Daily.Tasks[i].Coins);
            }
            CollectionAssert.AreEqual(((JArray)V["release"]["rewards"]).Select(x => (int)x).ToArray(), Daily.StreakRewards);
        }

        [Test]
        public void Tasks_120Days()
        {
            foreach (var t in (JArray)V["release"]["tasks"])
                CollectionAssert.AreEqual(((JArray)t["ids"]).Select(x => (string)x).ToList(), Daily.PickTasks((string)t["day"], (int)t["done"]), t.ToString(Newtonsoft.Json.Formatting.None));
        }

        static List<(string, string)> Pool(JToken arr) => ((JArray)arr).Select(e => ((string)e[0], (string)e[1])).ToList();

        [Test]
        public void Mission_120Days_ReleaseAndTesterPools()
        {
            string[] doneOrder = { "murovdag", "mercanli", "talis", "suqovusan", "cebrayil", "hadrut" };
            foreach (var src in new[] { V["release"], V["tester"] })
            {
                foreach (var m in (JArray)src["missions"])
                {
                    int dn = (int)m["done"];
                    var pool = Pool(src["pool_" + dn]);
                    Assert.AreEqual((int)m["pool"], pool.Count);
                    var done = new HashSet<string>(doneOrder.Take(dn));
                    var got = Daily.PickMission((string)m["day"], pool, dn, k => done.Contains(k));
                    Assert.IsTrue(got.HasValue);
                    Assert.AreEqual((string)m["m"], got.Value.map, m.ToString(Newtonsoft.Json.Formatting.None));
                    Assert.AreEqual((string)m["k"], got.Value.mid, m.ToString(Newtonsoft.Json.Formatting.None));
                }
            }
        }

        [Test]
        public void Streak_Cases()
        {
            foreach (var c in (JArray)V["release"]["streak"])
            {
                var s = Daily.Streak((string)c["got"], (string)c["today"], (int)c["streak"]);
                var r = c["r"];
                string where = c.ToString(Newtonsoft.Json.Formatting.None);
                Assert.AreEqual((bool)r["can"], s.Can, where);
                Assert.AreEqual((int)r["day"], s.Day, where);
                if (r["gap"] != null) Assert.AreEqual((int)r["gap"], s.Gap, where);
            }
        }

        [Test]
        public void Coins()
        {
            Assert.AreEqual(1000, Daily.StreakCoins(new StreakState { Can = true, Day = 7, Gap = 1 }));
            Assert.AreEqual(100 + 300, Daily.StreakCoins(new StreakState { Can = true, Day = 1, Gap = 4 }));
            Assert.AreEqual(100, Daily.StreakCoins(new StreakState { Can = true, Day = 1, Gap = 99 }));
            Assert.AreEqual(150, Daily.CrateCoins(0));
            Assert.AreEqual(400, Daily.CrateCoins(5));
            Assert.AreEqual(3 * 3600000L, Daily.CrateDelayMs(false));
        }
    }
}
