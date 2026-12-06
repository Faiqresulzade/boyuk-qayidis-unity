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

        [UnityTest, Timeout(3000000)]   // 50 min: the CI renders in software (xvfb) — the Füzuli lab ran past 15 min in run 54
        public IEnumerator Fuzuli_PlayerLab() => Lab("fuzuli");

        /// <summary>Q33 M4: the same scenes in Şuşa's streets — walls by the camera, steps and slopes under the feet.</summary>
        [UnityTest, Timeout(3000000)]   // 50 min: the CI renders in software (xvfb) — the Füzuli lab ran past 15 min in run 54
        public IEnumerator Shusha_PlayerLab() => Lab("shusha");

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
            pc.UiForCapture();   // the HUD in the frames (an overlay canvas is not in a camera texture)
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
                    // prone: from above (at .35 m the grass hides him); crouched: a little higher
                    var off = m.ProneT > .5 ? new Vector3(0, 1.6f, -2.6f) : m.CrouchT > .5 ? new Vector3(0, .5f, -3.2f) : new Vector3(0, .2f, -3.4f);
                    lc.transform.position = target + Quaternion.Euler(0, yaw, 0) * off;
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
            yield return Run("yerində dönür (sağa)", 2f, idle, new Vector2(6, 0));
            yield return Run("yerində dönür (sola)", 2f, idle, new Vector2(-6, 0));
            int jf = 0;
            yield return Run("tullanır", 1.6f, idle, Vector2.zero, () => { var j = idle; j.Jump = jf++ < 3; pc.simulated = j; });
            jf = 0;
            yield return Run("irəli tullanır", 1.6f, Go(1, 0), Vector2.zero, () => { var j = Go(1, 0); j.Jump = jf++ < 3; pc.simulated = j; });
            yield return Run("sola əyilir (Q)", 1.2f, idle, Vector2.zero, () => m.Lean = -1);
            yield return Run("sağa əyilir (E)", 1.2f, idle, Vector2.zero, () => m.Lean = 1);
            m.Lean = 0;
            float pt = 0;
            yield return Run("yuxarı / aşağı baxır", 3f, idle, Vector2.zero, () => { pt += 1f / 30f; m.Pitch = .9 * Mathf.Sin(pt * Mathf.PI * 2 / 3f); });
            m.Pitch = 0;
            yield return Run("qobur (X)", 1.5f, idle, Vector2.zero, () => { if (!m.Holstered && pc.Gun.SwitchT <= 0) pc.Gun.SetHolster(m, true); });
            yield return Run("qoburla yeriyir", 1.5f, Go(1, 0), Vector2.zero);
            pc.Gun.SetHolster(m, false);
            yield return Run("tapança (2)", 2f, idle, Vector2.zero, () => { if (pc.Gun.Wi != 1 && pc.Gun.SwitchT <= 0) pc.Gun.SwitchTo(m, 1); });
            yield return Run("tapança ilə yeriyir", 1.5f, Go(1, 0), Vector2.zero);
            yield return Run("tüfəngə qayıdır (1)", 1.5f, idle, Vector2.zero, () => { if (pc.Gun.Wi != 0 && pc.Gun.SwitchT <= 0) pc.Gun.SwitchTo(m, 0); });
            var hip = idle; hip.Fire = true;
            yield return Run("nişansız atəş", 1.5f, hip, Vector2.zero);
            yield return Run("daraq dəyişir", 3.2f, idle, Vector2.zero, () => { if (pc.Gun.ReloadT <= 0 && pc.Gun.Am.Mag < pc.Gun.Gun.MagSize) pc.Gun.StartReload(m); });
            yield return Run("yeriyərək daraq", 3f, Go(1, 0), Vector2.zero, () => { if (pc.Gun.Am.Mag > 0 && pc.Gun.ReloadT <= 0 && pc.Gun.Am.Mag == pc.Gun.Gun.MagSize) pc.Gun.Am.Mag -= 5; if (pc.Gun.ReloadT <= 0 && pc.Gun.Am.Mag < pc.Gun.Gun.MagSize) pc.Gun.StartReload(m); });
            yield return Run("qumbara atır", 1.8f, idle, new Vector2(0, -1), () => { if (pc.Nades.ThrowT <= 0 && pc.Nades.Frags == 3) pc.Nades.StartThrow(false); });
            m.Pitch = 0;   // the throw looked up: level again (the rest was filmed at the sky)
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
            yield return Run("TPS: yenə durur", 1f, idle, Vector2.zero);
            m.InvulnUntil = -1;
            yield return Run("ölür", 3f, idle, Vector2.zero, () => { if (!m.Dead) m.TakeDamage(1000); });
            Debug.Log($"[BQ-PLAY] laboratoriya {map}: {log}");
            Object.Destroy(rtA); Object.Destroy(rtB); Object.Destroy(tex); Object.Destroy(lc.gameObject);
            Time.captureFramerate = 0;
        }
    }
}
