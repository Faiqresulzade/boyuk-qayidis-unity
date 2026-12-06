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

        public const string MoveX = "MoveX", MoveZ = "MoveZ", GroundSpeed = "GroundSpeed";
        /// <summary>When a clip carries no root motion (in place): the gait's usual speed (m/s).</summary>
        static readonly System.Collections.Generic.Dictionary<string, float> DefaultSpeed = new System.Collections.Generic.Dictionary<string, float>
            { { "Walk", 1.6f }, { "Run", 4.3f }, { "Sprint", 6.2f }, { "CrouchWalk", 1.4f } };
        static readonly System.Collections.Generic.Dictionary<string, string> Directional = new System.Collections.Generic.Dictionary<string, string>
            { { "Walk", "walk" }, { "Run", "run" }, { "Sprint", "sprint" }, { "CrouchWalk", "walk crouching" } };
        const float D = .7071f;
        static readonly (string suffix, float x, float z)[] Dirs =
        {
            (" forward", 0, 1), (" forward right", D, D), (" right", 1, 0), (" backward right", D, -D),
            (" backward", 0, -1), (" backward left", -D, -D), (" left", -1, 0), (" forward left", -D, D),
        };

        /// <summary>The third-person action clips (tools/mixamo/fetch_actions.sh → animations/actions/*.fbx).</summary>
        public static AnimationClip ActionClip(string file) =>
            AssetDatabase.LoadAllAssetsAtPath($"{LicensedSetup.Root}/animations/actions/{file}.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));

        public const string ActionSpeed = "ActionSpeed";
        /// <summary>Upper-body actions (layer "Action", the legs keep the gait): state → clip.</summary>
        public static readonly (string state, string clip)[] Actions =
        {
            ("Reload", "aim reload"), ("ReloadWalk", "aim walk reload"), ("ReloadCrouch", "crouch aim reload"),
            ("Grenade", "aim grenade"), ("GrenadeWalk", "aim walk grenade"), ("GrenadeCrouch", "crouch grenade"),
            ("Knife", "knife stab"), ("Holster", "holster shoulder"), ("Unholster", "unholster shoulder"),
        };
        /// <summary>Prone (full body, base layer): state → clip.</summary>
        static readonly (string state, string clip)[] Prone =
        {
            ("ProneIdle", "prone idle"), ("CrouchToProne", "crouch to prone"), ("ProneToCrouch", "prone to crouch"),
            ("ProneReload", "prone reload"), ("ProneGrenade", "prone grenade"), ("DeathProne", "prone death"),
        };

        /// <summary>The upper body (spine up, arms, head) for the action layer.</summary>
        static AvatarMask UpperBody(AnimatorController c)
        {
            var m = new AvatarMask { name = "UpperBody" };
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                m.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head || part == AvatarMaskBodyPart.LeftArm
                    || part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers
                    || part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK);
            }
            AssetDatabase.AddObjectToAsset(m, c);
            return m;
        }

        public static AnimationClip PistolClip(string file) =>
            AssetDatabase.LoadAllAssetsAtPath($"{LicensedSetup.Root}/animations/pistol/{file}.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));

        public static AnimationClip Clip(string file) =>
            AssetDatabase.LoadAllAssetsAtPath($"{LicensedSetup.Root}/animations/rifle/{file}.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));

        /// <summary>Q33 M2: base-layer states added later (an existing controller gets them too): the jump, turning in place,
        /// death from the side. state → clip (animations/rifle), state speed.</summary>
        static readonly (string state, string clip, float speed)[] Extras =
        {
            ("JumpUp", "jump up", 1), ("JumpLoop", "jump loop", 1), ("JumpDown", "jump down", 1.3f),
            ("TurnLeft", "turn 90 left", 1.6f), ("TurnRight", "turn 90 right", 1.6f),
            ("CrouchTurnLeft", "crouching turn 90 left", 2f), ("CrouchTurnRight", "crouching turn 90 right", 2f),
            ("DeathRight", "death from right", 1),
        };
        public const string PoseSpeed = "PoseSpeed";

        /// <summary>The Extras states and the stance-change speed parameter (crouch ↔ prone played over the motor's own
        /// change time), added where missing; true when the controller changed.</summary>
        public static bool AddExtras(AnimatorController c)
        {
            bool changed = false;
            if (!c.parameters.Any(p => p.name == PoseSpeed))
            {
                c.AddParameter(new AnimatorControllerParameter { name = PoseSpeed, type = AnimatorControllerParameterType.Float, defaultFloat = 1 });
                changed = true;
            }
            var layers = c.layers;
            if (!layers[0].iKPass) { layers[0].iKPass = true; c.layers = layers; changed = true; }   // foot IK (TpsBody.OnAnimatorIK)
            var sm = c.layers[0].stateMachine;
            foreach (var (state, file, speed) in Extras)
            {
                if (sm.states.Any(s => s.state.name == state)) continue;
                var clip = Clip(file); if (clip == null) { Debug.LogWarning($"[BQ] animasiya yoxdur: {file}"); continue; }
                var st = sm.AddState(state); st.motion = clip; st.speed = speed; changed = true;
            }
            if (!sm.states.Any(s => s.state.name == "DeathLeft") && Clip("death from right") != null)
            {
                var st = sm.AddState("DeathLeft"); st.motion = Clip("death from right"); st.mirror = true; changed = true;   // hit from the left
            }
            // the pistol held up (action layer, the upper body over the rifle gaits): Mixamo "pistol idle" (looping)
            var act = c.layers.Length > 1 ? c.layers[1].stateMachine : null;
            var pclip = PistolClip("pistol idle");
            if (act != null && pclip != null && !act.states.Any(s => s.state.name == "PistolAim"))
            {
                var st = act.AddState("PistolAim"); st.motion = pclip; changed = true;
            }
            foreach (var cs in sm.states)
                if ((cs.state.name == "CrouchToProne" || cs.state.name == "ProneToCrouch") && !cs.state.speedParameterActive)
                { cs.state.speedParameter = PoseSpeed; cs.state.speedParameterActive = true; changed = true; }
            if (changed) { EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); Debug.Log("[BQ] Animator: tullanma / dönmə / duruş keçidi vəziyyətləri əlavə olundu"); }
            return changed;
        }

        public static RuntimeAnimatorController Controller()
        {
            var have = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            if (have != null) { if (have is AnimatorController ac) AddExtras(ac); return have; }
            if (Clip("idle aiming") == null) return null;
            Directory.CreateDirectory(PlayerSetup.AnimDir);
            var c = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            c.AddParameter(MoveX, AnimatorControllerParameterType.Float); c.AddParameter(MoveZ, AnimatorControllerParameterType.Float);
            c.AddParameter(GroundSpeed, AnimatorControllerParameterType.Float);
            c.AddParameter(ActionSpeed, AnimatorControllerParameterType.Float);
            var speeds = new System.Collections.Generic.List<string>();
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
                    // the feet must not slide: played at (ground speed) / (the forward clip's own speed) — the state's speed
                    // is 1 / clip speed, multiplied by the GroundSpeed parameter (m/s) that the bodies set
                    float v = clip.averageSpeed.magnitude, use = v > .3f ? v : DefaultSpeed[state];
                    s.speed = 1f / use; s.speedParameter = GroundSpeed; s.speedParameterActive = true;
                    speeds.Add($"{state} {v:0.00}{(v > .3f ? "" : $"→{use:0.0}")} m/s");
                }
                else s.motion = clip;
                if (state == "Aim") sm.defaultState = s;
            }
            // T4.2b: prone (base layer: lying, the crawl in four directions — left = the right strafe mirrored)
            int nProne = 0;
            foreach (var (state, file) in Prone)
            {
                var clip = ActionClip(file); if (clip == null) continue;
                var s = sm.AddState(state); s.motion = clip; nProne++;
                if (state == "ProneReload" || state == "ProneGrenade") { s.speedParameter = ActionSpeed; s.speedParameterActive = true; }
            }
            var fwdC = ActionClip("prone crawl forward"); var backC = ActionClip("prone crawl backward"); var sideC = ActionClip("prone strafe right");
            if (fwdC != null)
            {
                var tree = new BlendTree { name = "ProneCrawl", blendType = BlendTreeType.SimpleDirectional2D, blendParameter = MoveX, blendParameterY = MoveZ, useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(tree, c);
                tree.AddChild(fwdC, new Vector2(0, 1));
                if (backC != null) tree.AddChild(backC, new Vector2(0, -1));
                if (sideC != null)
                {
                    tree.AddChild(sideC, new Vector2(1, 0)); tree.AddChild(sideC, new Vector2(-1, 0));
                    var ch = tree.children; ch[ch.Length - 1].mirror = true; tree.children = ch;
                }
                var s = sm.AddState("ProneCrawl"); s.motion = tree;
                float v = fwdC.averageSpeed.magnitude, use = Mathf.Max(v, .25f);   // the clip moves little: the old played the low crawl at ~3x
                s.speed = 1f / use; s.speedParameter = GroundSpeed; s.speedParameterActive = true;
                speeds.Add($"ProneCrawl {v:0.00} m/s");
                nProne++;
            }
            // T4.2b: the action layer — reload / grenade / knife / holster on the upper body over the gait
            var am = new AnimatorStateMachine { name = "Action", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(am, c);
            var empty = am.AddState("Empty"); am.defaultState = empty;
            int nAct = 0;
            foreach (var (state, file) in Actions)
            {
                var clip = ActionClip(file); if (clip == null) continue;
                var s = am.AddState(state); s.motion = clip; s.speedParameter = ActionSpeed; s.speedParameterActive = true; nAct++;
            }
            c.AddLayer(new AnimatorControllerLayer { name = "Action", defaultWeight = 1f, avatarMask = UpperBody(c), stateMachine = am, blendingMode = AnimatorLayerBlendingMode.Override });
            AddExtras(c);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BQ] TPS hərəkət klipləri: {nAct} üst bədən, {nProne} uzanma");
            Debug.Log("[BQ] yeriş sürətləri (klip): " + string.Join(", ", speeds));
            return c;
        }
    }
}
