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

        public const string MoveX = "MoveX", MoveZ = "MoveZ";
        static readonly System.Collections.Generic.Dictionary<string, string> Directional = new System.Collections.Generic.Dictionary<string, string>
            { { "Walk", "walk" }, { "Run", "run" }, { "Sprint", "sprint" }, { "CrouchWalk", "walk crouching" } };
        const float D = .7071f;
        static readonly (string suffix, float x, float z)[] Dirs =
        {
            (" forward", 0, 1), (" forward right", D, D), (" right", 1, 0), (" backward right", D, -D),
            (" backward", 0, -1), (" backward left", -D, -D), (" left", -1, 0), (" forward left", -D, D),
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
            c.AddParameter(MoveX, AnimatorControllerParameterType.Float); c.AddParameter(MoveZ, AnimatorControllerParameterType.Float);
            var sm = c.layers[0].stateMachine;
            foreach (var (state, file) in States)
            {
                var clip = Clip(file); if (clip == null) { Debug.LogWarning($"[BQ] düşmən animasiyası yoxdur: {file}"); continue; }
                var s = sm.AddState(state);
                // moving: the eight directions of the gait blended by the body-relative move direction (a soldier strafing or
                // backing off while facing the player steps that way instead of sliding on a forward walk)
                if (Directional.TryGetValue(state, out var stem))
                {
                    var tree = new BlendTree { name = state, blendType = BlendTreeType.SimpleDirectional2D, blendParameter = MoveX, blendParameterY = MoveZ, useAutomaticThresholds = false };
                    AssetDatabase.AddObjectToAsset(tree, c);
                    int k = 0;
                    foreach (var (suffix, x, z) in Dirs)
                    {
                        var dc = Clip(stem + suffix);
                        if (dc == null) continue;
                        tree.AddChild(dc, new Vector2(x, z)); k++;
                    }
                    s.motion = k > 0 ? (Motion)tree : clip;
                }
                else s.motion = clip;
                if (state == "Aim") sm.defaultState = s;
            }
            AssetDatabase.SaveAssets();
            return c;
        }
    }
}
