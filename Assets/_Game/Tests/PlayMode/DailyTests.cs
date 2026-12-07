// T9.3 — the daily state over the Core rules: the streak (once a day, day 2 the next day, back to day 1 after a gap, the
// comeback bonus), the tasks (a win's kills count, claimed once), the mission of the day (+300 once), the crate (3 h after
// the first win, then opened for 150–400). The player's own PlayerPrefs keys are saved and put back.
using System;
using System.Collections.Generic;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BQ.Tests
{
    public class DailyTests
    {
        DateTime now;

        [SetUp] public void Save()
        {
            PrefsGuard.Save();
            foreach (var k in new[] { "bq.coins", "bq.xp", "bq.done", "bq.dy.day", "bq.dy.got", "bq.dy.streak", "bq.dy.mis", "bq.dy.crate", "bq.dy.crateSeen" }) PlayerPrefs.DeleteKey(k);
            foreach (var t in BQ.Core.Daily.Tasks) { PlayerPrefs.DeleteKey("bq.dy.p." + t.Id); PlayerPrefs.DeleteKey("bq.dy.c." + t.Id); }
            now = new DateTime(2026, 12, 7, 10, 0, 0); DailyProfile.Now = () => now;
        }

        [TearDown] public void Restore() { PrefsGuard.Restore(); DailyProfile.Now = () => DateTime.Now; }

        [Test]
        public void Streak_Tasks_MissionOfTheDay_Crate()
        {
            // the streak
            Assert.IsTrue(DailyProfile.Streak.Can); Assert.AreEqual(1, DailyProfile.Streak.Day);
            Assert.AreEqual(100, DailyProfile.ClaimStreak()); Assert.AreEqual(0, DailyProfile.ClaimStreak(), "once a day"); Assert.AreEqual(100, Profile.Coins);
            now = now.AddDays(1); Assert.AreEqual(2, DailyProfile.Streak.Day); Assert.AreEqual(150, DailyProfile.ClaimStreak());
            now = now.AddDays(4); var s = DailyProfile.Streak; Assert.AreEqual(1, s.Day, "the gap resets"); Assert.AreEqual(100 + 300, BQ.Core.Daily.StreakCoins(s), "the comeback bonus");

            // the tasks (fewer than 3 maps done: win1, kill30, day1) and the mission of the day
            var pool = new List<(string, string)> { ("fuzuli", "main"), ("shusha", "main"), ("fuzuli", "qrad") };
            CollectionAssert.AreEqual(new[] { "win1", "kill30", "day1" }, DailyProfile.Tasks);
            var today = DailyProfile.Mission(pool); Assert.AreEqual(("fuzuli", "main"), today.Value, "the first not done yet");
            int coins0 = Profile.Coins;
            int bonus = DailyProfile.OnWin(new Hud.MissionResult { Kills = 18, Heads = 3 }, "fuzuli", "main", "normal", 0, pool);
            Assert.AreEqual(300, bonus); Assert.AreEqual(coins0 + 300, Profile.Coins); Assert.IsTrue(DailyProfile.MissionDoneToday);
            Assert.IsTrue(DailyProfile.CanClaim("win1")); Assert.IsTrue(DailyProfile.CanClaim("day1")); Assert.IsFalse(DailyProfile.CanClaim("kill30")); Assert.AreEqual(18, DailyProfile.Progress("kill30"));
            Assert.AreEqual(150, DailyProfile.Claim("win1")); Assert.AreEqual(0, DailyProfile.Claim("win1"), "claimed once");
            Assert.AreEqual(0, DailyProfile.OnWin(new Hud.MissionResult { Kills = 15 }, "fuzuli", "main", "normal", 0, pool), "the day's bonus once");
            Assert.AreEqual(30, DailyProfile.Progress("kill30"), "capped at N"); Assert.IsTrue(DailyProfile.CanClaim("kill30"));

            // the crate: 3 h after the first win
            Assert.IsTrue(DailyProfile.HasCrate); Assert.AreEqual(0, DailyProfile.OpenCrate(), "not yet");
            Assert.That(DailyProfile.CrateLeft.TotalHours, Is.InRange(2.99, 3.01));
            now = now.AddHours(3).AddMinutes(1); int c = DailyProfile.OpenCrate(); Assert.That(c, Is.InRange(150, 400)); Assert.IsFalse(DailyProfile.HasCrate);

            // a new day clears the tasks
            now = now.AddDays(1); var t2 = DailyProfile.Tasks; Assert.AreEqual(0, DailyProfile.Progress("kill30")); Assert.IsFalse(DailyProfile.Claimed("win1"));
        }
    }
}
