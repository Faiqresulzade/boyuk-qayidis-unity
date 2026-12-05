// T4.6 — the hand grenade's flight as the old zE() on Shusha (vectors_grenade.js: 30 throws, 60 fps) and the blast falloff.
using System;
using BQ.Core.Player;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class GrenadeTests
    {
        [Test]
        public void Flight_AsOldGame()
        {
            var w = BoxWorldTests.Shusha(out _);
            var v = (JObject)TestData.Json("vectors/grenade.json");
            int bad = 0, n = 0; var msg = new System.Text.StringBuilder();
            foreach (JObject t in (JArray)v["throws"])
            {
                var s = (JArray)t["s"]; var gs = new Grenades();
                var g = gs.Spawn((double)s[0], (double)s[1], (double)s[2], (double)s[3], (double)s[4], (double)s[5], 2.8, false, true);
                var path = (JArray)t["path"]; int f = 0; double worst = 0;
                while (gs.Live.Count > 0 && f < 400)
                {
                    gs.Update(1 / 60.0, w); f++;
                    if (f % 6 == 0 && f / 6 - 1 < path.Count)
                    {
                        var p = (JArray)path[f / 6 - 1];
                        worst = Math.Max(worst, Math.Max(Math.Abs(g.X - (double)p[0]), Math.Max(Math.Abs(g.Y - (double)p[1]), Math.Abs(g.Z - (double)p[2]))));
                    }
                }
                if (worst > 2e-3 || f != (int)t["frames"] || g.Rest != (bool)t["rest"]) { bad++; if (bad <= 6) msg.Append($" | #{n}: off {worst:0.0000} m, frames {f}/{(int)t["frames"]}, rest {g.Rest}/{(bool)t["rest"]}"); }
                n++;
            }
            if (bad > 0) TestContext.Progress.WriteLine($"GRENADE {bad}/{n} throws differ:{msg}");
            Assert.AreEqual(0, bad, $"{bad}/{n} throws differ:{msg}");
        }

        [Test]
        public void Blast_Falloff()
        {
            Assert.AreEqual(150, Grenades.Damage(0, true, true, false), 1e-9);
            Assert.AreEqual(110 * Math.Pow(.5, 1.3), Grenades.Damage(3.75, true, false, false), 1e-9);
            Assert.AreEqual(220 * Math.Pow(.5, 1.1) * .25, Grenades.Damage(3.75, false, true, true), 1e-9);
            Assert.AreEqual(0, Grenades.Damage(7.5, false, true, false));
        }

        [Test]
        public void Throw_LeavesAtHalfway_WithTheOldSpeed()
        {
            var m = new PlayerMotor(); m.Yaw = 0; m.Pitch = 0; m.HeadX = 0; m.HeadY = 1.65; m.HeadZ = 0;
            var gs = new Grenades();
            Assert.IsTrue(gs.StartThrow(false)); Assert.AreEqual(2, gs.Frags);
            Grenade g = null; double t = 0;
            while (g == null && t < 1) { g = gs.UpdateThrow(1 / 60.0, m); t += 1 / 60.0; }
            Assert.IsNotNull(g); Assert.AreEqual(.3, t, 1 / 60.0 + 1e-9);
            Assert.AreEqual(-17, g.Vz, 1e-9); Assert.AreEqual(4, g.Vy, 1e-9); Assert.AreEqual(2.8, g.Fuse, 1e-9);
        }
    }
}
