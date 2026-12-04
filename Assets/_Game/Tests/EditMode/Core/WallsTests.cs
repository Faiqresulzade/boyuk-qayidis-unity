// Wall rules vs the old game (tools/export/vectors_walls.js): 6 years of ISO week keys, 121 names incl. the bad-word filter.
using System;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class WallsTests
    {
        static JToken V => TestData.Json("vectors/walls.json");

        [Test]
        public void WeekKeys_SixYears()
        {
            foreach (var w in (JArray)V["weeks"])
            {
                var p = ((string)w[0]).Split('-');
                Assert.AreEqual((string)w[1], Walls.WeekKey(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2])), (string)w[0]);
            }
        }

        [Test]
        public void Names()
        {
            Assert.AreEqual("i", (string)V["bad"]["flags"]);
            var bad = Walls.BadWords((string)V["bad"]["source"]);
            int rejected = 0;
            foreach (var c in (JArray)V["clean"])
            {
                var (name, err) = Walls.Clean((string)c[0], bad);
                var e = c[1];
                string where = c.ToString(Newtonsoft.Json.Formatting.None);
                if (e["ok"] != null) { Assert.AreEqual(Walls.CleanError.None, err, where); Assert.AreEqual((string)e["ok"], name, where); }
                else
                {
                    bool tooShort = ((string)e["err"]).Contains("2");
                    Assert.AreEqual(tooShort ? Walls.CleanError.TooShort : Walls.CleanError.NotAllowed, err, where);
                    if (!tooShort) rejected++;
                }
            }
            Assert.Greater(rejected, 10, "bad-word path must be exercised");
        }

        [Test]
        public void CanWrite()
        {
            var now = new DateTime(2026, 12, 4, 15, 0, 0);                // Friday, 2026-W49
            Assert.IsTrue(Walls.CanWrite(7, "2026-11-30", "", now));      // Monday same week
            Assert.IsFalse(Walls.CanWrite(7, "2026-11-29", "", now));     // Sunday = previous ISO week
            Assert.IsFalse(Walls.CanWrite(6, "2026-12-04", "", now));
            Assert.IsFalse(Walls.CanWrite(7, "2026-12-04", "2026-W49", now));
        }
    }
}
