// Q33 — the player lab: the player alone, in daylight (Füzuli), every stance and action one after another, filmed twice
// side by side: left the game's own camera, right a close camera circling the soldier (3.4 m, chest height). The
// frames go to Shots/play/lab_<map>/ (the CI makes play_lab_<map>.mp4): the gaits, the hold, the reload / grenade / knife
// clips, prone, then the first-person arms. Quicker to judge than the mission tour.
using System.Collections;
using System.IO;
using BQ.Core.Player;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class PlayerLab
    {
        const int W = 960, H = 540;

        [UnityTest, Timeout(900000)]
        public IEnumerator Fuzuli_PlayerLab() => Lab("fuzuli");

        IEnumerator Lab(string map)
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
            foreach (var so in Object.FindObjectsByType<Soldier>(FindObjectsSortMode.None)) so.gameObject.SetActive(false);   // alone
            yield return null;
            Assert.IsTrue(pc.Spawned, "oyunçu yerləşmədi");
            pc.SetView(true);
            var m = pc.Motor; m.InvulnUntil = 1e9;
            string dir = $"Shots/play/lab_{map}"; Directory.CreateDirectory(dir);
            foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
            var rtA = new RenderTexture(W, H, 24); var rtB = new RenderTexture(W, H, 24);
            var tex = new Texture2D(W * 2, H, TextureFormat.RGB24, false);
            var lc = new GameObject("LabCamera").AddComponent<Camera>();
            lc.fieldOfView = 42; lc.nearClipPlane = .05f; lc.farClipPlane = 600; lc.enabled = false;
            lc.cullingMask &= ~(1 << ViewmodelRig.Layer);
            int frame = 0; float orbit = 0;
            string log = "";

            IEnumerator Run(string name, float secs, MotorInput inp, Vector2 look, System.Action each = null)
            {
                int n = Mathf.RoundToInt(secs * 30);
                for (int i = 0; i < n; i++)
                {
                    pc.simulated = inp; pc.simulatedLook = look; each?.Invoke();
                    yield return null;
                    orbit += 24f / 30f;
                    var target = MapRuntime.ToUnity(m.X, m.Y, m.Z) + Vector3.up * (m.ProneT > .5 ? .35f : m.CrouchT > .5 ? .8f : 1.05f);
                    float yaw = (float)(-m.Yaw * Mathf.Rad2Deg) + 120f + orbit;
                    lc.transform.position = target + Quaternion.Euler(0, yaw, 0) * new Vector3(0, .2f, -3.4f);
                    lc.transform.LookAt(target);
                    if (frame % 2 == 0)
                    {
                        var cam = pc.cam; var prev = cam.targetTexture;
                        cam.targetTexture = rtA; cam.Render(); cam.targetTexture = prev;
                        lc.targetTexture = rtB; lc.Render();
                        var a = RenderTexture.active;
                        RenderTexture.active = rtA; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                        RenderTexture.active = rtB; tex.ReadPixels(new Rect(0, 0, W, H), W, 0);
                        tex.Apply(); RenderTexture.active = a;
                        File.WriteAllBytes($"{dir}/f_{frame / 2:0000}.jpg", tex.EncodeToJPG(82));
                    }
                    frame++;
                }
                log += $"{name} ({secs:0.0}s, kadr {frame / 2}); ";
            }

            var idle = new MotorInput { CanAim = true, CanFire = true };
            MotorInput Go(double fwd, double right, bool sprint = false) => new MotorInput { Forward = fwd, Right = right, Sprint = sprint, CanAim = true, CanFire = true };
            yield return Run("durur", 1.5f, idle, Vector2.zero);
            yield return Run("irəli yeriyir", 2.5f, Go(1, 0), Vector2.zero);
            yield return Run("sola addımlayır", 2f, Go(0, -1), Vector2.zero);
            yield return Run("sağa addımlayır", 2f, Go(0, 1), Vector2.zero);
            yield return Run("geri yeriyir", 2f, Go(-1, 0), Vector2.zero);
            yield return Run("qaçır (sprint)", 2.5f, Go(1, 0, true), new Vector2(3, 0));
            yield return Run("çöməlib durur", 1.2f, idle, Vector2.zero, () => m.Crouch = true);
            yield return Run("çöməlib yeriyir", 2f, Go(1, 0), Vector2.zero, () => m.Crouch = true);
            m.Crouch = false;
            yield return Run("uzanır", 2f, idle, Vector2.zero, () => m.Prone = true);
            yield return Run("sürünür", 2.5f, Go(1, 0), Vector2.zero, () => m.Prone = true);
            m.Prone = false;
            yield return Run("qalxır", 1.2f, idle, Vector2.zero);
            var hip = idle; hip.Fire = true;
            yield return Run("nişansız atəş", 1.5f, hip, Vector2.zero);
            yield return Run("daraq dəyişir", 3.2f, idle, Vector2.zero, () => { if (pc.Gun.ReloadT <= 0 && pc.Gun.Am.Mag < pc.Gun.Gun.MagSize) pc.Gun.StartReload(m); });
            yield return Run("yeriyərək daraq", 3f, Go(1, 0), Vector2.zero, () => { if (pc.Gun.Am.Mag > 0 && pc.Gun.ReloadT <= 0 && pc.Gun.Am.Mag == pc.Gun.Gun.MagSize) pc.Gun.Am.Mag -= 5; if (pc.Gun.ReloadT <= 0 && pc.Gun.Am.Mag < pc.Gun.Gun.MagSize) pc.Gun.StartReload(m); });
            yield return Run("qumbara atır", 1.8f, idle, new Vector2(0, -1), () => { if (pc.Nades.ThrowT <= 0 && pc.Nades.Frags == 3) pc.Nades.StartThrow(false); });
            yield return Run("bıçaq", 1.2f, idle, Vector2.zero, () => { if (pc.knifeT <= 0 && frame < 99999) pc.Melee(); });
            var aim = idle; aim.Aim = true; var aimFire = aim; aimFire.Fire = true;
            yield return Run("nişan alıb atəş", 2f, aimFire, Vector2.zero);
            pc.SetView(false);
            yield return Run("FPS: durur", 1.5f, idle, new Vector2(4, 0));
            yield return Run("FPS: yeriyir", 2f, Go(1, 0), Vector2.zero);
            yield return Run("FPS: qaçır", 1.5f, Go(1, 0, true), Vector2.zero);
            yield return Run("FPS: atəş", 1.2f, hip, Vector2.zero);
            yield return Run("FPS: nişan", 2f, aimFire, Vector2.zero);
            yield return Run("FPS: daraq", 3.2f, idle, Vector2.zero, () => { if (pc.Gun.ReloadT <= 0 && pc.Gun.Am.Mag < pc.Gun.Gun.MagSize) pc.Gun.StartReload(m); });
            pc.SetView(true);
            Debug.Log($"[BQ-PLAY] laboratoriya {map}: {log}");
            Object.Destroy(rtA); Object.Destroy(rtB); Object.Destroy(tex); Object.Destroy(lc.gameObject);
            Time.captureFramerate = 0;
        }
    }
}
