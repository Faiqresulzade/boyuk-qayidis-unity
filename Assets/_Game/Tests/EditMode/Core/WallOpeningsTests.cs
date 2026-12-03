// Every exported house wall (all maps): solid parts + openings must tile the wall exactly, solid parts must not
// overlap each other or any opening, and every opening must stay open.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class WallOpeningsTests
    {
        [Test]
        public void SimpleWindow()
        {
            var r = WallOpenings.SolidRects(4, 0, 3, new List<double[]> { new double[] { 1, 2, 1, 2 } });
            Assert.AreEqual(4, r.Count);                       // left, below, above, right
            Assert.AreEqual(11, r.Sum(x => (x[1] - x[0]) * (x[3] - x[2])), 1e-9);
        }

        [Test]
        public void AllExportedWalls()
        {
            int walls = 0, holes = 0;
            foreach (var dir in Directory.GetDirectories(TestData.Path_("maps")))
            {
                var wf = Path.Combine(dir, "world.json");
                if (!File.Exists(wf)) continue;
                foreach (JObject w in (JArray)JObject.Parse(File.ReadAllText(wf))["walls"])
                {
                    double L = (double)w["L"], Y = (double)w["Y"], top = (double)w["top"];
                    var ha = ((JArray)w["ha"]).Select(a => new[] { (double)a[0], (double)a[1], (double)a[2], (double)a[3] }).ToList();
                    var rects = WallOpenings.SolidRects(L, Y, top, ha);
                    string where = Path.GetFileName(dir) + " wall " + walls;
                    foreach (var r in rects)
                    {
                        Assert.IsTrue(r[0] >= -1e-9 && r[1] <= L + 1e-9 && r[2] >= Y - 1e-9 && r[3] <= top + 1e-9, where);
                        foreach (var h in ha)                    // no solid piece inside an opening
                        {
                            double ou = System.Math.Min(r[1], h[1]) - System.Math.Max(r[0], h[0]);
                            double oy = System.Math.Min(r[3], h[3]) - System.Math.Max(r[2], h[2]);
                            Assert.IsFalse(ou > 1e-6 && oy > 1e-6, where + " covers an opening");
                        }
                    }
                    for (int i = 0; i < rects.Count; i++)
                        for (int j = i + 1; j < rects.Count; j++)
                        {
                            var a = rects[i]; var b = rects[j];
                            double ou = System.Math.Min(a[1], b[1]) - System.Math.Max(a[0], b[0]);
                            double oy = System.Math.Min(a[3], b[3]) - System.Math.Max(a[2], b[2]);
                            Assert.IsFalse(ou > 1e-6 && oy > 1e-6, where + " overlapping pieces");
                        }
                    walls++; holes += ha.Count;
                }
            }
            Assert.Greater(walls, 1000, "expected the exported house walls of all maps");
            Assert.Greater(holes, 1000);
        }
    }
}
