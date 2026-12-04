// Map screenshots from the old game's own camera points (data/export/shots/points.json: start + every stage, eye at
// ground + 1.65, the old FOV), side by side with the old game's frame from the same spot (left old, right Unity).
// CI: xvfb-run unity-editor -batchmode -force-glcore -executeMethod BQ.EditorTools.ShotCapture.RunBatch -quit
// Maps: BQ_MAPS (comma list, default shusha). Output: Shots/<map>_<tag>.jpg (2560×720) at the project root.
// Coordinates: old (x, y, z) → Unity (x, y, −z); yaw → −yaw, pitch → −pitch (three.js looks down −Z).
using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BQ.EditorTools
{
    public static class ShotCapture
    {
        const int W = 1280, H = 720;
        public const string OutDir = "Shots";

        [MenuItem("Böyük Qayıdış/Ekran şəkilləri (Shots/)")]
        public static void Run() => Capture();

        public static void RunBatch()
        {
            try { Capture(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Capture()
        {
            Debug.Log($"[BQ-SHOT] GPU: {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsDeviceType} / {SystemInfo.graphicsDeviceVersion}");
            Directory.CreateDirectory(OutDir);
            foreach (var f in Directory.GetFiles(OutDir)) File.Delete(f);
            var pts = JObject.Parse(File.ReadAllText(Path.Combine(DataImporter.ExportDir, "shots", "points.json")));
            string env = Environment.GetEnvironmentVariable("BQ_MAPS");
            var maps = string.IsNullOrWhiteSpace(env) ? new[] { "shusha" } : env.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int n = 0;
            foreach (var id in maps)
            {
                string scene = $"{MapImporter.MapsDir}/{id}/{id}.unity";
                if (!File.Exists(scene)) { Debug.LogWarning("[BQ-SHOT] səhnə yoxdur: " + scene); continue; }
                if (!(pts[id] is JObject mp)) { Debug.LogWarning("[BQ-SHOT] kamera nöqtələri yoxdur: " + id); continue; }
                n += CaptureMap(id, scene, mp);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorUtility.UnloadUnusedAssetsImmediate(); GC.Collect();
            }
            Debug.Log($"[BQ-SHOT] {n} şəkil");
        }

        static int CaptureMap(string id, string scenePath, JObject mp)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (var ml in UnityEngine.Object.FindObjectsByType<BQ.World.MapLighting>(FindObjectsSortMode.None)) ml.Apply();
            // the scene's own player would stand in the start frame: the shots bring their own first-person view
            foreach (var pc in UnityEngine.Object.FindObjectsByType<BQ.Gameplay.PlayerController>(FindObjectsSortMode.None)) pc.gameObject.SetActive(false);
            var cam = new GameObject("ShotCamera").AddComponent<Camera>();
            cam.fieldOfView = (float)(double)mp["fov"]; cam.nearClipPlane = 0.1f; cam.farClipPlane = 4000f;
            var acd = cam.GetUniversalAdditionalCameraData();
            acd.renderPostProcessing = true; acd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.nearClipPlane = 0.04f;
            int n = 0;
            Viewmodel.Load();
            // the main mission's rain (old missions 0..1), as at the old frames
            var info = AssetDatabase.LoadAssetAtPath<BQ.Data.MapInfo>($"{MapImporter.MapsDir}/{id}/{id}_Info.asset");
            float rain = info != null ? info.missions.Where(m => m.id == "main").Select(m => m.rain).FirstOrDefault() : 0f;
            if (rain > 0) Debug.Log($"[BQ-SHOT] yağış {rain:0.00}");
            foreach (var p in (JArray)mp["points"])
            {
                string tag = (string)p["tag"];
                cam.transform.position = new Vector3((float)p["x"], (float)p["y"], -(float)p["z"]);
                cam.transform.rotation = Quaternion.Euler(-(float)p["pitch"] * Mathf.Rad2Deg, -(float)p["yaw"] * Mathf.Rad2Deg, 0f);
                Texture2D tex;
                var rainGo = FxBuilder.RainAt(cam, rain);
                using (var vm = Viewmodel.Ready ? new Viewmodel(cam, n == 0) : null) tex = Render(cam);
                if (rainGo != null) UnityEngine.Object.DestroyImmediate(rainGo);
                string oldPath = Path.Combine(DataImporter.ExportDir, "shots", id, tag + ".jpg");
                var outTex = SideBySide(oldPath, tex);
                if (outTex != tex) Debug.Log($"[BQ-SHOT] luma {id}_{tag}: old={Luma(outTex, 0):0.000} new={Luma(outTex, W):0.000}");
                string path = $"{OutDir}/{id}_{tag}.jpg";
                File.WriteAllBytes(path, outTex.EncodeToJPG(86));
                if (outTex != tex) UnityEngine.Object.DestroyImmediate(outTex);
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("[BQ-SHOT] " + path);
                n++;
            }
            n += Lineup(id, cam, (JObject)((JArray)mp["points"])[0]);
            UnityEngine.Object.DestroyImmediate(cam.gameObject);
            return n;
        }

        /// <summary>First-person view for the shots (T3.9): our soldier (camo) posed with the rifle at the shoulder, eye at the
        /// camera, head hidden, the AK-74M put into the hands (grip in the right palm, handguard toward the left palm).</summary>
        sealed class Viewmodel : IDisposable
        {
            static GameObject bodyPf, gunPf; static AnimationClip clip;
            public static bool Ready => bodyPf != null && gunPf != null && clip != null;
            readonly GameObject body, gun;

            public static void Load()
            {
                GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{LicensedSetup.PrefabDir}/{n}.prefab");
                bodyPf = P("Char_soldier_az") ?? P("Char_soldier_olive"); gunPf = P("Weapon_ak74m");
                clip = AssetDatabase.LoadAllAssetsAtPath(LicensedSetup.Root + "/animations/rifle/idle aiming.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
                Debug.Log($"[BQ-SHOT] FPS görünüş: {(Ready ? $"{bodyPf.name} + {gunPf.name}, {clip.name}" : $"yoxdur (bədən {bodyPf != null}, silah {gunPf != null}, klip {clip != null})")}");
            }

            public Viewmodel(Camera cam, bool log)
            {
                body = (GameObject)PrefabUtility.InstantiatePrefab(bodyPf);
                body.transform.SetPositionAndRotation(cam.transform.position - Vector3.up * 1.6f, Quaternion.Euler(0, cam.transform.eulerAngles.y, 0));
                var an = body.GetComponent<Animator>();
                if (an == null || an.avatar == null || !an.avatar.isHuman) { Debug.LogWarning("[BQ-SHOT] FPS: humanoid avatar yoxdur"); return; }
                if (!Pose(an, clip, Mathf.Min(0.5f, clip.length * 0.5f))) Debug.LogWarning("[BQ-SHOT] FPS: poza tətbiq olunmadı");
                var head = an.GetBoneTransform(HumanBodyBones.Head);
                var eye = head.position + body.transform.up * 0.09f + body.transform.forward * 0.11f;
                body.transform.position += cam.transform.position - eye;
                Vector3 Palm(HumanBodyBones hand, HumanBodyBones mid)
                {
                    var h = an.GetBoneTransform(hand); var m = an.GetBoneTransform(mid);
                    return m != null ? Vector3.Lerp(h.position, m.position, 0.55f) : h.position;
                }
                Vector3 R = Palm(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal), L = Palm(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal);
                gun = (GameObject)PrefabUtility.InstantiatePrefab(gunPf);
                var grip = gun.transform.Find("Grip"); var fore = gun.transform.Find("Fore") ?? gun.transform.Find("Muzzle");
                var dirLocal = (fore.localPosition - grip.localPosition).normalized; var dir = (L - R).normalized;
                var q = Quaternion.FromToRotation(dirLocal, dir);
                var wantUp = Vector3.ProjectOnPlane(body.transform.up, dir).normalized; var up = Vector3.ProjectOnPlane(q * Vector3.up, dir).normalized;
                q = Quaternion.AngleAxis(Vector3.SignedAngle(up, wantUp, dir), dir) * q;
                gun.transform.rotation = q; gun.transform.position = R - q * grip.localPosition;
                head.localScale = Vector3.one * 0.001f;   // no head / helmet in front of the eye
                if (log) Debug.Log($"[BQ-SHOT] FPS: əllər arası {(L - R).magnitude:0.00} m, silah bucağı {Vector3.Angle(dir, cam.transform.forward):0} ° baxışa");
            }

            public void Dispose()
            {
                if (gun != null) UnityEngine.Object.DestroyImmediate(gun);
                if (body != null) UnityEngine.Object.DestroyImmediate(body);
            }
        }

        /// <summary>Poses a humanoid from a humanoid clip at time t without the Animator (works in batch mode, outside play
        /// mode): the clip's muscle curves → HumanPose → HumanPoseHandler. The body stays over the character's origin.</summary>
        public static bool Pose(Animator an, AnimationClip clip, float t)
        {
            if (an == null || an.avatar == null || !an.avatar.isHuman || clip == null) return false;
            var handler = new HumanPoseHandler(an.avatar, an.transform);
            var pose = new HumanPose(); handler.GetHumanPose(ref pose);
            var names = HumanTrait.MuscleName;
            var idx = new System.Collections.Generic.Dictionary<string, int>();
            for (int i = 0; i < names.Length; i++) idx[names[i]] = i;
            int set = 0; Vector3 bp = pose.bodyPosition; var bq = pose.bodyRotation;
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                if (b.type != typeof(Animator)) continue;
                var curve = AnimationUtility.GetEditorCurve(clip, b); if (curve == null) continue;
                float v = curve.Evaluate(t); string p = b.propertyName;
                if (p == "RootT.y") { bp.y = v; continue; }
                if (p.StartsWith("RootT.")) continue;                       // stay over the origin (x, z)
                if (p == "RootQ.x") { bq.x = v; continue; } if (p == "RootQ.y") { bq.y = v; continue; }
                if (p == "RootQ.z") { bq.z = v; continue; } if (p == "RootQ.w") { bq.w = v; continue; }
                string m = p.Replace("LeftHand.", "Left ").Replace("RightHand.", "Right ").Replace('.', ' ');
                if (idx.TryGetValue(m, out int k)) { pose.muscles[k] = v; set++; }
            }
            pose.bodyPosition = new Vector3(0, bp.y, 0); pose.bodyRotation = Quaternion.Normalize(bq);
            handler.SetHumanPose(ref pose);
            handler.Dispose();
            return set > 20;
        }

        /// <summary>The licensed characters in a row in front of the start camera, posed with the rifle idle (T3.9 check).</summary>
        static int Lineup(string id, Camera cam, JObject p)
        {
            var prefabs = Directory.Exists(LicensedSetup.PrefabDir)
                ? Directory.GetFiles(LicensedSetup.PrefabDir, "Char_*.prefab").OrderBy(f => f).Select(f => AssetDatabase.LoadAssetAtPath<GameObject>(f.Replace('\\', '/'))).Where(g => g != null).ToList()
                : new System.Collections.Generic.List<GameObject>();
            if (prefabs.Count == 0) return 0;
            var clip = AssetDatabase.LoadAllAssetsAtPath(LicensedSetup.Root + "/animations/rifle/idle aiming.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"))
                ?? AssetDatabase.LoadAllAssetsAtPath(LicensedSetup.Root + "/animations/rifle/idle.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
            var t = cam.transform;
            var fwd = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized; var right = Vector3.Cross(Vector3.up, fwd);
            var made = new System.Collections.Generic.List<GameObject>();
            var diag = new System.Collections.Generic.List<string>();
            {
                for (int i = 0; i < prefabs.Count; i++)
                {
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i]);
                    var pos = t.position + fwd * 4.5f + right * ((i - (prefabs.Count - 1) / 2f) * 1.1f);
                    pos.y = GroundY(pos);
                    g.transform.position = pos; g.transform.rotation = Quaternion.LookRotation(-fwd, Vector3.up);
                    var an = g.GetComponent<Animator>();
                    diag.Add($"{g.name.Replace("Char_", "")}: " + (an == null ? "animator yox" : an.avatar == null ? "avatar yox"
                        : (an.avatar.isHuman ? "human" : "generic") + (an.avatar.isValid ? "" : " (etibarsız)")));
                    if (an != null && clip != null) diag[diag.Count - 1] += Pose(an, clip, Mathf.Min(0.5f, clip.length * 0.5f)) ? "" : " (poza yox)";
                    made.Add(g);
                }
                var tex = Render(cam);
                File.WriteAllBytes($"{OutDir}/{id}_lineup.jpg", tex.EncodeToJPG(88));
                UnityEngine.Object.DestroyImmediate(tex);
            }
            foreach (var g in made) UnityEngine.Object.DestroyImmediate(g);
            Debug.Log($"[BQ-SHOT] {OutDir}/{id}_lineup.jpg ({prefabs.Count} personaj, klip: {(clip != null ? $"{clip.name} human={clip.isHumanMotion} {clip.length:0.00}s" : "yox")}; {string.Join(", ", diag)})");
            return 1;
        }

        static float GroundY(Vector3 p)
        {
            var t = Terrain.activeTerrain;
            if (t != null) return t.SampleHeight(p) + t.transform.position.y;
            return Physics.Raycast(p + Vector3.up * 50, Vector3.down, out var h, 200) ? h.point.y : p.y - 1.65f;
        }

        static Texture2D Render(Camera cam)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            cam.targetTexture = rt;
            cam.Render(); cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
            return tex;
        }

        /// <summary>Mean luminance (sRGB values, Rec.709 weights) of one half, sampled on a 64×36 grid — for matching the light.</summary>
        static float Luma(Texture2D t, int x0)
        {
            double s = 0; int n = 0;
            for (int j = 0; j < 36; j++)
                for (int i = 0; i < 64; i++)
                {
                    var c = t.GetPixel(x0 + (int)((i + .5f) * W / 64), (int)((j + .5f) * H / 36));
                    s += .2126 * c.r + .7152 * c.g + .0722 * c.b; n++;
                }
            return (float)(s / n);
        }

        /// <summary>Old frame on the left, the Unity frame on the right; just the Unity frame when the old one is missing.</summary>
        static Texture2D SideBySide(string oldPath, Texture2D now)
        {
            if (!File.Exists(oldPath)) return now;
            var old = new Texture2D(2, 2);
            if (!old.LoadImage(File.ReadAllBytes(oldPath))) return now;
            var o = new Texture2D(W * 2, H, TextureFormat.RGB24, false);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    px[y * W + x] = old.GetPixelBilinear((x + .5f) / W, (y + .5f) / H);
            o.SetPixels32(0, 0, W, H, px);
            o.SetPixels32(W, 0, W, H, now.GetPixels32());
            o.Apply();
            UnityEngine.Object.DestroyImmediate(old);
            return o;
        }
    }
}
