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
            foreach (var rf in UnityEngine.Object.FindObjectsByType<BQ.World.RainFx>(FindObjectsSortMode.None)) rf.gameObject.SetActive(false);   // the shots bring their own
            foreach (var pl in UnityEngine.Object.FindObjectsByType<BQ.World.PlumeFx>(FindObjectsSortMode.None)) pl.Prewarm();          // the far smoke columns stand
            var cam = new GameObject("ShotCamera").AddComponent<Camera>();
            cam.fieldOfView = (float)(double)mp["fov"]; cam.nearClipPlane = 0.1f; cam.farClipPlane = 4000f;
            var acd = cam.GetUniversalAdditionalCameraData();
            acd.renderPostProcessing = true; acd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.nearClipPlane = 0.04f;
            int n = 0;
            // the first-person view: the Player prefab itself (its world camera + the view-model camera stacked on it)
            var playerPf = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerSetup.PrefabPath);
            var shooter = playerPf != null ? (GameObject)PrefabUtility.InstantiatePrefab(playerPf) : null;
            var pcam = shooter != null ? shooter.GetComponent<BQ.Gameplay.PlayerController>()?.cam : null;
            var rig = shooter != null ? shooter.GetComponentInChildren<BQ.Gameplay.ViewmodelRig>(true) : null;
            // the comparison frames are the old first-person view: the third-person body stays out of them
            var tpsBody = shooter != null ? shooter.GetComponentInChildren<BQ.Gameplay.TpsBody>(true) : null;
            if (tpsBody != null) tpsBody.gameObject.SetActive(false);
            var clip = PlayerSetup.RifleIdleAim();
            if (rig != null && rig.body != null && clip != null) Pose(rig.body, clip, Mathf.Min(0.5f, clip.length * 0.5f));
            Debug.Log($"[BQ-SHOT] FPS: {(rig != null ? $"Player prefab, görünüş kamerası {(rig.vmCam != null ? "var" : "yox")}" : pcam != null ? "Player prefab (silahsız)" : "yox — sadə kamera")}");
            Camera rc = pcam != null ? pcam : cam;
            if (pcam != null) { pcam.fieldOfView = cam.fieldOfView; pcam.nearClipPlane = 0.04f; pcam.farClipPlane = 4000f; }
            // the main mission's rain (old missions 0..1), as at the old frames
            var info = AssetDatabase.LoadAssetAtPath<BQ.Data.MapInfo>($"{MapImporter.MapsDir}/{id}/{id}_Info.asset");
            float rain = info != null ? info.missions.Where(m => m.id == "main").Select(m => m.rain).FirstOrDefault() : 0f;
            if (rain > 0) Debug.Log($"[BQ-SHOT] yağış {rain:0.00}");
            foreach (var p in (JArray)mp["points"])
            {
                string tag = (string)p["tag"];
                rc.transform.position = new Vector3((float)p["x"], (float)p["y"], -(float)p["z"]);
                rc.transform.rotation = Quaternion.Euler(-(float)p["pitch"] * Mathf.Rad2Deg, -(float)p["yaw"] * Mathf.Rad2Deg, 0f);
                if (rig != null)
                {
                    rig.Align();
                    if (n == 0)
                    {
                        var g = rig.gun; var ct = rc.transform;
                        // what stands right in front of the eye (debug: a large dark object filled the start frame)
                        var near = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                            .Where(r => r.enabled && r.gameObject.activeInHierarchy && r.gameObject.layer != BQ.Gameplay.ViewmodelRig.Layer
                                        && (r.bounds.SqrDistance(ct.position + ct.forward * 1.2f) < 1.5f || r.bounds.SqrDistance(ct.position - ct.right * .8f + ct.forward * 1.2f) < 1.5f))
                            .Select(r => $"{r.name}<{(r.transform.parent != null ? r.transform.parent.name : "-")}> {r.bounds.size:F1}").Take(12);
                        Debug.Log("[BQ-SHOT] gözün önündə: " + string.Join("; ", near));
                        // what the upper right of the start frame shows (debug: the Shusha cliff read black)
                        foreach (var sp in new[] { new Vector2(.8f, .7f), new Vector2(.9f, .8f), new Vector2(.7f, .6f) })
                        {
                            var ray = rc.ViewportPointToRay(sp);
                            if (Physics.Raycast(ray, out var hh, 600f))
                            {
                                string what = hh.collider.name;
                                var tc = hh.collider as TerrainCollider;
                                if (tc != null)
                                {
                                    var td = tc.terrainData; var tp = hh.point - tc.transform.position;
                                    int ax = Mathf.Clamp((int)(tp.x / td.size.x * td.alphamapWidth), 0, td.alphamapWidth - 1), az = Mathf.Clamp((int)(tp.z / td.size.z * td.alphamapHeight), 0, td.alphamapHeight - 1);
                                    var a = td.GetAlphamaps(ax, az, 1, 1);
                                    what += " qatlar: " + string.Join(", ", Enumerable.Range(0, td.terrainLayers.Length).Select(i => $"{td.terrainLayers[i].name} {a[0, 0, i]:0.00} tint {td.terrainLayers[i].diffuseRemapMax}"));
                                    what += $" normal {hh.normal:F2}";
                                }
                                Debug.Log($"[BQ-SHOT] baxış {sp}: {hh.distance:0.0} m → {what}");
                            }
                            else Debug.Log($"[BQ-SHOT] baxış {sp}: heç nə (səma)");
                        }
                        Debug.Log($"[BQ-SHOT] FPS: lülə ucu kamerada {ct.InverseTransformPoint(rig.muzzle.position):F3}, " +
                                  $"lülə istiqaməti {ct.InverseTransformDirection(g.forward):F2}, qollar {(rig.body != null ? rig.body.GetComponentsInChildren<SkinnedMeshRenderer>().Count(r => r.enabled) : rig.GetComponentsInChildren<SkinnedMeshRenderer>().Length)} renderer");
                    }
                }
                Texture2D tex;
                var rainGo = FxBuilder.RainAt(rc, rain);
                tex = Render(rc);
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
            var pts = (JArray)mp["points"];
            if (pts.Count > 4) n += FireTest(id, rc, rig, (JObject)pts[4]);
            if (shooter != null) UnityEngine.Object.DestroyImmediate(shooter);
            var p0 = (JObject)pts[0];
            cam.transform.position = new Vector3((float)p0["x"], (float)p0["y"], -(float)p0["z"]);
            cam.transform.rotation = Quaternion.Euler(-(float)p0["pitch"] * Mathf.Rad2Deg, -(float)p0["yaw"] * Mathf.Rad2Deg, 0f);
            n += Lineup(id, cam, p0);
            UnityEngine.Object.DestroyImmediate(cam.gameObject);
            return n;
        }

        /// <summary>Bullet impacts (T4.4 check): 14 shots with a small spread from a stage point (a wall in front), the
        /// impact effects 0.12 s later and the holes, through the first-person view.</summary>
        static int FireTest(string id, Camera rc, BQ.Gameplay.ViewmodelRig rig, JObject p)
        {
            var fxPf = AssetDatabase.LoadAssetAtPath<GameObject>(FxBuilder.ImpactPrefabPath);
            if (fxPf == null) return 0;
            var fxGo = (GameObject)PrefabUtility.InstantiatePrefab(fxPf);
            var fx = fxGo.GetComponent<BQ.Gameplay.ShotFx>();
            rc.transform.position = new Vector3((float)p["x"], (float)p["y"], -(float)p["z"]);
            rc.transform.rotation = Quaternion.Euler(-(float)p["pitch"] * Mathf.Rad2Deg, -(float)p["yaw"] * Mathf.Rad2Deg, 0f);
            if (rig != null) rig.Align();
            var t = rc.transform; var rnd = new System.Random(7); var hits = new System.Collections.Generic.List<string>();
            var csPf = AssetDatabase.LoadAssetAtPath<GameObject>(FxBuilder.CasingPrefabPath);
            var csGo = csPf != null ? (GameObject)PrefabUtility.InstantiatePrefab(csPf) : null;
            var cs = csGo != null ? csGo.GetComponent<BQ.Gameplay.CasingFx>() : null;
            UnityEngine.Random.InitState(7);
            for (int i = 0; i < 14; i++)
            {
                if (cs != null) { cs.Eject(t, Vector3.zero); for (int k = 0; k < 4; k++) cs.Step(.092f / 4); }   // the AK's rate: a case every 0.092 s
                var dir = (t.forward + t.right * (float)(rnd.NextDouble() - .5) * .16f + t.up * (float)(rnd.NextDouble() - .5) * .1f - t.up * .03f).normalized;
                if (Physics.Raycast(t.position, dir, out var h, 300f, ~(1 << BQ.Gameplay.ViewmodelRig.Layer), QueryTriggerInteraction.Ignore))
                {
                    string surf = BQ.Gameplay.ShotFx.SurfaceOf(h.collider);
                    fx.Play(h.point, h.normal, surf);
                    hits.Add($"{surf}@{h.distance:0.0}m");
                }
            }
            foreach (var ps in fxGo.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(0.12f, false, false);
            var tex = Render(rc);
            File.WriteAllBytes($"{OutDir}/{id}_fire.jpg", tex.EncodeToJPG(88));
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(fxGo);
            if (csGo != null) UnityEngine.Object.DestroyImmediate(csGo);
            Debug.Log($"[BQ-SHOT] {OutDir}/{id}_fire.jpg — {hits.Count}/14 dəydi: {string.Join(", ", hits)}");
            return 1;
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
