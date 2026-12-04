// The player's movement vs the old game's own update() (vectors/player_motor.json, tools/export/vectors_player.js):
// 16 scenarios on a flat empty world, 1/60 s steps, every 3rd frame compared (position, velocity, eye height, ground,
// sprint, health, ADS / crouch / prone blends, bob, fatigue).
using System.Collections.Generic;
using BQ.Core.Player;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class PlayerMotorTests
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
        public void Motor_AsOldGame()
        {
            var v = TestData.Json("vectors/player_motor.json");
            double dt = (double)v["dt"];
            var w = new Flat();
            int checkedFrames = 0;
            foreach (var sc in ((JObject)v["scenarios"]).Properties())
            {
                var inp = (JObject)sc.Value["input"];
                var m = new PlayerMotor();
                m.Spawn(0, 0, inp["yaw"] != null ? (double)inp["yaw"] : 0, w);
                m.Crouch = inp["crouch"] != null; m.Prone = inp["prone"] != null; m.Holstered = inp["holster"] != null;
                if (inp["hurt"] != null) { m.Health = m.MaxHealth - (double)inp["hurt"]; m.LastDmg = m.Time; }
                if (inp["fall"] != null) { m.Y = (double)inp["fall"]; m.OnGround = false; m.FallStartY = m.Y; m.Vy = 0; }
                var keys = inp["keys"] as JObject;
                int release = inp["release"] != null ? (int)inp["release"] : int.MaxValue, jump = inp["jump"] != null ? (int)inp["jump"] : -1;
                var frames = new Dictionary<int, JObject>();
                foreach (JObject f in (JArray)sc.Value["frames"]) frames[(int)f["f"]] = f;
                int n = (int)inp["frames"];
                for (int f = 0; f < n; f++)
                {
                    bool K(string k) => keys != null && keys[k] != null && f < release;
                    var mi = new MotorInput
                    {
                        Forward = (K("KeyW") ? 1 : 0) - (K("KeyS") ? 1 : 0), Right = (K("KeyD") ? 1 : 0) - (K("KeyA") ? 1 : 0),
                        Sprint = K("ShiftLeft"), Jump = f == jump - 1, Aim = inp["ads"] != null, CanAim = true, CanFire = true,
                    };
                    if (inp["analog"] is JObject an) { mi.HasAnalog = true; mi.AnalogX = (double)an["x"]; mi.AnalogY = (double)an["y"]; mi.AnalogMag = (double)an["mag"]; }
                    m.Update(dt, mi, w);
                    m.UpdateCamera(dt, w, 16.0 / 9.0, 52);
                    if (!frames.TryGetValue(f, out var e)) continue;
                    string t = $"{sc.Name} f{f}";
                    Assert.AreEqual((double)e["x"], m.X, 2e-6, t + " x"); Assert.AreEqual((double)e["y"], m.Y, 2e-6, t + " y"); Assert.AreEqual((double)e["z"], m.Z, 2e-6, t + " z");
                    Assert.AreEqual((double)e["vx"], m.Vx, 2e-6, t + " vx"); Assert.AreEqual((double)e["vy"], m.Vy, 2e-6, t + " vy"); Assert.AreEqual((double)e["vz"], m.Vz, 2e-6, t + " vz");
                    Assert.AreEqual((double)e["eye"], m.EyeH, 2e-6, t + " eye"); Assert.AreEqual((int)e["g"] == 1, m.OnGround, t + " ground");
                    Assert.AreEqual((int)e["sp"] == 1, m.Sprinting, t + " sprint"); Assert.AreEqual((double)e["hp"], m.Health, 2e-6, t + " hp");
                    Assert.AreEqual((double)e["ads"], m.AdsT, 2e-6, t + " ads"); Assert.AreEqual((double)e["cr"], m.CrouchT, 2e-6, t + " crouchT");
                    Assert.AreEqual((double)e["pr"], m.ProneT, 2e-6, t + " proneT"); Assert.AreEqual((double)e["bob"], m.Bob, 2e-6, t + " bob");
                    Assert.AreEqual((double)e["fat"], m.Fatigue, 2e-6, t + " fatigue");
                    checkedFrames++;
                }
            }
            Assert.Greater(checkedFrames, 600);
        }

        [Test]
        public void Numbers_AsOldGame()
        {
            Assert.AreEqual(5.0, PlayerMotor.SpeedWalk); Assert.AreEqual(8.2, PlayerMotor.SpeedSprint); Assert.AreEqual(2.6, PlayerMotor.SpeedCrouch);
            Assert.AreEqual(1.25, PlayerMotor.SpeedProne); Assert.AreEqual(0.7, PlayerMotor.SpeedProneTps);
            Assert.AreEqual(1.65, PlayerMotor.EyeStand); Assert.AreEqual(1.05, PlayerMotor.EyeCrouch); Assert.AreEqual(0.42, PlayerMotor.EyeProne);
            Assert.AreEqual(5.6, PlayerMotor.JumpSpeed); Assert.AreEqual(18.0, PlayerMotor.Gravity);
        }
    }
}
