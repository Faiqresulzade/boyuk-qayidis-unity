// T5.1 — the enemy soldier's Animator controller: one state per pose the AI asks for (Gameplay/Soldier crossfades by name),
// Mixamo rifle clips from the licensed set. Root motion off: the brain moves the body.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BQ.EditorTools
{
    public static class EnemySetup
    {
        public const string ControllerPath = PlayerSetup.AnimDir + "/Enemy.controller";

        /// <summary>state name → clip file (animations/rifle/*.fbx)</summary>
        static readonly (string state, string clip)[] States =
        {
            ("Idle", "idle"), ("Aim", "idle aiming"), ("CrouchAim", "idle crouching aiming"), ("Crouch", "idle crouching"),
            ("Walk", "walk forward"), ("Run", "run forward"), ("Sprint", "sprint forward"), ("CrouchWalk", "walk crouching forward"),
            ("DeathFront", "death from the front"), ("DeathBack", "death from the back"), ("DeathHead", "death from front headshot"),
        };

        public static AnimationClip Clip(string file) =>
            AssetDatabase.LoadAllAssetsAtPath($"{LicensedSetup.Root}/animations/rifle/{file}.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));

        public static RuntimeAnimatorController Controller()
        {
            var have = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (have != null) return have;
            if (Clip("idle aiming") == null) return null;
            Directory.CreateDirectory(PlayerSetup.AnimDir);
            var c = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = c.layers[0].stateMachine;
            foreach (var (state, file) in States)
            {
                var clip = Clip(file); if (clip == null) { Debug.LogWarning($"[BQ] düşmən animasiyası yoxdur: {file}"); continue; }
                var s = sm.AddState(state); s.motion = clip;
                if (state == "Aim") sm.defaultState = s;
            }
            AssetDatabase.SaveAssets();
            return c;
        }
    }
}
