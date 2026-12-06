// T4.2 — the first-person view model as the old game drew it (N2 in the old code: a scene and a camera of its own):
// the AK-74M in the lower right at the old hip pose, seen through a camera of its own (fov 56, near 1 cm, the depth
// cleared — it never sinks into a wall) stacked on the world camera, lit by the old view-model lights (BQ/Viewmodel,
// following the world's sun and sky as the old game did), held by our soldier's arms (an arms-only copy of the model,
// gloved hands). Each frame the arms are placed so that the gun — carried by the right hand as the clip animates —
// lands on the old pose: at the hip the muzzle where the old muzzle was, aiming the rear sight on the view axis 35 cm
// ahead; on top the old N2.update terms — look sway, walk bob, breathing, sprint tilt, holster / switch / landing dips
// and the five recoil springs kicked by every shot.
using UnityEngine;
using UnityEngine.Rendering.Universal;
using BQ.Core.Player;

namespace BQ.Gameplay
{
    [DefaultExecutionOrder(200)]
    public sealed class ViewmodelRig : MonoBehaviour
    {
        /// <summary>The layer only the view-model camera draws.</summary>
        public const int Layer = 30;

        public Camera worldCam, vmCam;
        public Animator body;
        public Transform gun, muzzle, sight;
        [Header("First-person arms with their own animations (fps/ak74m)")]
        [Tooltip("The arms model's root (scaled to metres); when set, it is placed by its authored eye instead of the old pose")]
        public Transform arms;
        public Animator armsAnim;
        [Tooltip("The model's authored eye (its 'Camera' node): put on our eye")]
        public Transform eye;
        [Tooltip("Iron sights on the gun bone: aiming lines them up on the view axis")]
        public Transform sightRear, sightFront;
        /// <summary>Aiming: the rear sight this far ahead of the eye.</summary>
        public float adsEye = .3f;
        [Tooltip("The modelled gloves and sleeves fitted round the gun (a child of it): the soldier's arms are hidden then")]
        public Transform hands;
        [Tooltip("The left glove + sleeve (a child of the gun): moved by the reload")] public Transform handL;
        [Tooltip("The magazine of the gun model: rocked out and in by the reload")] public Transform mag;
        Vector3 magHomePos; Quaternion magHomeRot; bool magHome;
        ViewmodelReload.State reload;
        [Range(0, 1)] public float ads;
        [Tooltip("The weapon's zoom (75 = none): the view-model FOV goes 56 → 56·(zoom/75)^.25 when aiming, as the old game")]
        public float zoom = 52;

        // the old AK-74M view-model pose (three.js camera space: x right, y up, looking down −Z): group at the rear sight
        // base, rotation XYZ in radians; the muzzle .485 m ahead of the group origin; aiming: the sight .35 m ahead
        public static readonly Vector3 HipPos = new Vector3(.135f, -.155f, -.55f), HipRot = new Vector3(.05f, .08f, -.1f);
        public const float MuzzleAhead = .485f, AdsAhead = .35f, Fov = 56f;
        [Tooltip("The FPS arms model (LokitoBlu): the view-model camera FOV at the hip (its author framed it wider than the old 56°)")]
        public float armsFov = 68f;   // Q33 M5: matched to the old frame (the muzzle at ~57 % across, 57 % down; the rifle in the lower right)
        [Tooltip("The FPS arms model: moved from its own eye (camera space, m) at the hip")]
        public Vector3 armsShift = new Vector3(.04f, -.06f, .12f);

        // the old view-model state (player fields in the old code) and its springs (Rh: k, c)
        sealed class Spring
        {
            readonly float k, c; public float X, V;
            public Spring(float k, float c) { this.k = k; this.c = c; }
            public float Step(float t)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(t / .008f)); float h = t / n;
                for (int i = 0; i < n; i++) { V += (-k * X - c * V) * h; X += V * h; }
                return X;
            }
        }
        readonly Spring rz = new Spring(260, 22), ry = new Spring(220, 20), rp = new Spring(200, 16), rw = new Spring(160, 16), rr = new Spring(160, 14);
        float swayX, swayY, sprintVK, holsterT, time, moveK;
        Vector3 offPos, offRot;   // three.js camera space

        /// <summary>The old pose → Unity camera space (z forward): where the muzzle is and how the gun is turned.</summary>
        public static void Target(Vector3 pos, Vector3 rot, out Vector3 muzzlePos, out Quaternion gunRot)
        {
            var q = Euler3(rot);
            Vector3 m = pos + q * new Vector3(0, 0, -MuzzleAhead), f = q * Vector3.back, u = q * Vector3.up;
            muzzlePos = new Vector3(m.x, m.y, -m.z);
            gunRot = Quaternion.LookRotation(new Vector3(f.x, f.y, -f.z), new Vector3(u.x, u.y, -u.z));
        }

        /// <summary>three.js Euler XYZ (radians) = Rx·Ry·Rz, in three.js axes.</summary>
        static Quaternion Euler3(Vector3 r) => Quaternion.AngleAxis(r.x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(r.y * Mathf.Rad2Deg, Vector3.up)
                                             * Quaternion.AngleAxis(r.z * Mathf.Rad2Deg, Vector3.forward);
        /// <summary>A three.js-space rotation as the same turn in Unity axes (z mirrored).</summary>
        static Quaternion ToUnity(Quaternion q) => new Quaternion(-q.x, -q.y, q.z, q.w);

        void OnEnable() => SetStack(true);
        void OnDisable() => SetStack(false);

        /// <summary>Post-processing runs once, on the last camera of the stack: the view-model camera while it draws,
        /// the world camera alone otherwise.</summary>
        public void SetStack(bool on)
        {
            if (worldCam == null || vmCam == null) return;
            var w = worldCam.GetUniversalAdditionalCameraData(); var v = vmCam.GetUniversalAdditionalCameraData();
            if (on && !w.cameraStack.Contains(vmCam)) w.cameraStack.Add(vmCam);
            w.renderPostProcessing = !on; v.renderPostProcessing = on;
            vmCam.enabled = on;
            worldCam.cullingMask &= ~(1 << Layer);
        }

        /// <summary>Mouse / stick look in the old pixel units (addLookDelta): the gun lags behind the turn.</summary>
        public void Look(float dx, float dy)
        {
            swayX = Mathf.Clamp(swayX - dx * 15e-5f, -.03f, .03f);
            swayY = Mathf.Clamp(swayY + dy * 15e-5f, -.03f, .03f);
        }

        /// <summary>A shot: the old N2.shot kicks (back, up, pitch, yaw, roll), softer when suppressed.</summary>
        public void Shot(string gunId, bool suppressed)
        {
            if (armsAnim != null) { PlayArm("Shot", 0f, 1f, true); shotT = .22f; }
            float i = suppressed ? .55f : 1f;
            if (gunId == "rpg") { rz.V += .9f; rp.V += 3.2f; rr.V += (Random.value - .5f) * 1.2f; return; }
            if (gunId == "sam") { rz.V += .6f; rp.V += 2.2f; rr.V += (Random.value - .5f) * .8f; return; }
            float s = gunId == "pistol" ? 1.25f : 1f;
            rz.V += (.75f + Random.value * .25f) * s * i; ry.V += .18f * s * i; rp.V += (1.9f + Random.value * .6f) * s * i;
            rw.V += (Random.value - .5f) * .9f * s * i; rr.V += (Random.value - .5f) * 2.2f * s * i;
        }

        /// <summary>The old N2.update for one frame, from the player's motor and gun (call before LateUpdate).</summary>
        public void Tick(PlayerMotor m, Gunner g, float dt)
        {
            time += dt;
            float u = (float)m.AdsT; ads = u;
            sprintVK = Mathf.Lerp(sprintVK, m.Sprinting ? 1 : 0, Mathf.Min(1, dt * (m.Sprinting ? 8 : 20)));
            holsterT = Mathf.Lerp(holsterT, m.Holstered ? 1 : 0, Mathf.Min(1, dt * 9));
            swayX = Mathf.Lerp(swayX, 0, Mathf.Min(1, dt * 6)); swayY = Mathf.Lerp(swayY, 0, Mathf.Min(1, dt * 6));
            // how much the walk shows: eased in and out (the raw speed made the gun jump on every start / stop)
            moveK = Mathf.Lerp(moveK, m.OnGround ? Mathf.Min(1, Mathf.Sqrt((float)(m.Vx * m.Vx + m.Vz * m.Vz)) / 5f) : 0, Mathf.Min(1, dt * 7));
            float p = moveK;
            float mz = rz.Step(dt), gy = ry.Step(dt), yp = rp.Step(dt), bw = rw.Step(dt), vr = rr.Step(dt);
            float w = Mathf.Sin(time * 1.6f) * .0018f * (1 - u * .7f);
            float bob = (float)m.Bob, bx = Mathf.Cos(bob) * .011f * p * (1 - u * .85f), by = Mathf.Abs(Mathf.Sin(bob)) * .011f * p * (1 - u * .85f);
            float C = 1 - u * .55f;
            float x = swayX * (1 - u * .85f) + bx;
            float y = swayY * (1 - u * .85f) + by + w - .045f * sprintVK + gy * C;
            float z = mz;
            // the step bob (the old one was only ±1 cm of position, which read as the gun sliding): a figure-of-eight that
            // also tilts and rolls the gun with each step, larger when sprinting, nearly none while aiming
            float stepAmp = p * (1 - u * .85f) * (1 + .9f * sprintVK);
            if (arms != null) stepAmp *= .35f;   // the authored walk carries the step
            x += Mathf.Sin(bob) * .012f * stepAmp; y -= Mathf.Abs(Mathf.Cos(bob)) * .01f * stepAmp; z += Mathf.Abs(Mathf.Sin(bob)) * .006f * stepAmp;
            float rx = yp * .5f * C + w * 2 + Mathf.Abs(Mathf.Cos(bob)) * .035f * stepAmp,
                  ryy = bw * .5f * C + .55f * sprintVK + Mathf.Sin(bob) * .03f * stepAmp,
                  rzz = vr * .5f + .32f * sprintVK + Mathf.Sin(bob) * .045f * stepAmp;
            float sw = g != null ? (float)System.Math.Max(0, g.SwitchT) : 0;
            if (sw > 0) { y -= sw * .6f; rx -= sw * 1.2f; }
            y -= holsterT * .42f; rx -= holsterT * .9f; ryy += holsterT * .6f;
            y -= (float)m.LandT * .5f;
            y -= (float)m.ProneT * .03f * (1 - u);
            // the old rifle reload: the gun rolls and lifts, the hand fetches a new magazine
            float rlp = g != null && g.ReloadT > 0 ? (float)(1 - g.ReloadT / (g.ReloadDur > 0 ? g.ReloadDur : g.Gun.Reload)) : 0;
            reload = arms != null ? ViewmodelReload.At(0, false) : ViewmodelReload.At(rlp, g != null && g.ReloadEmpty);
            if (arms != null) ArmsAnim(m, g, dt);
            offPos = new Vector3(x, y, z) + reload.OffPos; offRot = new Vector3(rx, ryy, rzz) + reload.OffRot;
            zoom = g != null ? (float)g.Gun.Zoom : zoom;
        }

        void LateUpdate() { if (visible) Align(); }

        bool visible = true; Renderer[] own;
        /// <summary>Third person hides the arms and the gun; the view-model camera keeps drawing (the touch buttons are on
        /// its layer).</summary>
        public void SetVisible(bool on)
        {
            visible = on;
            if (own == null) own = GetComponentsInChildren<Renderer>(true);
            foreach (var r in own) if (r != null) r.forceRenderingOff = !on;
        }

        HumanPoseHandler poser; HumanPose pose; int[] gripMuscles; float[] gripValues;
        /// <summary>The left fingers closed round the handguard (the idle clip holds them open): humanoid finger muscles.</summary>
        void GripLeft()
        {
            if (body.avatar == null || !body.avatar.isHuman) return;
            if (poser == null)
            {
                poser = new HumanPoseHandler(body.avatar, body.transform);
                var names = HumanTrait.MuscleName; var ids = new System.Collections.Generic.List<int>(); var vals = new System.Collections.Generic.List<float>();
                for (int i = 0; i < names.Length; i++)
                {
                    string n = names[i];
                    if (!n.StartsWith("Left") || !n.EndsWith("Stretched")) continue;
                    if (n.Contains("Thumb")) { ids.Add(i); vals.Add(n.Contains(" 1 ") ? .2f : -.3f); }
                    else if (n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Little")) { ids.Add(i); vals.Add(n.Contains(" 1 ") ? -.35f : -.75f); }
                }
                gripMuscles = ids.ToArray(); gripValues = vals.ToArray();
            }
            var keepPos = body.transform.position; var keepRot = body.transform.rotation;
            poser.GetHumanPose(ref pose);
            for (int i = 0; i < gripMuscles.Length; i++) pose.muscles[gripMuscles[i]] = gripValues[i];
            poser.SetHumanPose(ref pose);
            body.transform.SetPositionAndRotation(keepPos, keepRot);
        }

        void OnDestroy() { poser?.Dispose(); }

        Transform lIdx, lLit;
        void OrientLeftHand()
        {
            if (lIdx == null) { lIdx = body.GetBoneTransform(HumanBodyBones.LeftIndexProximal); lLit = body.GetBoneTransform(HumanBodyBones.LeftLittleProximal); }
            if (lMid == null || lIdx == null || lLit == null) return;
            var h = lHand.position;
            var f = (lMid.position - h).normalized;
            var palmN = Vector3.Cross(lIdx.position - h, lLit.position - h).normalized;     // out of the left palm
            palmN = Vector3.ProjectOnPlane(palmN, f).normalized;
            if (palmN.sqrMagnitude < .5f) return;
            var f2 = (gun.right * .8f + gun.up * .45f).normalized;
            var p2 = Vector3.ProjectOnPlane(gun.up * .85f - gun.right * .35f, f2).normalized;
            var r = Quaternion.LookRotation(f2, p2) * Quaternion.Inverse(Quaternion.LookRotation(f, palmN));
            lHand.rotation = r * lHand.rotation;
        }

        Transform lUp, lLow, lHand, lMid, fore;
        /// <summary>The left hand onto the handguard (the Fore mark): the forearm placed from the lower left as the old
        /// sleeve came in. The clip only holds the gun in the right hand.</summary>
        void LeftHandOnGun(Transform cam)
        {
            if (lUp == null)
            {
                lUp = body.GetBoneTransform(HumanBodyBones.LeftUpperArm); lLow = body.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                lHand = body.GetBoneTransform(HumanBodyBones.LeftHand); lMid = body.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
                fore = gun.Find("Fore");
            }
            if (lUp == null || lLow == null || lHand == null || fore == null) return;
            // the support hand under the handguard: palm up against it, fingers round its right side; then the forearm
            // brought onto it from the lower left (twice: turning the hand moves the palm)
            var from = cam.TransformPoint(new Vector3(-.12f, -.42f, .16f));
            for (int it = 0; it < 2; it++)
            {
                OrientLeftHand();
                var palm = lMid != null ? Vector3.Lerp(lHand.position, lMid.position, .55f) : lHand.position;
                var target = fore.position - (palm - lHand.position) - gun.up * .025f;
                float lb = (lHand.position - lLow.position).magnitude;
                var dir = (target - from).normalized;
                lLow.position = target - dir * lb;
                lLow.rotation = Quaternion.FromToRotation(lHand.position - lLow.position, target - lLow.position) * lLow.rotation;
            }
            OrientLeftHand();
        }

        void LeftElbowDown(Transform cam)
        {
            if (lUp == null)
            {
                lUp = body.GetBoneTransform(HumanBodyBones.LeftUpperArm); lLow = body.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                lHand = body.GetBoneTransform(HumanBodyBones.LeftHand);
            }
            if (lUp == null || lLow == null || lHand == null) return;
            Vector3 S = lUp.position, T = lHand.position; var handRot = lHand.rotation;
            float a = (lLow.position - S).magnitude, b = (T - lLow.position).magnitude, d = Mathf.Clamp((T - S).magnitude, .01f, a + b - .001f);
            var dir = (T - S).normalized;
            // the pole: down and to the left of the camera
            var pole = Vector3.ProjectOnPlane(-cam.up * 1f - cam.right * .55f, dir).normalized;
            float x = (a * a - b * b + d * d) / (2 * d), h = Mathf.Sqrt(Mathf.Max(0, a * a - x * x));
            var E = S + dir * x + pole * h;
            lUp.rotation = Quaternion.FromToRotation(lLow.position - S, E - S) * lUp.rotation;
            lLow.rotation = Quaternion.FromToRotation(lHand.position - lLow.position, T - lLow.position) * lLow.rotation;
            lHand.rotation = handRot;
        }

        void ApplyReload()
        {
            if (handL != null) handL.SetLocalPositionAndRotation(reload.Hand.T, reload.Hand.R);
            if (mag == null) return;
            if (!magHome)
            {
                magHomePos = gun.InverseTransformPoint(mag.position); magHomeRot = Quaternion.Inverse(gun.rotation) * mag.rotation; magHome = true;
            }
            var m = reload.Mag;
            mag.SetPositionAndRotation(gun.TransformPoint(m.R * magHomePos + m.T), gun.rotation * (m.R * magHomeRot));
            foreach (var r in magRenderers ??= mag.GetComponentsInChildren<Renderer>(true)) r.enabled = reload.MagVisible;
        }
        Renderer[] magRenderers;

        // ---------------------------------------------------------------- the authored arms (fps/ak74m)
        static readonly int ArmSpeedId = Animator.StringToHash("ArmSpeed");
        string armState; float armT, shotT; bool armWasGround = true, armWasReload, armWasHolster, armWasSwitch;
        Vector3 eyeLocal; bool eyeKnown;

        float ArmLen(string state)
        {
            if (armsAnim == null || armsAnim.runtimeAnimatorController == null) return 1f;
            string clip = state == "NotDraw" ? "Not_Draw" : state == "StartJump" ? "Start_Jump" : state == "LoopJump" ? "Loop_Jump" : state == "StopJump" ? "Stop_Jump"
                        : state == "ReloadFast" ? "Reload_Fast" : state == "ReloadComplete" ? "Reload_Complete" : state;
            foreach (var c in armsAnim.runtimeAnimatorController.animationClips) if (c != null && (c.name == clip || c.name.EndsWith(clip))) return Mathf.Max(.02f, c.length);
            return 1f;
        }

        void PlayArm(string state, float fade, float speed, bool restart = false)
        {
            if (armsAnim == null || !armsAnim.HasState(0, Animator.StringToHash(state))) return;
            armsAnim.SetFloat(ArmSpeedId, speed);
            if (restart || fade <= 0) armsAnim.Play(state, 0, 0f); else armsAnim.CrossFadeInFixedTime(state, fade, 0, 0f);
            armState = state; armT = 0;
        }

        /// <summary>The authored clips from the game state: reloads fitted to the reload time, draw / holster, the jump,
        /// a shot restarting the recoil clip, otherwise walk (by speed) or idle.</summary>
        void ArmsAnim(PlayerMotor m, Gunner g, float dt)
        {
            if (armsAnim == null) return;
            armT += dt; shotT -= dt;
            bool reloading = g != null && g.ReloadT > 0, switching = g != null && g.SwitchT > 0;
            if (reloading && !armWasReload)
            {
                string st = g.ReloadEmpty ? "ReloadComplete" : "ReloadFast";
                float dur = (float)(g.ReloadDur > 0 ? g.ReloadDur : g.Gun.Reload);
                PlayArm(st, .08f, ArmLen(st) / Mathf.Max(.2f, dur));
            }
            armWasReload = reloading;
            if (reloading) return;
            if (m.Holstered)
            {
                if (!armWasHolster) PlayArm("NotDraw", .06f, 1f);
                armWasHolster = true; return;
            }
            if (armWasHolster || (switching && !armWasSwitch)) PlayArm("Draw", .06f, switching ? ArmLen("Draw") / .45f : 1f);
            armWasHolster = false; armWasSwitch = switching;
            if (!m.OnGround)
            {
                if (armWasGround) PlayArm("StartJump", .06f, 1f);
                else if (armState == "StartJump" && armT > ArmLen("StartJump")) PlayArm("LoopJump", .1f, 1f);
                armWasGround = false; return;
            }
            if (!armWasGround) { PlayArm("StopJump", .05f, 1f); armWasGround = true; return; }
            if ((armState == "StopJump" || armState == "Draw" || armState == "NotDraw" || armState == "ReloadFast" || armState == "ReloadComplete") && armT < ArmLen(armState) / Mathf.Max(.05f, armsAnim.GetFloat(ArmSpeedId)) - .05f) return;
            if (shotT > 0) return;
            float v = Mathf.Sqrt((float)(m.Vx * m.Vx + m.Vz * m.Vz));
            string want = v > .8f ? "Walk" : "Idle";
            float sp = want == "Walk" ? Mathf.Clamp(v / 4f, .7f, 1.7f) : 1f;
            if (armState != want) PlayArm(want, .25f, sp); else armsAnim.SetFloat(ArmSpeedId, sp);
        }

        /// <summary>The authored arms: the model's eye on our eye (with the old sway / bob / recoil springs on top); aiming
        /// turns and moves the model so the rear notch and the front post lie on the view axis.</summary>
        void AlignArms()
        {
            var cam = worldCam.transform;
            if (!eyeKnown && eye != null) { eyeLocal = arms.InverseTransformPoint(eye.position); eyeKnown = true; }
            var offP = new Vector3(offPos.x, offPos.y, -offPos.z) * (1 - ads * .7f) + armsShift * (1 - ads);
            var offR = ToUnity(Euler3(offRot * (1 - ads * .6f)));
            var eyeRot = cam.rotation * offR; var eyePos = cam.position + cam.rotation * offP;
            arms.rotation = eyeRot;
            arms.position = eyePos - (arms.TransformPoint(eyeLocal) - arms.position);
            if (ads > .001f && sightRear != null && sightFront != null)
            {
                Vector3 r = sightRear.position, f = sightFront.position;
                var q = Quaternion.FromToRotation((f - r).normalized, cam.forward);
                var adsRot = q * arms.rotation; var adsPos = r + q * (arms.position - r);
                adsPos += cam.position + cam.forward * adsEye - r;
                arms.SetPositionAndRotation(Vector3.Lerp(arms.position, adsPos, ads), Quaternion.Slerp(arms.rotation, adsRot, ads));
            }
            if (vmCam != null)
            {
                vmCam.transform.SetPositionAndRotation(cam.position, cam.rotation);
                vmCam.fieldOfView = Mathf.Lerp(armsFov, armsFov * Mathf.Pow(Mathf.Max(1f, zoom) / 75f, .25f), ads);
            }
        }

        /// <summary>Moves the arms so the gun in the right hand sits on the old pose in front of the world camera.</summary>
        public void Align()
        {
            if (arms != null && worldCam != null) { AlignArms(); return; }
            if (worldCam == null || body == null || gun == null || muzzle == null) return;
            var cam = worldCam.transform;
            if (hands == null) GripLeft();
            // the gun root in Unity camera space: hip (muzzle on the old muzzle) → aim (rear sight on the axis)
            Target(HipPos, HipRot * (1 - ads), out var mp, out var hr);
            Vector3 hipRoot = mp - hr * muzzle.localPosition;
            Vector3 sightLocal = sight != null ? sight.localPosition : new Vector3(0, .054f, muzzle.localPosition.z - MuzzleAhead);
            Vector3 adsRoot = new Vector3(0, 0, AdsAhead) - sightLocal;
            var rootRot = Quaternion.Slerp(hr, Quaternion.identity, ads);
            var rootPos = Vector3.Lerp(hipRoot, adsRoot, ads);
            // the old offsets (sway, bob, springs, dips) in three.js camera space → Unity
            rootPos += new Vector3(offPos.x, offPos.y, -offPos.z);
            rootRot = ToUnity(Euler3(offRot)) * rootRot;
            Vector3 want = cam.TransformPoint(rootPos); var wantRot = cam.rotation * rootRot;
            var b = body.transform;
            var d = wantRot * Quaternion.Inverse(gun.rotation);
            b.SetPositionAndRotation(want + d * (b.position - gun.position), d * b.rotation);
            // the left hand stays where the rifle-aim clip holds it (on the handguard: the gun was fitted between both palms
            // when the rig was built); the elbow is folded down and out with a two-bone IK so the forearm comes up from the
            // lower left of the screen (the clip's elbow sat level with the gun: a long sleeve across the view)
            if (hands == null) LeftElbowDown(cam);
            ApplyReload();
            if (vmCam != null)
            {
                vmCam.transform.SetPositionAndRotation(cam.position, cam.rotation);
                vmCam.fieldOfView = Mathf.Lerp(Fov, Fov * Mathf.Pow(Mathf.Max(1f, zoom) / 75f, .25f), ads);
            }
        }
    }
}
