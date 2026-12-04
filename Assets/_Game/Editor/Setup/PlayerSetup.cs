// T4.2 — the Player prefab: PlayerController + camera (URP, post-processing on) + the first-person body (our soldier with
// the rifle idle-aim controller, AK-74M in the hands). Needs the licensed assets (Char_soldier_az, Weapon_ak74m, the
// rifle clips); without them the prefab is the controller + camera only (still playable).
using System.IO;
using System.Linq;
using BQ.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BQ.EditorTools
{
    public static class PlayerSetup
    {
        public const string PrefabPath = "Assets/_Game/Prefabs/Player.prefab";
        public const string AnimDir = "Assets/_Game/Art/Animation";

        /// <summary>An Animator controller with one looping state on a clip (cached by name).</summary>
        public static AnimatorController SingleClip(string name, AnimationClip clip)
        {
            Directory.CreateDirectory(AnimDir);
            string path = $"{AnimDir}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            var c = AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);
            return c;
        }

        public static GameObject BuildPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            var root = new GameObject("Player");
            var pc = root.AddComponent<PlayerController>();
            var camGo = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            var cam = camGo.GetComponent<Camera>();
            cam.nearClipPlane = 0.04f; cam.farClipPlane = 4000f; cam.fieldOfView = 67.7f;
            var acd = cam.GetUniversalAdditionalCameraData();
            acd.renderPostProcessing = true; acd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            pc.cam = cam;

            GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{LicensedSetup.PrefabDir}/{n}.prefab");
            var bodyPf = P("Char_soldier_az") ?? P("Char_soldier_olive"); var gunPf = P("Weapon_ak74m");
            var clip = AssetDatabase.LoadAllAssetsAtPath(LicensedSetup.Root + "/animations/rifle/idle aiming.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));
            string note = "kamera + idarə";
            if (bodyPf != null && clip != null)
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(bodyPf);
                body.name = "Body";
                body.transform.SetParent(root.transform, false);
                var an = body.GetComponent<Animator>();
                an.runtimeAnimatorController = SingleClip("FP_RifleIdleAim", clip);
                an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.applyRootMotion = false;
                var fp = body.AddComponent<FirstPersonBody>();
                fp.player = pc; fp.animator = an;
                if (gunPf != null)
                {
                    var gun = (GameObject)PrefabUtility.InstantiatePrefab(gunPf);
                    gun.transform.SetParent(body.transform, false);
                    fp.gun = gun.transform;
                }
                note = $"bədən {bodyPf.name}, silah {(gunPf != null ? gunPf.name : "yox")}, klip {clip.name}";
            }
            var pf = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[BQ] Player prefab: {note}");
            return pf;
        }
    }
}
