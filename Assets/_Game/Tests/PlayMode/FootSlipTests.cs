// T4.3 / T4.2 (plan step 8) — measurements for the player's body and arms:
//  • foot sliding per gait, at 120 fps (at 30 fps a run / sprint has two or three ground-contact frames a step, too few — the 6.12
//    method failed there): each foot's world position every frame; a stance frame is one where the foot is within 3 cm of its lowest
//    height over the ground and moves up / down slower than .25 m/s; its horizontal speed there against the body's speed is the slip
//    (0 = the foot stays planted, 1 = it skates along with the body). Logged as [BQ-SLIP], a side view of the sprint saved;
//  • the FPS arms in the night variant and by day (Temp/fps_night.png, Temp/fps_day.png) and their brightness on screen.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BQ.Core.Player;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class FootSlipTests
    {
        [TearDown] public void Back() { Time.captureFramerate = 0; GameFlow.MissionId = null; }

        static IEnumerator Load(string map, string mission = null)
        {
            GameFlow.MissionId = mission;
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Game/Maps/{map}/{map}.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
            GameFlow.MissionId = null;
        }

        /// <summary>Records the feet and the body in LateUpdate: after this frame's animation and foot IK (WaitForEndOfFrame hangs in an unfocused editor).</summary>
        sealed class Rec : MonoBehaviour
        {
            public Transform l, r; public PlayerMotor m; public bool on;
            public readonly List<Vector3> L = new List<Vector3>(), R = new List<Vector3>(), B = new List<Vector3>();
            void LateUpdate() { if (!on) return; L.Add(l.position); R.Add(r.position); B.Add(MapRuntime.ToUnity(m.X, m.Y, m.Z)); }   // the body: the motor
        }

        sealed class Gait { public string Name; public MotorInput In; public bool Crouch; public float Off; public string Result; public float Slip = -1; }

        [UnityTest, Timeout(1800000)]   // the editor runs ~10 fps at 120 fps capture
        public IEnumerator Slip_PerGait_At120fps()
        {
#if !UNITY_EDITOR
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            if (!File.Exists("Assets/_Game/Maps/fuzuli/fuzuli.unity")) Assert.Ignore("səhnə yoxdur");
            yield return Load("fuzuli");
            var pc = Object.FindAnyObjectByType<PlayerController>(); Assert.IsNotNull(pc);
            pc.useSimulated = true;
            foreach (var so in Object.FindObjectsByType<Soldier>(FindObjectsSortMode.None)) so.gameObject.SetActive(false);
            yield return null;
            Assert.IsTrue(pc.Spawned); pc.SetView(true);
            var m = pc.Motor; m.InvulnUntil = 1e9;
            var an = pc.body != null ? pc.body.an : null; Assert.IsNotNull(an, "TPS bədəni yoxdur");
            Transform lf = an.GetBoneTransform(HumanBodyBones.LeftFoot), rf = an.GetBoneTransform(HumanBodyBones.RightFoot);
            Assert.IsNotNull(lf); Assert.IsNotNull(rf);
            var w = Object.FindAnyObjectByType<MissionDirector>().Map.World;
            var start = pc.transform.position;
            // a heading the player can really run along (the start faces the sandbag line: the body stopped there while the legs ran on):
            // 2 s of sprint every 15°, the longest run taken
            Time.captureFramerate = 30; float head = -1, best = 0;
            for (int a = 0; a < 360; a += 15)
            {
                pc.Spawn(start, a); m.InvulnUntil = 1e9;
                for (int i = 0; i < 60; i++) { pc.simulated = new MotorInput { Forward = 1, Sprint = true, CanAim = true }; yield return null; }
                var d = pc.transform.position - start; d.y = 0;
                if (d.magnitude > best) { best = d.magnitude; head = a; }
            }
            Assert.Greater(best, 3f, "açıq istiqamət tapılmadı");
            Debug.Log($"[BQ-SLIP] istiqamət {head}° ({best:0.0} m / 2 s)");
            Time.captureFramerate = 120; const float dt = 1f / 120;

            var gaits = new[]
            {
                new Gait { Name = "yeriş (irəli)", In = new MotorInput { Forward = 1, CanAim = true } },
                new Gait { Name = "yan addım", In = new MotorInput { Right = 1, CanAim = true }, Off = 90 },
                new Gait { Name = "geri", In = new MotorInput { Forward = -1, CanAim = true }, Off = 180 },
                new Gait { Name = "çöməlib", In = new MotorInput { Forward = 1, CanAim = true }, Crouch = true },
                new Gait { Name = "sprint", In = new MotorInput { Forward = 1, Sprint = true, CanAim = true } },
            };
            var cam = new GameObject("SideCam").AddComponent<Camera>(); cam.enabled = false; cam.fieldOfView = 40;
            foreach (var g in gaits)
            {
                pc.Spawn(start, head - g.Off); m.InvulnUntil = 1e9; m.Crouch = g.Crouch; m.Prone = false;
                for (int i = 0; i < 90; i++) { pc.simulated = g.In; m.Crouch = g.Crouch; yield return null; }   // .75 s to settle into the gait
                var rec = new GameObject("Rec").AddComponent<Rec>(); rec.l = lf; rec.r = rf; rec.m = m; rec.on = true;
                for (int i = 0; i < 240; i++)
                {
                    pc.simulated = g.In; m.Crouch = g.Crouch;
                    yield return null;
                    if (g.Name == "sprint" && i == 150)
                    {
                        var at = pc.transform.position + Vector3.up * .9f;
                        cam.transform.position = at + pc.transform.right * 4.5f + Vector3.up * .2f; cam.transform.LookAt(at);
                        var rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; cam.Render();
                        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false); var a = RenderTexture.active; RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = a; cam.targetTexture = null;
                        File.WriteAllBytes("Temp/sprint_side.png", tex.EncodeToPNG()); Object.Destroy(rt); Object.Destroy(tex);
                    }
                }
                rec.on = false; var feet = new[] { rec.L, rec.R }; var body = rec.B; Object.Destroy(rec.gameObject);
                // the body's speed
                double bs = 0; for (int i = 1; i < body.Count; i++) { var d = body[i] - body[i - 1]; d.y = 0; bs += d.magnitude / dt; }
                bs /= body.Count - 1;
                var speeds = new List<double>(); var along = new List<double>(); int stance = 0, total = 0;
                var dir = body[body.Count - 1] - body[0]; dir.y = 0; dir.Normalize();
                foreach (var f in feet)
                {
                    var h = f.Select(p => { MapRuntime.ToOld(p, out double x, out double y, out double z); return y - w.Ground(x, z); }).ToList();
                    double low = h.Min();
                    for (int i = 1; i < f.Count; i++)
                    {
                        total++;
                        double vy = (h[i] - h[i - 1]) / dt;
                        if (h[i] > low + .03 || h[i - 1] > low + .03 || System.Math.Abs(vy) > .25) continue;
                        var d = f[i] - f[i - 1]; d.y = 0; speeds.Add(d.magnitude / dt); along.Add(Vector3.Dot(d, dir) / dt); stance++;
                    }
                }
                speeds.Sort(); along.Sort(); double sg = along.Count > 0 ? along[along.Count / 2] / bs : 0;   // + the foot goes along with the body (the clip too slow), − against it
                double med = speeds.Count > 0 ? speeds[speeds.Count / 2] : -1, p75 = speeds.Count > 0 ? speeds[(int)(speeds.Count * .75)] : -1;
                g.Slip = bs > .1 && med >= 0 ? (float)(med / bs) : -1;
                g.Result = $"{g.Name}: bədən {bs:0.00} m/s · dayaq kadrları {stance}/{total} ({100.0 * stance / total:0} %) · ayaq dayaqda median {med:0.00} m/s ({100 * g.Slip:0} %), 75-ci faiz {p75:0.00} m/s · hərəkət istiqamətində {100 * sg:+0;-0} %";
                Debug.Log("[BQ-SLIP] " + g.Result);
                Assert.Greater(stance, 20, g.Name + ": dayaq kadrı tapılmadı");
            }
            Object.Destroy(cam.gameObject); m.Crouch = false;
            Debug.Log("[BQ-SLIP] cəmi:\n" + string.Join("\n", gaits.Select(g => g.Result)));
        }

        static float ShotLuma(Texture2D t, float x0, float x1, float y0, float y1)
        {
            double s = 0; int n = 0;
            for (int y = (int)(t.height * y0); y < (int)(t.height * y1); y += 3)
                for (int x = (int)(t.width * x0); x < (int)(t.width * x1); x += 3) { var c = t.GetPixel(x, y); s += .2126 * c.r + .7152 * c.g + .0722 * c.b; n++; }
            return n == 0 ? 0 : (float)(s / n);
        }

        IEnumerator FpsShot(string mission, string file, List<string> log)
        {
            yield return Load("fuzuli", mission);
            var pc = Object.FindAnyObjectByType<PlayerController>(); Assert.IsNotNull(pc);
            pc.useSimulated = true; pc.simulated = new MotorInput { CanAim = true };
            foreach (var so in Object.FindObjectsByType<Soldier>(FindObjectsSortMode.None)) so.gameObject.SetActive(false);
            for (int i = 0; i < 10; i++) yield return null;
            pc.SetView(false); pc.Motor.InvulnUntil = 1e9;
            for (int i = 0; i < 60; i++) yield return null;
            ScreenCapture.CaptureScreenshot(file);
            yield return null; yield return null;
            for (int i = 0; i < 30 && !File.Exists(file); i++) yield return null;
            var tex = new Texture2D(2, 2); tex.LoadImage(File.ReadAllBytes(file));
            float arms = ShotLuma(tex, .32f, .46f, .04f, .16f)   /* the left sleeve (the HUD counters sit bottom right) */, scene = ShotLuma(tex, .1f, .9f, .45f, .9f);
            log.Add($"{mission ?? "gündüz"}: qollar/silah {arms:0.000}, səhnə {scene:0.000}");
            Object.Destroy(tex);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FpsArms_NightAndDay()
        {
#if !UNITY_EDITOR
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            var log = new List<string>();
            if (File.Exists("Temp/fps_night.png")) File.Delete("Temp/fps_night.png");
            if (File.Exists("Temp/fps_day.png")) File.Delete("Temp/fps_day.png");
            yield return FpsShot("main@night", "Temp/fps_night.png", log);
            yield return FpsShot("main", "Temp/fps_day.png", log);
            Debug.Log("[BQ-FPSARMS] " + string.Join(" · ", log));
            Assert.IsTrue(File.Exists("Temp/fps_night.png") && File.Exists("Temp/fps_day.png"));
        }
    }
}
