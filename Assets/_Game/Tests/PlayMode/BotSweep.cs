// T6.10 — the bot sweep (the old qa/sweep.js): every map of the catalog, every mission the brief offers (the main one, its night /
// sniper variants, the side missions — not the endless defence, which has no end; EndlessTests has it), played to the win in one
// run by the mission driver (MissionFlow.Play: invulnerable, each stage finished by what it asks). A mission that fails does not
// stop the sweep: the table at the end lists each one with its time, and the test fails if any did.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BQ.Data;
using BQ.Gameplay;
using NUnit.Framework;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class BotSweep
    {
        [SetUp] public void Keep() => PrefsGuard.Save();
        [TearDown] public void Reset() { GameFlow.MissionId = null; PrefsGuard.Restore(); }

        /// <summary>The missions the brief offers for a map, as GameFlow.OpenBrief lists them, without the endless one.</summary>
        static IEnumerable<string> Offered(MapInfo m) =>
            (m.missions ?? new List<MissionInfo>())
                .Where(q => q.id != "endless" && (q.id == "main" || (q.json != null && BQ.Core.Mission.MissionRunner.Supports(JObject.Parse(q.json.text)))))
                .OrderBy(q => q.id == "main" ? 0 : q.id.StartsWith("main@") ? 1 : 2).ThenBy(q => q.id)
                .Select(q => q.id);

        [UnityTest, Timeout(7200000)]
        public IEnumerator AllMissions_OneRun()
        {
#if UNITY_EDITOR
            var cat = UnityEditor.AssetDatabase.LoadAssetAtPath<MapCatalog>("Assets/_Game/Data/MapCatalog.asset");
#else
            MapCatalog cat = null; Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            Assert.IsNotNull(cat, "kataloq yoxdur");
            // BQ_SWEEP="agdam talis" — only these maps (a batch: the whole campaign is ~100 missions, too long for one run on this PC)
            var only = (Environment.GetEnvironmentVariable("BQ_SWEEP") ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            var all = cat.maps.Where(m => m != null && (only.Length == 0 || only.Contains(m.id))).OrderBy(m => m.order).SelectMany(m => Offered(m).Select(id => (map: m.id, id))).ToList();
            Assert.Greater(all.Count, 0);
            var rows = new List<string>(); var failed = new List<string>();
            foreach (var (map, id) in all)
            {
                float t0 = Time.realtimeSinceStartup; string err = null;
                var it = MissionFlow.Play(map, id);
                while (true)
                {
                    bool more;
                    try { more = it.MoveNext(); }
                    catch (Exception e) { err = e.Message.Trim().Split('\n')[0]; break; }
                    if (!more) break;
                    yield return it.Current;
                }
                string row = $"{map}/{id}: {(err == null ? "QƏLƏBƏ" : "UĞURSUZ — " + err)} ({Time.realtimeSinceStartup - t0:0} s)";
                rows.Add(row); if (err != null) failed.Add(row);
                Debug.Log("[BQ-SWEEP] " + row);
                GameFlow.MissionId = null;
                yield return Resources.UnloadUnusedAssets(); GC.Collect();   // seventeen scenes in one run: keep the memory down
            }
            Debug.Log($"[BQ-SWEEP] {all.Count - failed.Count} / {all.Count} missiya keçdi\n" + string.Join("\n", rows));
            Assert.IsEmpty(failed, string.Join("\n", failed));
        }
    }
}
