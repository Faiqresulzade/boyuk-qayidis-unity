// T4.2 — the Player prefab: PlayerController + the world camera (URP) + the first-person view model (ViewmodelRig):
// our soldier's arms (an arms-only copy of the model, its own camera stacked on the world camera, the old view-model
// lighting) with the AK-74M in the right hand, the rifle idle-aim clip. Needs the licensed assets (Char_soldier_az,
// Weapon_ak74m, the rifle clips); without them the prefab is the controller + camera only (still playable).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BQ.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BQ.EditorTools
{
    public static class PlayerSetup
    {
        public const string PrefabPath = "Assets/_Game/Prefabs/Player.prefab";
        public const string AnimDir = "Assets/_Game/Art/Animation";
        public const string VmDir = "Assets/_Game/Art/Generated/Player";

        /// <summary>An Animator controller with one looping state on a clip (cached by name).</summary>
        public static AnimatorController SingleClip(string name, AnimationClip clip)
        {
            Directory.CreateDirectory(AnimDir);
            string path = $"{AnimDir}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            var c = AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);
            return c;
        }

        public static AnimationClip RifleIdleAim() =>
            AssetDatabase.LoadAllAssetsAtPath(LicensedSetup.Root + "/animations/rifle/idle aiming.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__"));

        public static GameObject BuildPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            NameLayer(ViewmodelRig.Layer, "Viewmodel");
            var root = new GameObject("Player");
            var pc = root.AddComponent<PlayerController>();
            var camGo = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            var cam = camGo.GetComponent<Camera>();
            cam.nearClipPlane = 0.04f; cam.farClipPlane = 4000f; cam.fieldOfView = 67.7f;
            cam.cullingMask &= ~(1 << ViewmodelRig.Layer);
            var acd = cam.GetUniversalAdditionalCameraData();
            acd.renderPostProcessing = true; acd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            pc.cam = cam;

            string note = "kamera + idarə";
            var rig = BuildViewmodel(cam, out string vmNote);
            if (rig != null) { rig.transform.SetParent(root.transform, true); note = vmNote; pc.viewmodel = rig; }
            // T4.2: the player's own soldier for the third-person view (the default; first person is a setting)
            var body = BuildBody(root.transform, out string bodyNote);
            if (body != null) { pc.body = body; note += ", " + bodyNote; }
            // bullet impacts (dust, chips, sparks, holes): world-space effects owned by the player
            var impPf = AssetDatabase.LoadAssetAtPath<GameObject>(FxBuilder.ImpactPrefabPath);
            if (impPf != null)
            {
                var imp = (GameObject)PrefabUtility.InstantiatePrefab(impPf);
                imp.transform.SetParent(root.transform, false);
                pc.shotFx = imp.GetComponent<ShotFx>();
                note += ", zərbə effektləri";
            }
            // touch controls (on phones; forceShow for tests): a child that builds its canvas at run time
            var tc = new GameObject("Touch"); tc.transform.SetParent(root.transform, false);
            pc.touch = tc.AddComponent<TouchControls>();
            // the HUD (T6.7): a child that builds its canvas at run time, as the touch controls
            var hudGo = new GameObject("Hud"); hudGo.transform.SetParent(root.transform, false); hudGo.AddComponent<Hud>();
            var casePf = AssetDatabase.LoadAssetAtPath<GameObject>(FxBuilder.CasingPrefabPath);
            if (casePf != null)
            {
                var cs = (GameObject)PrefabUtility.InstantiatePrefab(casePf);
                cs.transform.SetParent(root.transform, false);
                pc.casings = cs.GetComponent<CasingFx>();
                note += ", gilizlər";
            }
            var pf = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[BQ] Player prefab: {note}");
            return pf;
        }

        /// <summary>The third-person soldier: our soldier model with the enemies' controller (the Mixamo rifle set in
        /// eight-way blend trees), the AK-74M fitted in the rifle-aim pose and carried by the right hand, the left hand
        /// kept on the handguard (GunHold), markers for the muzzle and the ejection port.</summary>
        static TpsBody BuildBody(Transform root, out string note)
        {
            note = null;
            GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{LicensedSetup.PrefabDir}/{n}.prefab");
            var bodyPf = P("Char_soldier_az") ?? P("Char_soldier_olive"); var gunPf = P("Weapon_ak74m");
            var ctl = EnemySetup.Controller(); var clip = RifleIdleAim();
            if (bodyPf == null || gunPf == null || ctl == null || clip == null) { Debug.LogWarning("[BQ] TPS bədəni qurulmadı (model / silah / kontroller yoxdur)"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(bodyPf);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Body";
            go.transform.SetParent(root, false);
            var an = go.GetComponent<Animator>();
            an.runtimeAnimatorController = ctl; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            ShotCapture.Pose(an, clip, Mathf.Min(.5f, clip.length * .5f));
            var gun = (GameObject)PrefabUtility.InstantiatePrefab(gunPf);
            PrefabUtility.UnpackPrefabInstance(gun, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            PutGunInHands(an, gun.transform);
            var hold = AddGunHold(an, gun.transform);
            // the ejection port on the right of the receiver (gun space; the bolt handle's slot)
            var ej = new GameObject("Eject").transform; ej.SetParent(gun.transform, false); ej.localPosition = new Vector3(.03f, .095f, .13f);
            var magR = gun.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.name.StartsWith("Magazine", System.StringComparison.OrdinalIgnoreCase));
            hold.mag = magR != null ? magR.transform : null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true;
                if (r is SkinnedMeshRenderer sk) sk.updateWhenOffscreen = true;   // the bent spine / IK arm leave the clip's bounds
            }
            var tb = go.AddComponent<TpsBody>();
            tb.an = an; tb.hold = hold; tb.gun = gun.transform; tb.muzzle = gun.transform.Find("Muzzle"); tb.eject = ej;
            string pistolNote = AddPistol(an, tb, clip);
            // back to the bind pose's root (the pose sampling may move it)
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            note = $"TPS bədəni {bodyPf.name} + {gunPf.name} (sol əl IK, daraq {(hold.mag != null ? "var" : "yox")}; {pistolNote})";
            return tb;
        }

        /// <summary>Q33: the silenced pistol (slot 2) for the third-person body — Weapon_makarov_pb fitted in the Mixamo
        /// "pistol idle" pose (two hands): the grip in the right palm, the bore along the right forearm (a straight wrist),
        /// upright; the left hand's place on it (pistol space) as the clip holds it, for GunHold's IK. Hidden until slot 2
        /// is out (TpsBody.UsePistol). The body is put back in <paramref name="rest"/> after.</summary>
        static string AddPistol(Animator an, TpsBody tb, AnimationClip rest)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{LicensedSetup.PrefabDir}/Weapon_makarov_pb.prefab");
            var pclip = EnemySetup.PistolClip("pistol idle");
            if (pf == null || pclip == null) return "tapança yoxdur";
            ShotCapture.Pose(an, pclip, pclip.length * .5f);
            var p = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            PrefabUtility.UnpackPrefabInstance(p, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            p.name = "Pistol";
            var rHand = an.GetBoneTransform(HumanBodyBones.RightHand); var rLow = an.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var mid = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            Vector3 palm = mid != null ? Vector3.Lerp(rHand.position, mid.position, .55f) : rHand.position;
            var fwd = (rHand.position - rLow.position).normalized;
            var up = Vector3.ProjectOnPlane(an.transform.up, fwd).normalized;
            var q = Quaternion.LookRotation(fwd, up);
            p.transform.SetPositionAndRotation(palm, q);   // the prefab's origin is the grip (LicensedSetup.Weapons)
            p.transform.SetParent(rHand, true);
            tb.pistol = p.transform; tb.pistolMuzzle = p.transform.Find("Muzzle");
            // the Mixamo pistol idle is one-handed (the left fist at the chest): a soldier holds it in both — the left hand
            // as the right one mirrored about the pistol's vertical plane, wrapped round it from the left, a little lower
            var rp = p.transform.InverseTransformPoint(rHand.position); var rr = Quaternion.Inverse(p.transform.rotation) * rHand.rotation;
            tb.pistolLeftPos = new Vector3(-rp.x - .025f, rp.y - .025f, rp.z - .01f);
            tb.pistolLeftRot = new Quaternion(rr.x, -rr.y, -rr.z, rr.w);
            var ej = new GameObject("Eject").transform; ej.SetParent(p.transform, false); ej.localPosition = new Vector3(.012f, .045f, .03f);   // the slide's port, right side
            tb.pistolEject = ej;
            foreach (var r in p.GetComponentsInChildren<Renderer>(true)) { r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true; }
            p.SetActive(false);
            ShotCapture.Pose(an, rest, Mathf.Min(.5f, rest.length * .5f));
            // the rifle slung on the back while the pistol is out: across the back, the stock by the right hip, the muzzle
            // over the left shoulder, the sights away from the body; kept in the upper chest's space
            var chest = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
            if (chest != null)
            {
                var b = an.transform; Vector3 bf = b.forward, br = b.right, bu = b.up;
                var muzzleDir = (bu * .85f - br * .5f).normalized;
                var slung = Quaternion.LookRotation(muzzleDir, Vector3.Cross(muzzleDir, bf));   // flat on the back: its side to the body
                var grip = chest.position - bf * .17f + br * .02f - bu * .18f;   // the muzzle about the top of the head
                tb.slingPos = Quaternion.Inverse(b.rotation) * (grip - chest.position);   // the body's frame from the chest (SlungRifle)
                tb.slingRot = Quaternion.Inverse(b.rotation) * slung;
            }
            return "tapança (səsboğuculu, sol əl IK)";
        }

        /// <summary>The left hand's place on the rifle (gun space) taken from the pose the rifle was fitted in, its palm
        /// moved onto the handguard's underside; a GunHold keeps it there whatever the clip does.</summary>
        public static GunHold AddGunHold(Animator an, Transform gun)
        {
            var hold = an.gameObject.GetComponent<GunHold>();   // (no ??: the editor's missing-component stand-in is not null)
            if (hold == null) hold = an.gameObject.AddComponent<GunHold>();
            hold.an = an; hold.gun = gun;
            var lHand = an.GetBoneTransform(HumanBodyBones.LeftHand); var lMid = an.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            var fore = gun.Find("Fore");
            if (lHand == null) return hold;
            var palm = lMid != null ? Vector3.Lerp(lHand.position, lMid.position, .55f) : lHand.position;
            var palmG = gun.InverseTransformPoint(palm); var handG = gun.InverseTransformPoint(lHand.position);
            // the palm under the handguard's middle (its centre less 3 cm), wherever the clip had it along the gun
            var want = fore != null ? fore.localPosition + new Vector3(0, -.03f, 0) : palmG;
            hold.leftPos = handG + (want - palmG);
            hold.leftRot = Quaternion.Inverse(gun.rotation) * lHand.rotation;
            return hold;
        }

        /// <summary>The view model under a world camera: the overlay camera, the arms (arms-only meshes, view-model
        /// materials, the idle-aim clip) and the gun in the right hand. Null without the licensed assets.</summary>
        public static ViewmodelRig BuildViewmodel(Camera cam, out string note)
        {
            note = null;
            GameObject P(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{LicensedSetup.PrefabDir}/{n}.prefab");
            var bodyPf = P("Char_soldier_az") ?? P("Char_soldier_olive"); var gunPf = P("Weapon_ak74m");
            var clip = RifleIdleAim();
            var sh = Shader.Find("BQ/Viewmodel");
            if (bodyPf == null || gunPf == null || clip == null || sh == null)
            {
                note = $"görünüş modeli yoxdur (bədən {bodyPf != null}, silah {gunPf != null}, klip {clip != null}, şeyder {sh != null})";
                Debug.LogWarning("[BQ] " + note);
                return null;
            }
            Directory.CreateDirectory(VmDir);

            // the overlay camera (old N2: fov 56, near .01, far 10), last in the stack: post-processing there, once
            var vmGo = new GameObject("ViewmodelCamera", typeof(Camera));
            vmGo.transform.SetParent(cam.transform, false);
            var vmCam = vmGo.GetComponent<Camera>();
            vmCam.fieldOfView = ViewmodelRig.Fov; vmCam.nearClipPlane = 0.01f; vmCam.farClipPlane = 10f;
            vmCam.cullingMask = 1 << ViewmodelRig.Layer;
            var vacd = vmCam.GetUniversalAdditionalCameraData();
            vacd.renderType = CameraRenderType.Overlay; vacd.renderShadows = false;   // overlays clear the depth by default (read-only in URP 17)
            vacd.renderPostProcessing = true; vacd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var acd = cam.GetUniversalAdditionalCameraData();
            acd.cameraStack.Add(vmCam); acd.renderPostProcessing = false;

            // the first-person arms with their own animations (Sketchfab "AK-74M Animations", fps/ak74m), when present
            var armsRig = BuildFpsArms(cam, vmCam, out string armsNote);
            if (armsRig != null) { note = armsNote; return armsRig; }

            var body = (GameObject)PrefabUtility.InstantiatePrefab(bodyPf);
            PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            body.name = "ViewmodelArms";
            var an = body.GetComponent<Animator>();
            an.runtimeAnimatorController = SingleClip("FP_RifleIdleAim", clip);
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.applyRootMotion = false;
            ShotCapture.Pose(an, clip, Mathf.Min(0.5f, clip.length * 0.5f));

            // bones of the arms (upper arm down) and of the hands (hand down): what stays, what gets the glove
            var arms = new HashSet<Transform>(); var hands = new HashSet<Transform>();
            foreach (var hb in new[] { HumanBodyBones.LeftLowerArm, HumanBodyBones.RightUpperArm })   // the left forearm comes up from the lower left (its upper arm never shows)
            { var t = an.GetBoneTransform(hb); if (t != null) foreach (var c in t.GetComponentsInChildren<Transform>(true)) arms.Add(c); }
            foreach (var hb in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
            { var t = an.GetBoneTransform(hb); if (t != null) foreach (var c in t.GetComponentsInChildren<Transform>(true)) hands.Add(c); }

            int tris = 0, si = 0;
            var mats = new Dictionary<Material, Material>();
            // the mesh data must be readable here: the model is made readable for this step only
            var smrs = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(x => x.sharedMesh != null).ToList();
            var imps = smrs.Where(x => !x.sharedMesh.isReadable).Select(x => AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(x.sharedMesh)) as ModelImporter)
                           .Where(x => x != null).Distinct().ToList();
            foreach (var imp in imps) { imp.isReadable = true; imp.SaveAndReimport(); }
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    var m = ArmsOnly(smr, arms, hands, si++, out int kept);
                    tris += kept;
                    if (kept == 0) { r.enabled = false; continue; }
                    smr.sharedMesh = m; smr.updateWhenOffscreen = true;
                }
                else { r.enabled = false; continue; }   // helmets, eyes … on rigid children: not in a first-person view
                r.sharedMaterials = r.sharedMaterials.Select(m => VmMat(m, mats)).ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            foreach (var imp in imps) { imp.isReadable = false; imp.SaveAndReimport(); }

            // the gun between the palms (grip in the right palm, handguard toward the left), then carried by the right hand
            var gun = (GameObject)PrefabUtility.InstantiatePrefab(gunPf);
            PrefabUtility.UnpackPrefabInstance(gun, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            float handGap = PutGunInHands(an, gun.transform);
            var muzzle = gun.transform.Find("Muzzle");
            foreach (var r in gun.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => VmMat(m, mats)).ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            // the hands: the modelled gloves and sleeves fitted round this rifle (tools/viewmodel/vm_hands.py) in place of
            // the soldier's arms, whose fingers never closed on the gun
            var gloves = ProceduralHands(gun.transform, body, mats, out int htris);
            if (gloves != null) foreach (var r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.enabled = false;

            foreach (var t in body.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewmodelRig.Layer;
            var rig = body.AddComponent<ViewmodelRig>();
            rig.hands = gloves;
            if (gloves != null)
            {
                rig.handL = gloves.Find("HandL");
                var magR = gun.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.name.StartsWith("Magazine", System.StringComparison.OrdinalIgnoreCase));
                rig.mag = magR != null ? magR.transform : null;
                Debug.Log($"[BQ] reload: sol əl {(rig.handL != null)}, daraq {(rig.mag != null ? rig.mag.name : "yoxdur")}");
            }
            rig.worldCam = cam; rig.vmCam = vmCam; rig.body = an; rig.gun = gun.transform; rig.muzzle = muzzle; rig.sight = gun.transform.Find("Sight");
            rig.Align();
            note = (gloves != null ? $"görünüş modeli: modelləşdirilmiş əllər ({htris} üçbucaq)" : $"görünüş modeli: {bodyPf.name} qolları ({tris} üçbucaq)") + $" + {gunPf.name}, {mats.Count} material, klip {clip.name}, " +
                   $"əllər arası {handGap:0.00} m";
            return rig;
        }

        public const string FpsArmsPath = LicensedSetup.Root + "/fps/ak74m/scene.gltf";
        public const string FpsArmsController = AnimDir + "/FpsArms.controller";
        /// <summary>The model's units: the rifle is 37.72 units long (0.943 m).</summary>
        const float FpsArmsScale = .943f / 37.72f;
        /// <summary>clip in the glTF → state</summary>
        static readonly (string state, string clip)[] ArmStates =
        {
            ("Idle", "Idle"), ("Walk", "Walk"), ("Shot", "Shot"), ("Draw", "Draw"), ("NotDraw", "Not_Draw"),
            ("StartJump", "Start_Jump"), ("LoopJump", "Loop_Jump"), ("StopJump", "Stop_Jump"),
            ("ReloadFast", "Reload_Fast"), ("ReloadComplete", "Reload_Complete"),
        };

        /// <summary>The first-person view model from LokitoBlu's "AK-74M Animations" (arms + the same AK-74M mesh,
        /// authored idle / walk / shot / draw / jump / reloads): scaled to metres, its authored eye (the "Camera" node)
        /// put on our eye by ViewmodelRig, the iron sights marked on the gun bone for aiming, view-model materials, an
        /// Animator with one state per clip (speed by the ArmSpeed parameter). Null when the model is not there.</summary>
        static ViewmodelRig BuildFpsArms(Camera cam, Camera vmCam, out string note)
        {
            note = null;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FpsArmsPath);
            if (model == null) return null;
            var clips = AssetDatabase.LoadAllAssetsAtPath(FpsArmsPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToList();
            var rootGo = new GameObject("FpsArms");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            if (inst == null) inst = Object.Instantiate(model);
            if (PrefabUtility.IsPartOfPrefabInstance(inst)) PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = "Model";
            inst.transform.SetParent(rootGo.transform, false);
            inst.transform.localScale = Vector3.one * FpsArmsScale;
            Transform Named(string nm) => inst.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == nm);
            var eye = Named("Camera_49"); var gunBone = Named("Gun_56");
            if (eye == null || gunBone == null)
            {
                Debug.LogWarning($"[BQ] FPS qolları: düyünlər tapılmadı (göz {eye != null}, silah {gunBone != null}) — köhnə görünüş modeli");
                Object.DestroyImmediate(rootGo); return null;
            }
            // markers on the gun bone (its units; measured on the mesh — tools/viewmodel): the rear sight's notch, the
            // front post's tip, the muzzle, the ejection port
            Transform Mark(string nm, Vector3 at) { var mk = new GameObject(nm).transform; mk.SetParent(gunBone, false); mk.localPosition = at; return mk; }
            var rear = Mark("SightRear", new Vector3(-.038f, .79f, 2.181f)); var front = Mark("SightFront", new Vector3(-.038f, .93f, 15.381f));   // just over the notch / the post (the receiver cover filled the view)
            var muzzle = Mark("Muzzle", new Vector3(-.038f, -1.22f, 19.381f)); Mark("Eject", new Vector3(-.598f, .112f, -1.619f));

            // the clips as states
            AssetDatabase.DeleteAsset(FpsArmsController);
            var ctl = AnimatorController.CreateAnimatorControllerAtPath(FpsArmsController);
            ctl.AddParameter("ArmSpeed", AnimatorControllerParameterType.Float);
            var ps = ctl.parameters; ps[0].defaultFloat = 1; ctl.parameters = ps;
            var sm = ctl.layers[0].stateMachine; int n = 0;
            foreach (var (state, clipName) in ArmStates)
            {
                var c = clips.FirstOrDefault(x => x.name == clipName) ?? clips.FirstOrDefault(x => x.name.EndsWith(clipName));
                if (c == null) continue;
                var st = sm.AddState(state); st.motion = c; st.speedParameter = "ArmSpeed"; st.speedParameterActive = true; n++;
                if (state == "Idle") sm.defaultState = st;
            }
            AssetDatabase.SaveAssets();
            var an = inst.GetComponent<Animator>(); if (an == null) an = inst.AddComponent<Animator>();
            var legacy = inst.GetComponent<Animation>(); if (legacy != null) Object.DestroyImmediate(legacy);
            an.runtimeAnimatorController = ctl; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var mats = new Dictionary<Material, Material>(); int tris = 0;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => VmMat(m, mats)).ToArray();
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                if (r is SkinnedMeshRenderer sk) { sk.updateWhenOffscreen = true; if (sk.sharedMesh != null) tris += sk.sharedMesh.triangles.Length / 3; }
            }
            string sleeves = FpsSleeves(inst);
            // Q33: the pistol (slot 2) for these arms — held by IK (ViewmodelRig.PistolArms), the AK's parts hidden then
            Transform fpPistol = null;
            var pistolPf = AssetDatabase.LoadAssetAtPath<GameObject>($"{LicensedSetup.PrefabDir}/Weapon_makarov_pb.prefab");
            if (pistolPf != null)
            {
                var pg = (GameObject)PrefabUtility.InstantiatePrefab(pistolPf);
                PrefabUtility.UnpackPrefabInstance(pg, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                pg.name = "Pistol"; pg.transform.SetParent(rootGo.transform, false);
                foreach (var r in pg.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterials = r.sharedMaterials.Select(m => VmMat(m, mats)).ToArray();
                    r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                    r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
                pg.SetActive(false); fpPistol = pg.transform;
            }
            // the rifle's meshes: no vertex weighted to an arm bone (every mesh lists all the bones; the weights tell)
            static bool ArmBone(string b) { b = b.ToLowerInvariant(); return b.StartsWith("l_") || b.StartsWith("r_") || b.Contains("watch"); }
            var rifleParts = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(s => s.sharedMesh != null && s.bones != null && s.sharedMesh.boneWeights.Length > 0
                            && !s.sharedMesh.boneWeights.Any(w => { var t = s.bones[w.boneIndex0]; return t != null && ArmBone(t.name); }))
                .Cast<Renderer>().ToArray();
            foreach (var t in rootGo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewmodelRig.Layer;
            var rig = rootGo.AddComponent<ViewmodelRig>();
            rig.pistol = fpPistol; rig.rifleParts = rifleParts;
            rig.worldCam = cam; rig.vmCam = vmCam; rig.arms = inst.transform; rig.armsAnim = an; rig.eye = eye;
            rig.gun = gunBone; rig.muzzle = muzzle; rig.sight = rear; rig.sightRear = rear; rig.sightFront = front;
            rig.Align();
            note = $"görünüş modeli: FPS qolları (LokitoBlu, {n}/{ArmStates.Length} animasiya, {tris} üçbucaq, {mats.Count} material; {sleeves})";
            Debug.Log("[BQ] " + note + "; kliplər: " + string.Join(", ", clips.Select(c => $"{c.name} {c.length:0.00}s")));
            return rig;
        }

        [System.Serializable] class HandJson { public float[] v, n, uv; public int[] glove, sleeve; }
        [System.Serializable] class HandsJson { public HandJson left, right; }

        /// <summary>The gloves and sleeves of data/export/viewmodel/&lt;gun&gt;_hands.json (gun space: the grip at the origin,
        /// the muzzle toward +z) as a child of the gun: submesh 0 glove, 1 sleeve (the soldier's camo atlas).</summary>
        static Transform ProceduralHands(Transform gun, GameObject body, Dictionary<Material, Material> mats, out int tris)
        {
            tris = 0;
            string id = gun.name.Replace("Weapon_", "");
            string file = $"{DataImporter.ExportDir}/viewmodel/{id}_hands.json";
            if (!File.Exists(file)) { Debug.LogWarning("[BQ] əl modeli yoxdur: " + file); return null; }
            var all = JsonUtility.FromJson<HandsJson>(File.ReadAllText(file));
            if (all == null || all.left == null || all.right == null) { Debug.LogWarning("[BQ] əl modeli oxunmadı: " + file); return null; }
            int count = 0;
            Mesh Build(HandJson j, string side)
            {
                int vc = j.v.Length / 3;
                var V = new Vector3[vc]; var N = new Vector3[vc]; var UV = new Vector2[vc]; var C = new Color32[vc];
                for (int i = 0; i < vc; i++)
                {
                    V[i] = new Vector3(j.v[3 * i], j.v[3 * i + 1], j.v[3 * i + 2]); N[i] = new Vector3(j.n[3 * i], j.n[3 * i + 1], j.n[3 * i + 2]);
                    UV[i] = new Vector2(j.uv[2 * i], j.uv[2 * i + 1]); C[i] = new Color32(255, 255, 255, 255);
                }
                var mesh = new Mesh { name = $"VM_hand{side}_{id}" };
                mesh.indexFormat = vc > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.vertices = V; mesh.normals = N; mesh.uv = UV; mesh.colors32 = C;
                mesh.subMeshCount = 2; mesh.SetTriangles(j.glove, 0); mesh.SetTriangles(j.sleeve, 1);
                mesh.RecalculateTangents(); mesh.RecalculateBounds();
                count += (j.glove.Length + j.sleeve.Length) / 3;
                string path = $"{VmDir}/VM_hand{side}_{id}.asset";
                AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            var meshL = Build(all.left, "L"); var meshR = Build(all.right, "R"); tris = count;

            // the glove: plain dark tan leather; the sleeve: the soldier's camo atlas (the one without the face)
            var sh = Shader.Find("BQ/Viewmodel");
            string gp = $"{VmDir}/VM_glove.mat";
            var glove = AssetDatabase.LoadAssetAtPath<Material>(gp);
            if (glove == null) { glove = new Material(sh); AssetDatabase.CreateAsset(glove, gp); } else glove.shader = sh;
            glove.SetTexture("_BaseMap", null); glove.SetColor("_BaseColor", new Color(.30f, .285f, .245f));
            glove.SetFloat("_BumpScale", 0); glove.SetFloat("_MRMode", 0); glove.SetFloat("_Metallic", 0); glove.SetFloat("_Smoothness", .32f);
            EditorUtility.SetDirty(glove);
            Material camo = null;
            foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var m in smr.sharedMaterials)
                {
                    if (m == null || camo != null) continue;
                    var t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                    if (t != null && (t.name.Contains("1002") || t.name.IndexOf("camo", System.StringComparison.OrdinalIgnoreCase) >= 0)) camo = m;
                }
            if (camo == null)
            {
                var guid = AssetDatabase.FindAssets("Ch49_1002_Diffuse t:Texture2D").FirstOrDefault();
                if (guid != null)
                {
                    string sp = $"{VmDir}/VM_sleeve.mat";
                    camo = AssetDatabase.LoadAssetAtPath<Material>(sp);
                    if (camo == null) { camo = new Material(sh); AssetDatabase.CreateAsset(camo, sp); } else camo.shader = sh;
                    camo.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid)));
                    var ng = AssetDatabase.FindAssets("Ch49_1002_Normal t:Texture2D").FirstOrDefault();
                    camo.SetTexture("_BumpMap", ng != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(ng)) : null);
                    camo.SetFloat("_BumpScale", ng != null ? 1 : 0); camo.SetColor("_BaseColor", Color.white); camo.SetFloat("_Smoothness", .15f);
                    EditorUtility.SetDirty(camo);
                }
            }
            else camo = VmMat(camo, mats);
            Debug.Log($"[BQ] əllər: {tris} üçbucaq, qol materialı {(camo != null ? camo.name : "yoxdur → əlcək")}");

            var go = new GameObject("Hands");
            go.transform.SetParent(gun, false);
            foreach (var (hname, hmesh) in new[] { ("HandL", meshL), ("HandR", meshR) })
            {
                var h = new GameObject(hname, typeof(MeshFilter), typeof(MeshRenderer));
                h.transform.SetParent(go.transform, false);
                h.GetComponent<MeshFilter>().sharedMesh = hmesh;
                var mr = h.GetComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { glove, camo != null ? camo : glove };
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            return go.transform;
        }

        /// <summary>A posed humanoid's rifle: grip in the right palm, handguard toward the left palm, upright; then carried by
        /// the right hand. Returns the distance between the palms.</summary>
        public static float PutGunInHands(Animator an, Transform gun)
        {
            var rHand = an.GetBoneTransform(HumanBodyBones.RightHand); var lHand = an.GetBoneTransform(HumanBodyBones.LeftHand);
            Vector3 Palm(Transform h, HumanBodyBones mid) { var m = an.GetBoneTransform(mid); return m != null ? Vector3.Lerp(h.position, m.position, 0.55f) : h.position; }
            Vector3 R = Palm(rHand, HumanBodyBones.RightMiddleProximal), L = Palm(lHand, HumanBodyBones.LeftMiddleProximal);
            var grip = gun.Find("Grip"); var fore = gun.Find("Fore") ?? gun.Find("Muzzle");
            var dirLocal = (fore.localPosition - grip.localPosition).normalized; var dir = (L - R).normalized;
            var q = Quaternion.FromToRotation(dirLocal, dir);
            var wantUp = Vector3.ProjectOnPlane(an.transform.up, dir).normalized; var up = Vector3.ProjectOnPlane(q * Vector3.up, dir).normalized;
            q = Quaternion.AngleAxis(Vector3.SignedAngle(up, wantUp, dir), dir) * q;
            gun.SetPositionAndRotation(R - q * grip.localPosition, q);
            gun.SetParent(rHand, true);
            return (L - R).magnitude;
        }

        /// <summary>A copy of a skinned mesh with only the triangles of the arms (≥ 2 corners weighted > ½ to the arm
        /// bones); vertex colour R = 0 where the hand bones carry the vertex (gloves). Saved as an asset.</summary>
        static Mesh ArmsOnly(SkinnedMeshRenderer smr, HashSet<Transform> arms, HashSet<Transform> hands, int index, out int kept)
        {
            var src = smr.sharedMesh; var bones = smr.bones;
            int vc = src.vertexCount;
            var armW = new float[vc]; var handW = new float[vc];
            var bpv = src.GetBonesPerVertex(); var bw = src.GetAllBoneWeights();
            for (int v = 0, k = 0; v < vc; v++)
                for (int j = 0; j < bpv[v]; j++, k++)
                {
                    var w = bw[k]; if (w.boneIndex < 0 || w.boneIndex >= bones.Length) continue;
                    var bt = bones[w.boneIndex];
                    if (arms.Contains(bt)) armW[v] += w.weight;
                    if (hands.Contains(bt)) handW[v] += w.weight;
                }
            var mesh = Object.Instantiate(src); mesh.name = "VM_" + src.name;
            kept = 0;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var t = src.GetTriangles(s); var list = new List<int>(t.Length / 4);
                for (int i = 0; i < t.Length; i += 3)
                {
                    // all three corners carried by the arm bones alone: a vertex half on the shoulder or the (hidden) left
                    // upper arm would stretch across the view when the forearm is moved onto the gun
                    int n = (armW[t[i]] > .97f ? 1 : 0) + (armW[t[i + 1]] > .97f ? 1 : 0) + (armW[t[i + 2]] > .97f ? 1 : 0);
                    if (n == 3) { list.Add(t[i]); list.Add(t[i + 1]); list.Add(t[i + 2]); }
                }
                mesh.SetTriangles(list, s, false); kept += list.Count / 3;
            }
            var cols = new Color32[vc];
            for (int v = 0; v < vc; v++) cols[v] = handW[v] > .35f ? new Color32(0, 0, 0, 255) : new Color32(255, 255, 255, 255);
            mesh.colors32 = cols;
            string path = $"{VmDir}/VM_{index}_{Safe(smr.name)}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Q33 M5 (#7): LokitoBlu's arms are bare skin with a wristwatch — our soldier's are in the uniform. The
        /// forearm triangles (on the forearm-twist / watch bones) get the uniform camo, the hand ones (wrist, fingers) keep
        /// the gloved texture; the sleeve cuff gets the camo; the watch is hidden. Judged by the skin weights, not names.</summary>
        static string FpsSleeves(GameObject inst)
        {
            var camo = ArmCamo(); if (camo == null) return "forma teksturu yoxdur — qollar olduğu kimi";
            static bool Hand(string b) { b = b.ToLowerInvariant(); return b.Contains("wrist") || b.Contains("pinky") || b.Contains("ring") || b.Contains("middle") || b.Contains("index") || b.Contains("thumb"); }
            static bool Watch(string b) => b.ToLowerInvariant().Contains("watch");
            int split = 0, cuffs = 0, hidden = 0;
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var src = smr.sharedMesh; if (src == null || smr.bones == null || smr.bones.Length == 0) continue;
                var bw = src.boneWeights; if (bw.Length != src.vertexCount) continue;
                string B(int v) { var t = smr.bones[bw[v].boneIndex0]; return t != null ? t.name : ""; }
                var bones = Enumerable.Range(0, src.vertexCount).Select(B).Distinct().ToList();
                if (bones.All(Watch)) { smr.enabled = false; hidden++; continue; }                                   // the watch
                if (bones.Any(b => b.ToLowerInvariant().Contains("gun") || b.ToLowerInvariant().Contains("mag"))) continue;   // the rifle
                if (!bones.Any(Hand)) { smr.sharedMaterials = new[] { camo }; cuffs++; continue; }                       // the sleeve cuff
                // skin + gloves: two submeshes — 0 the hands (the original material), 1 the forearms (camo)
                var tris = src.triangles; var hand = new List<int>(); var arm = new List<int>();
                for (int i = 0; i < tris.Length; i += 3)
                {
                    int h = (Hand(B(tris[i])) ? 1 : 0) + (Hand(B(tris[i + 1])) ? 1 : 0) + (Hand(B(tris[i + 2])) ? 1 : 0);
                    (h >= 2 ? hand : arm).AddRange(new[] { tris[i], tris[i + 1], tris[i + 2] });
                }
                var mesh = Object.Instantiate(src); mesh.name = "VM_sleeved_" + src.name;
                mesh.subMeshCount = 2; mesh.SetTriangles(hand, 0); mesh.SetTriangles(arm, 1);
                string path = $"{VmDir}/VM_sleeved_{Safe(smr.name)}.asset";
                AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(mesh, path);
                smr.sharedMesh = mesh; smr.sharedMaterials = new[] { smr.sharedMaterial, camo };
                split++;
            }
            return $"forma qolları: {split} bölünmüş mesh, {cuffs} manjet, {hidden} saat gizli";
        }

        /// <summary>The uniform's camo for the first-person sleeves: the soldier's camo atlas (Ch49_1002), a clean patch of
        /// it (u .03–.27, v .78–.96: no seams) at about the body's camo scale on the arms' UVs.</summary>
        static Material ArmCamo()
        {
            var guid = AssetDatabase.FindAssets("Ch49_1002_Diffuse t:Texture2D").FirstOrDefault();
            if (guid == null) return null;
            string path = $"{VmDir}/VM_arm_camo.mat";
            var sh = Shader.Find("BQ/Viewmodel");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid)));
            var ng = AssetDatabase.FindAssets("Ch49_1002_Normal t:Texture2D").FirstOrDefault();
            m.SetTexture("_BumpMap", ng != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(ng)) : null);
            m.SetFloat("_BumpScale", ng != null ? 1 : 0);
            m.SetTextureScale("_BaseMap", new Vector2(.24f, .18f)); m.SetTextureOffset("_BaseMap", new Vector2(.03f, .78f));
            m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", .15f); m.SetFloat("_Metallic", 0); m.SetFloat("_MRMode", 0);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The view-model copy of a material (URP Lit or glTF): base map + colour, normal map, metal / roughness.</summary>
        static Material VmMat(Material src, Dictionary<Material, Material> done)
        {
            if (src == null) return null;
            if (done.TryGetValue(src, out var have)) return have;
            string path = $"{VmDir}/VM_{Safe(src.name)}_{Fnv(AssetDatabase.GetAssetPath(src) + "|" + src.name):x8}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("BQ/Viewmodel");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            var names = src.GetTexturePropertyNames();
            Texture T(params string[] keys)
            {
                foreach (var k in keys) foreach (var n in names)
                    if (n.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0 && src.GetTexture(n) != null) return src.GetTexture(n);
                return null;
            }
            float? F(params string[] keys) { foreach (var k in keys) if (src.HasProperty(k)) return src.GetFloat(k); return null; }
            var bc = T("baseColorTexture", "_BaseMap", "_MainTex", "baseColor", "diffuse", "albedo");
            var nr = T("normalTexture", "_BumpMap", "normal");
            var mr = T("metallicRoughnessTexture"); var mg = mr == null ? T("_MetallicGlossMap") : null;
            Color col = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("baseColorFactor") ? src.GetColor("baseColorFactor")
                      : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
            m.SetTexture("_BaseMap", bc); m.SetColor("_BaseColor", col);
            m.SetTexture("_BumpMap", nr); m.SetFloat("_BumpScale", nr != null ? (F("normalTexture_scale", "_BumpScale") ?? 1f) : 0f);
            m.SetTexture("_MRMap", mr ?? mg); m.SetFloat("_MRMode", mr != null ? 1 : mg != null ? 2 : 0);
            m.SetFloat("_Metallic", F("metallicFactor", "_Metallic") ?? 0f);
            float? rough = F("roughnessFactor");
            m.SetFloat("_Smoothness", rough.HasValue ? 1f - rough.Value : F("_Smoothness", "_Glossiness") ?? 0.4f);
            EditorUtility.SetDirty(m);
            return done[src] = m;
        }

        static uint Fnv(string s) { uint h = 2166136261; foreach (char c in s) { h ^= c; h *= 16777619; } return h; }

        static string Safe(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_').ToArray());

        /// <summary>Names a user layer in the project's TagManager (cosmetic: the code uses the index).</summary>
        public static void NameLayer(int index, string name)
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            if (layers == null || index >= layers.arraySize) return;
            var p = layers.GetArrayElementAtIndex(index);
            if (p.stringValue != name) { p.stringValue = name; tm.ApplyModifiedPropertiesWithoutUndo(); }
        }
    }
}
