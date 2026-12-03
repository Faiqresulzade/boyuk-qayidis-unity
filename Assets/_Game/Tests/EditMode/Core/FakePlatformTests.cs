// T2.7: the fake platform behaves like the real one from the game's side (rewarded ads, analytics record, migration once).
using System.Collections.Generic;
using BQ.Kit.Platform;
using NUnit.Framework;

namespace BQ.Tests
{
    public class FakePlatformTests
    {
        [Test]
        public void RewardedAd_SucceedsOrFails_AndIsRecorded()
        {
            var f = new FakePlatform();
            PlatformServices.Install(FakePlatform.Services(f));
            bool? got = null;
            PlatformServices.Current.Ads.ShowRewarded("revive", ok => got = ok);
            Assert.AreEqual(true, got);
            f.AdsSucceed = false;
            PlatformServices.Current.Ads.ShowRewarded("double", ok => got = ok);
            Assert.AreEqual(false, got);
            CollectionAssert.AreEqual(new[] { "revive", "double" }, f.AdsShown);
        }

        [Test]
        public void Analytics_KeepsOldEventNames()
        {
            var f = new FakePlatform();
            f.Event("bq_mission_start", new Dictionary<string, object> { { "map", "shusha" }, { "mid", "main" } });
            Assert.AreEqual("bq_mission_start", f.Events[0].name);
            Assert.AreEqual("shusha", f.Events[0].p["map"]);
        }

        [Test]
        public void Migration_OnlyOnce()
        {
            var f = new FakePlatform { OldSave = new Dictionary<string, string> { { "bq_shop", "{\"c\":1200}" } } };
            Assert.IsTrue(f.TryReadOld(out var keys, out var src));
            Assert.AreEqual("{\"c\":1200}", keys["bq_shop"]);
            f.MarkDone();
            Assert.IsFalse(f.TryReadOld(out _, out _));
        }
    }
}
