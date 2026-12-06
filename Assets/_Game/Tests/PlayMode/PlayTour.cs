// Automatic play test (a bot plays): the real game loop in play mode on a map scene — the scene's own Player
// (PlayerController + view model + effects) driven by scripted input at a fixed 30 fps: look round, walk, sprint,
// jump, crouch, aim, fire bursts, reload, walk on. Every other frame goes to Shots/play/<map>/f_NNNN.jpg (the CI
// turns them into a video next to the shots); the checks: the player moved, stayed on the ground, never fell through
// it, the gun fired and reloaded, no exceptions. [BQ-PLAY] lines in the log tell what happened, phase by phase.
using System.Collections;
using System.IO;
using BQ.Core.Player;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class PlayTour
    {
        const int W = 960, H = 540;

        [UnityTest, Timeout(900000)]
        public IEnumerator Shusha_BotPlays() => Tour("shusha");

        IEnumerator Tour(string map)
        {
#if UNITY_EDITOR
            string scene = $"Assets/_Game/Maps/{map}/{map}.unity";
            if (!File.Exists(scene)) Assert.Ignore("səhnə yoxdur: " + scene);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            Time.captureFramerate = 30;
            yield return null; yield return null;
            var pc = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(pc, "səhnədə Player yoxdur");
            pc.useSimulated = true;
            pc.SetView(true);   // the default view: third person (the first-person part comes later in the tour)
            if (pc.touch != null) pc.touch.Show();   // the phone's buttons in the video
            pc.UiForCapture();                       // …and the HUD: drawn by the camera, so the frames carry them
            yield return null;
            Assert.IsTrue(pc.Spawned, "oyunçu yerləşmədi (MapRuntime / collision.json)");
            var m = pc.Motor; var w = pc.map.World;
            string dir = $"Shots/play/{map}"; Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            var rt = new RenderTexture(W, H, 24); var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            int frame = 0, shots = 0, minAbove = 0; double startX = m.X, startZ = m.Z, travelled = 0, px = m.X, pz = m.Z, lowest = 99;
            pc.Gun.Fired += _ => shots++;
            m.InvulnUntil = 1e9;                     // the bot is not here to die; the enemy's hits are counted instead

            IEnumerator Run(string name, float secs, MotorInput inp, Vector2 look, System.Action each = null)
            {
                int n = Mathf.RoundToInt(secs * 30);
                for (int i = 0; i < n; i++)
                {
                    pc.simulated = inp; pc.simulatedLook = look; each?.Invoke();
                    yield return null;
                    travelled += System.Math.Sqrt((m.X - px) * (m.X - px) + (m.Z - pz) * (m.Z - pz)); px = m.X; pz = m.Z;
                    double above = m.Y - w.Ground(m.X, m.Z); lowest = System.Math.Min(lowest, above); if (above < -0.3) minAbove++;
                    if (frame % 2 == 0)
                    {
                        var cam = pc.cam; var prev = cam.targetTexture;
                        cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
                        var a = RenderTexture.active; RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = a;
                        File.WriteAllBytes($"{dir}/f_{frame / 2:0000}.jpg", tex.EncodeToJPG(80));
                    }
                    frame++;
                }
                Debug.Log($"[BQ-PLAY] {name}: x {m.X:0.0} y {m.Y:0.00} z {m.Z:0.0}, yaw {m.Yaw * Mathf.Rad2Deg:0}°, yerdə {m.OnGround}, daraq {pc.Gun.Am.Mag}/{pc.Gun.Am.Reserve}, atəş {shots}");
            }

            var idle = new MotorInput { CanAim = true, CanFire = true };
            var fwd = new MotorInput { Forward = 1, CanAim = true, CanFire = true };
            var sprint = new MotorInput { Forward = 1, Sprint = true, CanAim = true, CanFire = true };
            yield return Run("dayanır, ətrafa baxır", 1.5f, idle, new Vector2(6, 0));
            yield return Run("sağa dönür", 1f, idle, new Vector2(-28, 0));
            yield return Run("yeriyir", 3f, fwd, Vector2.zero);
            yield return Run("qaçır (sprint)", 2f, sprint, new Vector2(4, 0));
            var jump = fwd; jump.Jump = true;
            yield return Run("tullanır", 0.2f, jump, Vector2.zero);
            yield return Run("yerə düşür", 1f, fwd, Vector2.zero);
            yield return Run("çöməlib yeriyir", 1.5f, fwd, Vector2.zero, () => m.Crouch = true);
            m.Crouch = false;
            var hipFire = idle; hipFire.Fire = true;
            yield return Run("TPS: nişansız atəş", 1f, hipFire, Vector2.zero);
            var aim = idle; aim.Aim = true;
            yield return Run("nişan alır", 0.8f, aim, new Vector2(0, -3));
            var fire = aim; fire.Fire = true;
            yield return Run("atəş (qısa seriya)", 0.6f, fire, Vector2.zero);
            yield return Run("ara", 0.4f, aim, Vector2.zero);
            yield return Run("atəş (uzun seriya)", 1.6f, fire, Vector2.zero);
            yield return Run("daraq dəyişir", 3f, idle, Vector2.zero, () => { if (pc.Gun.ReloadT <= 0 && pc.Gun.Am.Mag < pc.Gun.Gun.MagSize) pc.Gun.StartReload(m); });
            int magAfterReload = pc.Gun.Am.Mag;
            // the first-person view (the setting): fire, reload with the view-model hands, walk; then back to third person
            pc.SetView(false);
            yield return Run("FPS: atəş", 0.8f, fire, Vector2.zero);
            yield return Run("FPS: nişan alıb atəş", 1.2f, fire, Vector2.zero, () => { var f2 = fire; f2.Aim = true; pc.simulated = f2; });
            yield return Run("FPS: daraq dəyişir", 3f, idle, Vector2.zero, () => { if (pc.Gun.ReloadT <= 0 && pc.Gun.Am.Mag < pc.Gun.Gun.MagSize) pc.Gun.StartReload(m); });
            yield return Run("FPS: yeriyir", 1.5f, fwd, Vector2.zero);
            pc.SetView(true);
            int blasts = 0; pc.Nades.Exploded += _ => blasts++;
            yield return Run("qumbara atır", 0.1f, idle, Vector2.zero, () => { if (pc.Nades.ThrowT <= 0 && pc.Nades.Frags == 3) pc.Nades.StartThrow(false); });
            yield return Run("qumbara uçur, partlayır", 3.6f, idle, new Vector2(0, 1));
            yield return Run("geri dönür, yeriyir", 3f, fwd, new Vector2(20, 0));

            // T5.1: the nearest enemy brought 30 m in front: does he notice, turn, shoot? Then the bot shoots him.
            var dirc = pc.GetComponent<BQ.Gameplay.EnemyDirector>();
            string ai = "düşmən yoxdur";
            if (dirc != null && dirc.Brains.Count > 0)
            {
                BQ.Core.Ai.EnemyBrain e = null; double best = 1e9;
                foreach (var b in dirc.Brains) { double d = (b.X - m.X) * (b.X - m.X) + (b.Z - m.Z) * (b.Z - m.Z); if (!b.Dead && d < best) { best = d; e = b; } }
                double fx = -System.Math.Sin(m.Yaw), fz = -System.Math.Cos(m.Yaw);
                e.X = m.X + fx * 30; e.Z = m.Z + fz * 30; e.Y = w.Ground(e.X, e.Z);
                e.Yaw = e.TargetYaw = System.Math.Atan2(fx, fz);   // facing the player
                int r0 = dirc.RoundsAtPlayer, h0 = dirc.HitsOnPlayer;
                yield return Run("düşmən qarşıda (30 m)", 6f, idle, Vector2.zero);
                string seen = e.State; int rounds = dirc.RoundsAtPlayer - r0, hits = dirc.HitsOnPlayer - h0;
                yield return Run("düşmənə atəş", 3f, fire, Vector2.zero, () =>
                {
                    double dx = e.X - m.X, dz = e.Z - m.Z, dy = e.Y + 1.3 - m.HeadY;
                    m.Yaw = System.Math.Atan2(-dx, -dz); m.Pitch = System.Math.Atan2(dy, System.Math.Sqrt(dx * dx + dz * dz));
                    if (pc.Gun.Am.Mag == 0 && pc.Gun.ReloadT <= 0) pc.Gun.StartReload(m);
                });
                ai = $"{dirc.Brains.Count} düşmən; yaxındakı: {seen}, oyunçuya {rounds} güllə ({hits} dəydi), sonra {(e.Dead ? "öldürüldü" : "sağ qaldı, can " + e.Health.ToString("0"))}";
            }
            Debug.Log($"[BQ-PLAY] AI: {ai}");
            Debug.Log($"[BQ-PLAY] {map}: {frame} kadr, {travelled:0.0} m yol (başlanğıcdan {System.Math.Sqrt((m.X - startX) * (m.X - startX) + (m.Z - startZ) * (m.Z - startZ)):0.0} m), " +
                      $"{shots} atəş, {blasts} partlayış, ən aşağı ayaq − yer {lowest:0.00} m, yerin altında {minAbove} kadr → {dir}");
            Object.Destroy(rt); Object.Destroy(tex);
            Time.captureFramerate = 0;
            Assert.Greater(travelled, 10, "oyunçu yerimədi");
            Assert.Greater(shots, 10, "silah atmadı");
            Assert.AreEqual(0, minAbove, "oyunçu yerin altına düşdü");
            Assert.AreEqual(pc.Gun.Gun.MagSize, magAfterReload, "daraq dəyişmədi");
            Assert.AreEqual(1, blasts, "qumbara partlamadı");
        }
    }
}
