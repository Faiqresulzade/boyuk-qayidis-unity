// The tests win missions, bank coins and claim daily rewards — in the editor's own PlayerPrefs, the developer's profile. A test
// that may write them snapshots the profile's keys first and puts them back after (missing keys stay missing).
using System.Collections.Generic;
using UnityEngine;

namespace BQ.Tests
{
    public static class PrefsGuard
    {
        static readonly string[] Ints = { "bq.coins", "bq.xp", "bq.dy.streak", "bq.dy.crateSeen" };
        static readonly string[] Strs = { "bq.done", "bq.dy.day", "bq.dy.got", "bq.dy.mis", "bq.dy.crate" };
        static readonly Dictionary<string, object> snap = new Dictionary<string, object>();

        static IEnumerable<string> TaskKeys() { foreach (var t in BQ.Core.Daily.Tasks) { yield return "bq.dy.p." + t.Id; yield return "bq.dy.c." + t.Id; } }

        public static void Save()
        {
            snap.Clear();
            foreach (var k in Ints) if (PlayerPrefs.HasKey(k)) snap[k] = PlayerPrefs.GetInt(k);
            foreach (var k in TaskKeys()) if (PlayerPrefs.HasKey(k)) snap[k] = PlayerPrefs.GetInt(k);
            foreach (var k in Strs) if (PlayerPrefs.HasKey(k)) snap[k] = PlayerPrefs.GetString(k);
        }

        public static void Restore()
        {
            foreach (var k in Ints) PlayerPrefs.DeleteKey(k);
            foreach (var k in Strs) PlayerPrefs.DeleteKey(k);
            foreach (var k in TaskKeys()) PlayerPrefs.DeleteKey(k);
            foreach (var kv in snap) { if (kv.Value is int i) PlayerPrefs.SetInt(kv.Key, i); else PlayerPrefs.SetString(kv.Key, (string)kv.Value); }
            PlayerPrefs.Save();
        }
    }
}
