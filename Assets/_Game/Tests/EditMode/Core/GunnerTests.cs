// The gun handling vs the old game's own updateWeapons() + fire() (vectors/player_gun.json, tools/export/vectors_gun.js):
// 13 scenarios (one with the phone's touch controls) with Math.random = fn(12345): every frame's ammo, timers, heat, recoil, view pitch / yaw and each shot's
// direction.
using System.Linq;
using BQ.Core.Player;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class GunnerTests
    {
        sealed class Flat : IMotorWorld
        {
            public double Ground(double x, double z) => 0;
            public double Support(double x, double z, double y, double r) => 0;
            public void Slope(double x, double z, out double dx, out double dz, out double m) { dx = dz = m = 0; }
            public bool Water(double x, double z) => false;
            public bool Wire(double x, double z) => false;
            public void Collide(ref double x, ref double z, double r, double y0, double y1) { }
            public double Ray(double x, double y, double z, double dx, double dz, double len) => -1;
            public double MinX => -1e5; public double MaxX => 1e5; public double MinZ => -1e5; public double MaxZ => 1e5;
        }

        [Test]
        public void Gun_AsOldGame()
        {
            var v = TestData.Json("vectors/player_gun.json");
            double dt = (double)v["dt"]; long seed = (long)v["seed"];
            var w = new Flat();
            int shots = 0;
            foreach (var sc in ((JObject)v["scenarios"]).Properties())
            {
                var inp = (JObject)sc.Value["input"];
                var rnd = new OldRandom(seed);
                var m = new PlayerMotor(); m.Spawn(0, 0, 0, w);
                m.Crouch = inp["crouch"] != null; m.Prone = inp["prone"] != null; m.Holstered = inp["holster"] != null;
                m.CrouchT = m.Crouch ? 1 : 0; m.ProneT = m.Prone ? 1 : 0;
                var g = new Gunner(GunDef.Ak74m(), GunDef.Pistol()) { Wi = (int)inp["wi"], Touch = inp["touch"] != null && (int)inp["touch"] == 1 };
                if (inp["mag"] != null) g.Ammo[g.Wi].Mag = (int)inp["mag"];
                var fire = inp["fire"] as JArray; var taps = inp["taps"] as JArray; var keys = inp["keys"] as JObject;
                int jump = inp["jump"] != null ? (int)inp["jump"] : -1, reloadAt = inp["reloadAt"] != null ? (int)inp["reloadAt"] : -1, switchAt = inp["switchAt"] != null ? (int)inp["switchAt"] : -1;
                foreach (JObject e in (JArray)sc.Value["frames"])
                {
                    int f = (int)e["f"];
                    bool held = fire != null && f >= (int)fire[0] && f < (int)fire[1] || taps != null && taps.Any(q => (int)q == f);
                    if (reloadAt == f) g.StartReload(m);
                    if (switchAt == f) g.SwitchTo(m, 1);
                    var mi = new MotorInput { Forward = keys != null && keys["KeyW"] != null ? 1 : 0, Jump = f == jump - 1, Aim = inp["ads"] != null, Fire = held,
                                              CanAim = g.ReloadT <= 0 && g.SwitchT <= 0, CanFire = g.ReloadT <= 0 && (g.Am.Mag > 0 || m.Holstered) };
                    var fired = new System.Collections.Generic.List<Shot>();
                    System.Action<Shot> h = s => fired.Add(s);
                    g.Fired += h;
                    m.Update(dt, mi, w);
                    g.Update(dt, m, held, rnd);
                    m.UpdateCamera(dt, w, 16.0 / 9.0, g.Gun.Zoom);
                    g.Fired -= h;
                    string t = $"{sc.Name} f{f}";
                    Assert.AreEqual((int)e["mag"], g.Am.Mag, t + " mag"); Assert.AreEqual((int)e["res"], g.Am.Reserve, t + " reserve"); Assert.AreEqual((int)e["wi"], g.Wi, t + " wi");
                    Assert.AreEqual((double)e["cd"], g.FireCd, 2e-7, t + " fireCd"); Assert.AreEqual((double)e["rl"], g.ReloadT, 2e-7, t + " reloadT");
                    Assert.AreEqual((double)e["sw"], g.SwitchT, 2e-7, t + " switchT"); Assert.AreEqual((double)e["heat"], g.SpreadHeat, 2e-7, t + " heat");
                    Assert.AreEqual((double)e["rp"], g.RecoilP, 2e-7, t + " recoilP");
                    Assert.AreEqual((double)e["pitch"], m.Pitch, 2e-7, t + " pitch"); Assert.AreEqual((double)e["yaw"], m.Yaw, 2e-7, t + " yaw");
                    Assert.AreEqual((int)e["hol"] == 1, m.Holstered, t + " holstered"); Assert.AreEqual((double)e["ads"], m.AdsT, 2e-7, t + " ads");
                    var es = (JArray)e["shots"];
                    Assert.AreEqual(es.Count, fired.Count, t + " shots");
                    for (int k = 0; k < es.Count; k++)
                    {
                        Assert.AreEqual((double)es[k][0], fired[k].Dx, 2e-7, t + " dx"); Assert.AreEqual((double)es[k][1], fired[k].Dy, 2e-7, t + " dy");
                        Assert.AreEqual((double)es[k][2], fired[k].Dz, 2e-7, t + " dz");
                        shots++;
                    }
                }
            }
            Assert.Greater(shots, 90);
        }
    }
}
