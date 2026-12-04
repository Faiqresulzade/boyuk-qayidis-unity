// Endless regions, part 2 (missions, side choice, briefs, facts) vs inf/expected_{az,en}.json (30 regions each).
// The export rounds numbers to 4 decimals and writes functions as {$fn} and repeated objects as {$ref}: those two are
// wildcards here (spawns and the vehicle variants come later, with the world build).
using System;
using System.Collections.Generic;
using System.Linq;
using BQ.Core.Inf;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class InfMissionsTests
    {
        static readonly string[] Keys = { "missions", "infSides", "start", "stages", "vehicles", "tod", "menuTod", "brief", "menuCam", "victory", "facts", "spSub", "spOcc" };

        static bool Wild(JToken e) => e is JObject o && (o["$fn"] != null || o["$ref"] != null);

        public static void Same(JToken exp, JToken act, string path, List<string> errs)
        {
            if (errs.Count > 20) return;
            if (Wild(exp)) return;
            if (act == null || act.Type == JTokenType.Null && exp.Type != JTokenType.Null) { errs.Add(path + ": missing (expected " + exp.ToString(Newtonsoft.Json.Formatting.None) + ")"); return; }
            switch (exp.Type)
            {
                case JTokenType.Object:
                    if (act.Type != JTokenType.Object) { errs.Add(path + ": not an object"); return; }
                    var eo = (JObject)exp; var ao = (JObject)act;
                    foreach (var p in eo.Properties()) Same(p.Value, ao[p.Name], path + "." + p.Name, errs);
                    foreach (var p in ao.Properties()) if (eo[p.Name] == null) errs.Add(path + "." + p.Name + ": extra " + p.Value.ToString(Newtonsoft.Json.Formatting.None));
                    return;
                case JTokenType.Array:
                    if (act.Type != JTokenType.Array) { errs.Add(path + ": not an array"); return; }
                    var ea = (JArray)exp; var aa = (JArray)act;
                    if (ea.Count != aa.Count) { errs.Add(path + ": length " + aa.Count + " vs " + ea.Count); return; }
                    for (int i = 0; i < ea.Count; i++) Same(ea[i], aa[i], path + "[" + i + "]", errs);
                    return;
                case JTokenType.Integer:
                case JTokenType.Float:
                    if (act.Type != JTokenType.Integer && act.Type != JTokenType.Float) { errs.Add(path + ": not a number"); return; }
                    double ev = (double)exp, av = Math.Round((double)act * 1e4) / 1e4;
                    if (Math.Abs(ev - av) > 1.01e-4) errs.Add(path + ": " + av + " vs " + ev);
                    return;
                default:
                    if (!JToken.DeepEquals(exp, act)) errs.Add(path + ": " + act.ToString(Newtonsoft.Json.Formatting.None) + " vs " + exp.ToString(Newtonsoft.Json.Formatting.None));
                    return;
            }
        }

        [Test]
        public void Missions_AsOldGame([Values("az", "en")] string lang)
        {
            var errs = new List<string>(); int n = 0;
            foreach (var r in (JArray)TestData.Json("inf/expected_" + lang + ".json")["regions"])
            {
                int k = (int)r["infK"];
                var g = InfRegion.Make(k, lang == "en");
                var j = InfMissions.Make(g).RegionJson();
                foreach (var key in Keys) Same(r[key], j[key], lang + " r" + k + "." + key, errs);
                n++;
            }
            Assert.AreEqual(30, n);
            Assert.IsEmpty(errs, string.Join("\n", errs));
        }

        [Test]
        public void SidePick_NeverRepeatsRawPairs()
        {
            var pool = new List<string> { "snayper", "mina", "gozcu", "xilas", "basqin", "pusqu", "mudafie", "ortuk", "kolon", "tank", "btr" };
            for (int k = 1; k <= 500; k++)
            {
                var p = InfMissions.PickSides(k, pool);
                Assert.AreEqual(2, p.Count, "k=" + k);
                Assert.IsFalse(p.Contains("basqin") && p.Contains("mudafie"), "k=" + k);
                Assert.IsFalse(p.Contains("tank") && p.Contains("btr"), "k=" + k);
            }
        }
    }
}
