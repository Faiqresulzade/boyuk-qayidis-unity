// Kill streaks, air strike, kill cam, revive, ad limits, gift codes, invites — old rules (formulas/streaks.js, revive.js,
// ads.js, referral.js) and constants checked against the exported tables.
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class SupportTests
    {
        [Test]
        public void KillStreak_5_10_15_AndDeathResets()
        {
            var k = new KillStreak(); k.Reset(0);
            var got = Enumerable.Range(0, 16).Select(_ => k.OnKill(0, false)).ToList();
            Assert.AreEqual(StreakReward.Uav, got[4]);
            Assert.AreEqual(StreakReward.AirStrike, got[9]);
            Assert.AreEqual(StreakReward.Artillery, got[14]);
            Assert.AreEqual(3, got.Count(r => r != StreakReward.None));
            Assert.AreEqual(20f, k.UavLeft);
            Assert.AreEqual(StreakReward.None, k.OnKill(1, false));   // died -> count restarts at 1
            Assert.AreEqual(1, k.Count);
            Assert.AreEqual(16, k.Best);
            k.Tick(5, true, false); Assert.AreEqual(15f, k.UavLeft, 1e-4);
            k.Tick(5, false, false); Assert.AreEqual(15f, k.UavLeft, 1e-4);   // paused outside play
            Assert.AreEqual(StreakReward.None, k.OnKill(1, true));
            Assert.IsTrue(KillStreak.Off(false, true, false, false, false));
        }

        [Test]
        public void AirStrike_AimAndBombs()
        {
            // flat ground at y=0, camera at 2 m looking down 5% -> hits the ground at ~40 m
            double dy = -0.05, dz = -1, L = System.Math.Sqrt(dy * dy + dz * dz);
            var r = AirStrike.Aim(0, 2, 0, 0, dy / L, dz / L, (x, z) => 0, false, 1, out var s);
            Assert.AreEqual(AirStrikeAim.Ok, r);
            Assert.AreEqual(40, s.Distance, 2.01);
            Assert.AreEqual(AirStrikeAim.TooClose, AirStrike.Aim(0, 2, 0, 0, -0.3, -0.95, (x, z) => 0, false, 1, out _));
            Assert.AreEqual(AirStrikeAim.NoTarget, AirStrike.Aim(0, 2, 0, 0, 0.1, -0.99, (x, z) => 0, false, 1, out _));
            Assert.AreEqual(AirStrikeAim.NoneLeft, AirStrike.Aim(0, 2, 0, 0, dy, dz, (x, z) => 0, false, 0, out _));
            var drops = new List<(float x, float z)>(); bool whistle = false;
            for (int i = 0; i < 400 && !s.Done; i++) { drops.AddRange(s.Tick(0.02f, out var w)); whistle |= w; }
            Assert.IsTrue(whistle);
            Assert.AreEqual(5, drops.Count);
            Assert.AreEqual(s.Z - 15f * s.Uz, drops[0].z, 1e-3);      // offsets (i-2)*7.5 along the aim: -15..+15
            Assert.AreEqual(s.Z + 15f * s.Uz, drops[4].z, 1e-3);
            Assert.AreEqual(s.Z, drops[2].z, 1e-3);
        }

        [Test]
        public void KillCam_OnlyLastStageLastEnemy()
        {
            Assert.IsTrue(KillCam.ShouldPlay(false, false, 4, 5, true, 0, 0));
            Assert.IsFalse(KillCam.ShouldPlay(false, false, 3, 5, true, 0, 0));
            Assert.IsFalse(KillCam.ShouldPlay(false, false, 4, 5, true, 1, 0));
            Assert.IsFalse(KillCam.ShouldPlay(false, false, 4, 5, true, 0, 1));
            Assert.IsFalse(KillCam.ShouldPlay(true, false, 4, 5, true, 0, 0));
        }

        [Test]
        public void Revive_Constants()
        {
            Assert.AreEqual(3, Revive.FreeLeft(0)); Assert.AreEqual(0, Revive.FreeLeft(5));
            Assert.AreEqual(60, Revive.BleedSecondsLeft(0)); Assert.AreEqual(0, Revive.BleedSecondsLeft(61));
            Assert.AreEqual(59, Revive.BleedSecondsLeft(0.5f));
            var all = TestData.Json("tables/all_az.json");
            Assert.AreEqual(Revive.SquadBleedOut, (float)all["__RVT"]);
            Assert.AreEqual(Revive.SquadHold, (float)all["__RVH"]);
        }

        [Test]
        public void AdLimits_FromOldTable()
        {
            var ih = ((JObject)TestData.Json("tables/ads_az.json")["IH"]).Properties()
                .ToDictionary(p => p.Name, p => (double)p.Value >= int.MaxValue ? int.MaxValue : (int)(double)p.Value);
            Assert.AreEqual(5, AdRules.Left(ih, "revive", 0));
            Assert.AreEqual(0, AdRules.Left(ih, "double", 1));
            Assert.AreEqual(0, AdRules.Left(ih, "nosuch", 0));
            Assert.IsTrue(AdRules.Offer(true, 1)); Assert.IsFalse(AdRules.Offer(false, 1));
            Assert.IsFalse(AdRules.CanPress(true, true, true));
        }

        [Test]
        public void Gifts_And_Invites()
        {
            Assert.AreEqual("TIKTOK2026", Gifts.Normalize(" tiktok-2026 "));
            Assert.IsNull(Gifts.Normalize("ab"));
            Assert.AreEqual(16, Gifts.Normalize("ABCDEFGHIJKLMNOPQRSTU").Length);
            Assert.AreEqual(5000, Gifts.Coins(99999)); Assert.AreEqual(3, Gifts.Coins(2.5));
            var all = TestData.Json("tables/all_az.json")["__REF"];
            Assert.AreEqual((int)all["K"], Invite.CoinsPerFriend);
            Assert.AreEqual((int)all["MAX"], Invite.MaxFriends);
            Assert.AreEqual((long)all["EVERY"], Invite.CheckEveryMs);
            Assert.AreEqual("abcDEF123", Invite.InviterFromReferrer("utm_source=x&referrer=bq_abcDEF123"));
            Assert.IsNull(Invite.InviterFromReferrer("bq_abc"));          // fewer than 6 characters
            Assert.IsNull(Invite.InviterFromReferrer("utm_source=google-play"));
        }
    }
}
