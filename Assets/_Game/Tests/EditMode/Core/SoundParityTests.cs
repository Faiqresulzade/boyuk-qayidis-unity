// T4.11 — every synthesised sound as the old worker made it (data/export/vectors/sounds.json: node run of the old worker),
// at the desktop (44100) and phone (32000) rates: rate, length, the sum of |sample| and 16 samples.
using System;
using System.Linq;
using System.Text;
using BQ.Core.Audio;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class SoundParityTests
    {
        [TestCase(44100)]
        [TestCase(32000)]
        public void Sounds_AsOldWorker(int rate)
        {
            var v = (JObject)TestData.Json("vectors/sounds.json")[rate.ToString()];
            int bad = 0, n = 0; var msg = new StringBuilder();
            foreach (var def in SoundSynth.All())
            {
                var arr = (JArray)v[def.Name];
                Assert.IsNotNull(arr, "no vector for " + def.Name);
                Assert.AreEqual(def.N, arr.Count, def.Name + " variants");
                for (int k = 0; k < def.N; k++)
                {
                    var e = (JObject)arr[k]; n++;
                    var s = SoundSynth.Make(def.Name, k, rate);
                    int sr = SoundSynth.SampleRate(def.Name, rate);
                    double abs = s.Sum(x => Math.Abs((double)x)), want = (double)e["abs"];
                    double worst = 0;
                    foreach (JArray p in (JArray)e["pick"]) worst = Math.Max(worst, Math.Abs(s[(int)p[0]] - (double)p[1]));
                    bool ok = sr == (int)e["sr"] && s.Length == (int)e["n"] && Math.Abs(abs - want) <= 1e-3 * Math.Max(1, want) && worst < 2e-3;
                    if (!ok) { bad++; if (bad <= 12) msg.AppendLine($"{def.Name}#{k}: sr {sr}/{e["sr"]} n {s.Length}/{e["n"]} abs {abs:0.###}/{want:0.###} worst sample {worst:0.#####}"); }
                }
            }
            Assert.AreEqual(0, bad, $"{bad} of {n} sounds differ:\n{msg}");
        }
    }
}
