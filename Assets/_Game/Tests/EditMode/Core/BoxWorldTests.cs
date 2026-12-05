// The old collision world on the real Shusha export (BoxWorld): the motor walks, stops at walls, steps on low boxes,
// stays on the ground, and the runtime form (collision.json) answers exactly like the export form.
using System;
using System.IO;
using BQ.Core.Player;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class BoxWorldTests
    {
        internal static BoxWorld Shusha(out JObject world)
        {
            world = (JObject)TestData.Json("maps/shusha/world.json");
            var props = (JObject)TestData.Json("maps/shusha/props.json");
            var def = (JObject)TestData.Json("maps/shusha/def_az.json");
            var water = File.Exists(TestData.Path_("maps/shusha/water.u8")) ? File.ReadAllBytes(TestData.Path_("maps/shusha/water.u8")) : null;
            var trees = File.Exists(TestData.Path_("maps/shusha/trees.json")) ? (JObject)TestData.Json("maps/shusha/trees.json") : null;
            return BoxWorld.FromExport(world, props, File.ReadAllBytes(TestData.Path_("maps/shusha/height.f32")), water, def, trees);
        }

        [Test]
        public void Bullet_AsOldGame()
        {
            // 400 rays of the old ao() on Shusha (vectors_bullet.js): where the bullet stops, terrain or box, the normal
            var w = Shusha(out _);
            var v = (JObject)TestData.Json("vectors/bullet_ray.json");
            int n = 0, bad = 0; var msg = new System.Text.StringBuilder();
            foreach (JObject r in (JArray)v["rays"])
            {
                var o = (JArray)r["o"]; var d = (JArray)r["d"]; var want = r["hit"] as JObject;
                bool got = w.Bullet((double)o[0], (double)o[1], (double)o[2], (double)d[0], (double)d[1], (double)d[2], 300, out var h);
                // terrain: the halving lands one step (.8 m / 64) apart on a few rays (float vs double heights); trunks: rounded
                // tree data (1 mm), glancing hits
                double tol = want == null ? 0 : (bool)want["terrain"] ? .02 : (bool)want["ray"] ? .06 : 2e-3;
                bool ok = want == null ? !got : got && Math.Abs(h.T - (double)want["t"]) < tol && h.Terrain == (bool)want["terrain"];
                if (!ok) { bad++; if (bad <= 8) msg.Append($" | #{n}: old {(want == null ? "miss" : $"{(double)want["t"]:0.000} {((bool)want["terrain"] ? "terrain" : (string)want["mat"])}{((bool)want["ray"] ? " ray" : "")}")} new {(got ? $"{h.T:0.000} {(h.Terrain ? "terrain" : h.Mat)}" : "miss")}"); }
                n++;
            }
            if (bad > 0) TestContext.Progress.WriteLine($"BULLET {bad}/{n} rays differ:{msg}");
            Assert.AreEqual(0, bad, $"{bad}/{n} rays differ:{msg}");
        }

        static void Walk(PlayerMotor m, IMotorWorld w, double seconds, double fwd = 1)
        {
            var inp = new MotorInput { Forward = fwd, CanAim = true, CanFire = true };
            for (int i = 0; i < (int)(seconds * 60); i++) { m.Update(1 / 60.0, inp, w); m.UpdateCamera(1 / 60.0, w, 16 / 9.0, 52); }
        }

        [Test]
        public void Start_WalkOnTheGround_StopAtTheStagingPosts()
        {
            // the main mission's start (68, 32) looking west: the arc of sandbag posts 7 m ahead (x 60.5…61.8) stops the walk
            var w = Shusha(out _);
            var m = new PlayerMotor(); m.Spawn(68, 32, 1.5708, w);
            Walk(m, w, 3);
            Assert.Less(m.X, 62.5, "walked to the posts"); Assert.Greater(m.X, 61.0 + PlayerMotor.Radius - 0.05, "stopped at the posts");
            Assert.AreEqual(32, m.Z, 0.5, "straight");
            Assert.That(m.OnGround, "on the ground");
            Assert.AreEqual(w.Support(m.X, m.Z, m.Y, PlayerMotor.Radius), m.Y, 0.05, "feet on the support");
            // north is open: a full walk
            var n = new PlayerMotor(); n.Spawn(68, 32, 0, w);
            Walk(n, w, 2);
            Assert.Greater(32 - n.Z, 8, "walked north"); Assert.Less(32 - n.Z, 10.1, "not faster than walking");
        }

        [Test]
        public void TallBox_Stops()
        {
            var w = Shusha(out var world);
            // the first exported box: a 22 × 18 m stone mass, 14 m tall (x 41…63, z −185…−167)
            var b = (JObject)((JArray)world["boxes"])[0];
            double minZ = (double)b["min"][2], cx = ((double)b["min"][0] + (double)b["max"][0]) / 2;
            var m = new PlayerMotor(); m.Spawn(cx, minZ - 5, Math.PI, w);     // 5 m north of it, facing south (+z)
            Walk(m, w, 4);
            Assert.Less(m.Z, minZ - PlayerMotor.Radius + 0.02, "stopped at the wall");
            Assert.Greater(m.Z, minZ - 1.5, "reached the wall");
        }

        [Test]
        public void RuntimeForm_SameAnswers()
        {
            var w = Shusha(out var world);
            var col = BoxWorld.CollisionJson(world, (JObject)TestData.Json("maps/shusha/props.json"), (JObject)TestData.Json("maps/shusha/def_az.json"));
            var water = File.Exists(TestData.Path_("maps/shusha/water.u8")) ? File.ReadAllBytes(TestData.Path_("maps/shusha/water.u8")) : null;
            var r = BoxWorld.FromCollision(JObject.Parse(col.ToString()), File.ReadAllBytes(TestData.Path_("maps/shusha/height.f32")), water);
            var rnd = new Random(7);
            for (int i = 0; i < 2000; i++)
            {
                double x = w.MinX + rnd.NextDouble() * (w.MaxX - w.MinX), z = w.MinZ + rnd.NextDouble() * (w.MaxZ - w.MinZ), y = w.Ground(x, z) + rnd.NextDouble() * 3;
                Assert.AreEqual(w.Ground(x, z), r.Ground(x, z), 1e-9);
                Assert.AreEqual(w.Support(x, z, y, .35), r.Support(x, z, y, .35), 1e-9);
                double ax = x, az = z, bx = x, bz = z;
                w.Collide(ref ax, ref az, .35, y, y + 1.75); r.Collide(ref bx, ref bz, .35, y, y + 1.75);
                Assert.AreEqual(ax, bx, 1e-9); Assert.AreEqual(az, bz, 1e-9);
                Assert.AreEqual(w.Water(x, z), r.Water(x, z));
            }
        }
    }
}
