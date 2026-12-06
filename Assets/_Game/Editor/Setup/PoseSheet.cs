// Q33 — a quick look at the third-person soldier's pose without play mode: the Player prefab in a hidden preview scene
// (the open scene is not touched), posed from humanoid clips (ShotCapture.Pose), GunHold applied (aim, pitch, left hand),
// each pose filmed from the side, the front and over the right shoulder (the TPS camera) → one contact sheet PNG.
// Menu: BQ → Lab → Pose sheet (Temp/poselab/pose_sheet.png). From code: PoseSheet.Render(file, entries).
// Also prints each pose's barrel yaw / pitch in the body's frame (0 / the asked pitch = the rifle points where it shoots).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BQ.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BQ.EditorTools
{
    public static class PoseSheet
    {
        public struct Entry
        {
            public string clip; public float t, pitch, aim, weight, aimPitch, support, stab, lower;
            public Entry(string clip, float t = .25f, float pitch = 0, float aim = 1, float weight = 1, float aimPitch = 1, float support = 0, float stab = -1, float lower = 0)
            { this.clip = clip; this.t = t; this.pitch = pitch; this.aim = aim; this.weight = weight; this.aimPitch = aimPitch; this.support = support; this.stab = stab; this.lower = lower; }
        }

        public static readonly Entry[] Default =
        {
            new Entry("idle aiming"), new Entry("walk forward"), new Entry("run forward"), new Entry("walk left"),
            new Entry("idle crouching aiming"), new Entry("walk crouching forward"),
            new Entry("idle aiming", pitch: .6f), new Entry("idle aiming", pitch: -.6f),
        };

        [MenuItem("BQ/Lab/Pose sheet")]
        static void Menu()
        {
            var report = Render("Temp/poselab/pose_sheet.png", Default);
            Debug.Log("[BQ-POSE] Temp/poselab/pose_sheet.png\n" + report);
            EditorUtility.RevealInFinder("Temp/poselab/pose_sheet.png");
        }

        static List<AnimationClip> clips;
        public static AnimationClip Clip(string name)
        {
            clips ??= AssetDatabase.FindAssets("t:AnimationClip", new[] { LicensedSetup.Root })
                .SelectMany(g => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)).OfType<AnimationClip>())
                .Where(c => !c.name.StartsWith("__")).ToList();
            return clips.FirstOrDefault(c => c.name == name);
        }

        /// <summary>Renders the entries (columns) × 3 views (rows) into <paramref name="file"/>; returns the barrel angles.</summary>
        public static string Render(string file, IList<Entry> entries, int tileW = 360, int tileH = 440)
        {
            var report = new StringBuilder();
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player.prefab");
            if (pf == null) return "Player.prefab yoxdur";
            var scene = EditorSceneManager.NewPreviewScene();
            var rt = new RenderTexture(tileW, tileH, 24);
            var sheet = new Texture2D(tileW * entries.Count, tileH * 3, TextureFormat.RGB24, false);
            var tile = new Texture2D(tileW, tileH, TextureFormat.RGB24, false);
            try
            {
                var p = (GameObject)PrefabUtility.InstantiatePrefab(pf, scene);
                foreach (var n in new[] { "FpsArms", "Camera", "Touch" }) { var c = p.transform.Find(n); if (c != null) c.gameObject.SetActive(false); }
                var tb = p.GetComponentInChildren<TpsBody>(true);
                if (tb == null || tb.an == null || tb.hold == null) return "TPS bədəni yoxdur (lisenziyalı assetlər?)";
                var an = tb.an; var hold = tb.hold; var body = tb.transform;
                an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                // the skin matrices are cached once per editor frame: without this a render shows the bones as the pose
                // sampler left them, before GunHold's spine turn and left-hand IK
                foreach (var smr in p.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.forceMatrixRecalculationPerRender = true;

                var sun = new GameObject("Sun").AddComponent<Light>(); SceneManager.MoveGameObjectToScene(sun.gameObject, scene);
                sun.type = LightType.Directional; sun.intensity = 1.6f; sun.transform.rotation = Quaternion.Euler(40, -30, 0);
                var fill = new GameObject("Fill").AddComponent<Light>(); SceneManager.MoveGameObjectToScene(fill.gameObject, scene);
                fill.type = LightType.Directional; fill.intensity = .6f; fill.transform.rotation = Quaternion.Euler(20, 150, 0);
                var camGo = new GameObject("PoseCam"); SceneManager.MoveGameObjectToScene(camGo, scene);
                var cam = camGo.AddComponent<Camera>();
                cam.scene = scene; cam.fieldOfView = 30; cam.nearClipPlane = .05f; cam.targetTexture = rt;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.55f, .6f, .65f);

                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i]; var clip = Clip(e.clip);
                    if (clip == null) { report.AppendLine($"{e.clip}: klip yoxdur"); continue; }
                    ShotCapture.Pose(an, clip, clip.length * e.t);
                    body.localPosition = Vector3.zero; body.localRotation = Quaternion.identity;
                    hold.weight = e.weight; hold.aim = e.aim; hold.pitch = e.pitch; hold.aimPitch = e.aimPitch; hold.support = e.support; hold.stab = e.stab; hold.lower = e.lower; hold.lean = 0; hold.aimYaw = 0; hold.reload = default;
                    hold.reload.Hand.R = Quaternion.identity; hold.reload.Mag.R = Quaternion.identity; hold.reload.MagVisible = true;
                    hold.Apply();
                    var a = hold.BarrelAngles();
                    float lErr = (an.GetBoneTransform(HumanBodyBones.LeftHand).position - hold.gun.TransformPoint(hold.leftPos)).magnitude;
                    report.AppendLine($"{e.clip} @{e.t:F2} pitch {e.pitch * Mathf.Rad2Deg:F0}° aim {e.aim:F1}: lülə yaw {a.x:F1}° pitch {a.y:F1}°, sol əl {lErr * 100:F1} sm");
                    var chest = an.GetBoneTransform(HumanBodyBones.Chest).position;
                    for (int v = 0; v < 3; v++)
                    {
                        Vector3 pos, look = chest + Vector3.down * .15f;
                        if (v == 0) pos = chest + new Vector3(1, .1f, 0).normalized * 3.2f;                   // the right side
                        else if (v == 1) pos = chest + new Vector3(-.5f, .15f, 1).normalized * 3.2f;          // front left
                        else { pos = chest + new Vector3(.5f, .3f, -2.2f); look = chest + new Vector3(0, .1f, 4); }   // over the shoulder
                        camGo.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                        cam.Render();
                        RenderTexture.active = rt; tile.ReadPixels(new Rect(0, 0, tileW, tileH), 0, 0); tile.Apply();
                        sheet.SetPixels(i * tileW, (2 - v) * tileH, tileW, tileH, tile.GetPixels());
                    }
                }
                RenderTexture.active = null;
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllBytes(file, sheet.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = null;
                EditorSceneManager.ClosePreviewScene(scene);
                Object.DestroyImmediate(rt); Object.DestroyImmediate(sheet); Object.DestroyImmediate(tile);
            }
            return report.ToString();
        }
    }
}
