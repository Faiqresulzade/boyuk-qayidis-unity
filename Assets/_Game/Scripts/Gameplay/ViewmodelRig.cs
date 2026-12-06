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
            pistolOut = pistol != null && g != null && g.Wi == 1;
            pistolReload = pistolOut && g.ReloadT > 0 ? (float)(1 - g.ReloadT / (g.ReloadDur > 0 ? g.ReloadDur : g.Gun.Reload)) : 0;
        }

        // ---- the pistol (slot 2) in first person: the arms rig authored for the AK-74M carries it — the rifle parts hidden,
        // the pistol held before the eye, both arms brought onto it by a two-bone IK after the clip (its walk / shot sway
        // stays in the shoulders and the springs); the right hand on the grip as it holds the AK's, the left one mirrored
        // round it. Sights: the rear notch and the front post on the slide (aiming: on the view axis, .32 m ahead).
        [Header("Pistol (slot 2)")]
        public Transform pistol;
        [Tooltip("The AK-74M's renderers in this rig: hidden while the pistol is out")] public Renderer[] rifleParts;
        [Tooltip("The pistol's grip at the hip, camera space (m), and its turn (degrees: pitch, yaw, roll)")]
        // chosen on screen (Q33 M5, 4 × 3 framings): the slide top and its sights seen, the hands under it, the arms coming
        // straight up from the lower corners; added to the arms' own shift (armsShift: .04, −.06, .12 → .06, −.075, .46)
        public Vector3 pistolHip = new Vector3(.02f, -.015f, .34f), pistolHipRot = new Vector3(4f, -3f, 0);
        public float pistolAdsEye = .32f;
        [Tooltip("The right palm on the pistol (pistol space, m): below its origin so the hands stay under the slide")]
        public Vector3 pistolPalm = new Vector3(0, -.03f, -.005f);
        [Tooltip("The left wrist turned about its own bone axis after the mirror (degrees): the fingers round the right hand")]
        public float pistolLeftTwist = -90f;   // of 0 / ±90 / 180: the left hand cups the right one from below
        public Vector3 pistolLeftOffset = new Vector3(-.03f, -.025f, -.015f);
        [System.NonSerialized] public bool pistolOut;
        float pistolReload;
        Transform pRUp, pRFo, pRWr, pLUp, pLFo, pLWr; Vector3 palmLocal; Quaternion wristOnGrip; bool pistolBones;

        bool PistolBones()
        {
            if (pistolBones) return pRWr != null && pLWr != null;
            pistolBones = true;
            Transform F(string start) { foreach (var t in arms.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith(start)) return t; return null; }
            pRUp = F("r_upperarm"); pRFo = F("r_forearm"); pRWr = F("r_wrist"); pLUp = F("l_upperarm"); pLFo = F("l_forearm"); pLWr = F("l_wrist");
            var mid = F("r_middle_low");
            if (pRWr == null || pLWr == null || pRFo == null || pLFo == null || gun == null) return false;
            // measured once on the authored pose: the right wrist relative to the AK (as it holds its grip), the palm in the wrist
            wristOnGrip = Quaternion.Inverse(gun.rotation) * pRWr.rotation;
            palmLocal = mid != null ? pRWr.InverseTransformPoint(Vector3.Lerp(pRWr.position, mid.position, .55f)) : Vector3.zero;
            return true;
        }

        void PistolArms(Transform cam, Vector3 eyePos, Quaternion eyeRot)
        {
            bool on = pistolOut && visible;
            if (pistol != null && pistol.gameObject.activeSelf != on) pistol.gameObject.SetActive(on);
            if (rifleParts != null) foreach (var r in rifleParts) if (r != null) r.enabled = !on;
            if (!on || !PistolBones()) return;
            // where the pistol is: at the hip (springs and sway from eyePos / eyeRot) → aimed (rear sight on the axis)
            var hipRot = eyeRot * Quaternion.Euler(pistolHipRot);
            // the reload: tipped up and in, lowered (the magazine change happens below the view)
            float rl = Mathf.Sin(Mathf.Clamp01(pistolReload) * Mathf.PI);
            hipRot = hipRot * Quaternion.Euler(-28 * rl, -18 * rl, 22 * rl);
            var hipPos = eyePos + eyeRot * (pistolHip + new Vector3(-.03f, -.06f, -.04f) * rl);
            Vector3 pos = hipPos; Quaternion rot = hipRot;
            var sight = pistol.Find("Sight");
            if (ads > .001f && sight != null)
            {
                var adsRot = cam.rotation; var sl = sight.localPosition;
                var adsPos = cam.position + cam.forward * pistolAdsEye - adsRot * Vector3.Scale(sl, pistol.lossyScale);
                pos = Vector3.Lerp(hipPos, adsPos, ads); rot = Quaternion.Slerp(hipRot, adsRot, ads);
            }
            pistol.SetPositionAndRotation(pos, rot);
            // the right wrist: as on the AK's grip, the palm on the pistol's grip (its origin)
            var rw = rot * wristOnGrip;
            var rwPos = pos + rot * pistolPalm - rw * Vector3.Scale(palmLocal, pRWr.lossyScale);
            // the left wrist: the right one mirrored about the pistol's vertical plane, wrapped round from the left, lower
            var rl2 = Quaternion.Inverse(rot) * rw; var rp = Quaternion.Inverse(rot) * (rwPos - pos);
            var lw = rot * new Quaternion(rl2.x, -rl2.y, -rl2.z, rl2.w) * Quaternion.AngleAxis(pistolLeftTwist, Vector3.up);
            var lwPos = pos + rot * new Vector3(-rp.x + pistolLeftOffset.x, rp.y + pistolLeftOffset.y, rp.z + pistolLeftOffset.z);
            Reach(pRUp, pRFo, pRWr, rwPos, rw);
            Reach(pLUp, pLFo, pLWr, lwPos, lw);
        }

        /// <summary>Two-bone IK (upper arm → forearm → wrist), the elbow on the side the clip put it.</summary>
        static void Reach(Transform a0, Transform a1, Transform a2, Vector3 T, Quaternion R)
        {
            if (a0 == null || a1 == null || a2 == null) return;
            Vector3 S = a0.position;
            float a = (a1.position - S).magnitude, b = (a2.position - a1.position).magnitude;
            var d = T - S; float dl = Mathf.Clamp(d.magnitude, .01f, a + b - .001f); var dir = d.normalized;
            var pole = Vector3.ProjectOnPlane(a1.position - S, dir);
            if (pole.sqrMagnitude < 1e-8f) pole = Vector3.ProjectOnPlane(Vector3.down, dir);
            pole.Normalize();
            float x = (a * a - b * b + dl * dl) / (2 * dl), h = Mathf.Sqrt(Mathf.Max(0, a * a - x * x));
            var E = S + dir * x + pole * h;
            a0.rotation = Quaternion.FromToRotation(a1.position - S, E - S) * a0.rotation;
            a1.rotation = Quaternion.FromToRotation(a2.position - a1.position, T - a1.position) * a1.rotation;
            a2.rotation = R;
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
            if (pistolOut && !pistolBones) { arms.rotation = eyeRot; arms.position = eyePos - (arms.TransformPoint(eyeLocal) - arms.position); PistolBones(); }
            arms.rotation = eyeRot;
            arms.position = eyePos - (arms.TransformPoint(eyeLocal) - arms.position);
            if (ads > .001f && sightRear != null && sightFront != null && !pistolOut)
            {
                Vector3 r = sightRear.position, f = sightFront.position;
                var q = Quaternion.FromToRotation((f - r).normalized, cam.forward);
                var adsRot = q * arms.rotation; var adsPos = r + q * (arms.position - r);
                adsPos += cam.position + cam.forward * adsEye - r;
                arms.SetPositionAndRotation(Vector3.Lerp(arms.position, adsPos, ads), Quaternion.Slerp(arms.rotation, adsRot, ads));
            }
            PistolArms(cam, eyePos, eyeRot);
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
