// T4.2 — the player's own soldier, seen in the third-person view (the default; first person is a setting): our
// soldier model with the Mixamo rifle set (the enemies' controller: eight-way walk / run / sprint / crouch-walk blend
// trees, aim, crouch), the AK-74M in the right hand and the left hand kept on the handguard (GunHold), the spine bent
// with the camera pitch. In the first-person view the body only casts its shadow.
using BQ.Core.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace BQ.Gameplay
{
    [DefaultExecutionOrder(-40)]
    public sealed class TpsBody : MonoBehaviour
    {
        public Animator an;
        public GunHold hold;
        public Transform gun, muzzle, eject;
        [Header("The pistol (slot 2)")]
        [Tooltip("The silenced pistol in the right hand (fitted in the Mixamo pistol-aim pose), hidden while the rifle is out")]
        public Transform pistol, pistolMuzzle, pistolEject;
        public Vector3 pistolLeftPos; public Quaternion pistolLeftRot = Quaternion.identity;
        Vector3 rifleLeftPos; Quaternion rifleLeftRot = Quaternion.identity; Transform rifleMag, rifleMuzzle, rifleEject; bool rifleKnown, pistolOut;
        string upper;         // the action layer's resting state: "Empty" or "PistolAim" (the pistol held up over any gait)
        /// <summary>The weapon in the hand now (the shot's flash, the casings).</summary>
        public Transform Held => pistolOut && pistol != null ? pistol : gun;

        /// <summary>The rifle ↔ the pistol: which is shown, GunHold's weapon, the flash and casing marks.</summary>
        void UsePistol(bool on)
        {
            if (pistol == null || hold == null || on == pistolOut) return;
            if (!rifleKnown) { rifleLeftPos = hold.leftPos; rifleLeftRot = hold.leftRot; rifleMag = hold.mag; rifleMuzzle = muzzle; rifleEject = eject; rifleKnown = true; }
            if (on) EndAction();
            pistolOut = on;
            pistol.gameObject.SetActive(on);
            if (on)
            {
                hold.SetGun(pistol, pistolLeftPos, pistolLeftRot, null);   // (puts the rifle back on its home in the hand first)
                Sling(true);
            }
            else
            {
                Sling(false);
                hold.SetGun(gun, rifleLeftPos, rifleLeftRot, rifleMag);
            }
            muzzle = on ? pistolMuzzle : rifleMuzzle; eject = on ? pistolEject : rifleEject;
        }

        [Tooltip("The rifle slung on the back while the pistol is out: its pose in the upper chest's space (fitted at setup); " +
                 "zero = hidden instead")]
        public Vector3 slingPos; public Quaternion slingRot = Quaternion.identity;
        Transform rifleHand; Vector3 rifleHomePos; Quaternion rifleHomeRot;

        /// <summary>The rifle onto the back (the upper chest carries it) or back into the right hand on its home pose.</summary>
        void Sling(bool on)
        {
            if (gun == null) return;
            if (slingPos == Vector3.zero) { gun.gameObject.SetActive(!on); return; }
            var sl = gun.GetComponent<SlungRifle>();
            if (on)
            {
                var chest = an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest);
                if (chest == null) { gun.gameObject.SetActive(false); return; }
                rifleHand = gun.parent; rifleHomePos = gun.localPosition; rifleHomeRot = gun.localRotation;
                gun.SetParent(transform, true);
                if (sl == null) sl = gun.gameObject.AddComponent<SlungRifle>();
                sl.body = transform; sl.chest = chest; sl.offset = slingPos; sl.rot = slingRot; sl.enabled = true;
            }
            else if (rifleHand != null)
            {
                if (sl != null) sl.enabled = false;
                gun.SetParent(rifleHand, false); gun.SetLocalPositionAndRotation(rifleHomePos, rifleHomeRot);
            }
            gun.gameObject.SetActive(true);
        }

        void Upper(string state)
        {
            if (upper == state || !Has(1, state)) return;
            upper = state; an.CrossFadeInFixedTime(state, .2f, 1);
        }
        Renderer[] rends;
        string pose;
        static readonly int MoveXId = Animator.StringToHash("MoveX"), MoveZId = Animator.StringToHash("MoveZ"), GroundSpeedId = Animator.StringToHash("GroundSpeed");

        void Awake()
        {
            if (an == null) an = GetComponent<Animator>();
            rends = GetComponentsInChildren<Renderer>(true);
        }

        /// <summary>Visible (third person) or a shadow only (first person).</summary>
        public void Show(bool on)
        {
            if (rends == null) rends = GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends) if (r != null) r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        }

        static readonly int ActionSpeedId = Animator.StringToHash("ActionSpeed"), PoseSpeedId = Animator.StringToHash("PoseSpeed");
        string action;        // the upper-body action playing (layer 1), null = none
        float actionEnd;      // its end in the action's own clock (s)
        float actT;           // time in the action
        Transform magHome; Vector3 magPos; Quaternion magRot; Transform lHand; Renderer[] magR;

        bool Has(int layer, string state) => an.HasState(layer, Animator.StringToHash(state));

        /// <summary>An action clip on the upper body (layer 1) — or the full body when prone (base layer): played from
        /// <paramref name="from"/> to <paramref name="to"/> (normalised) in <paramref name="secs"/>.</summary>
        bool Act(string state, float from, float to, float secs)
        {
            int layer = state.StartsWith("Prone") ? 0 : 1;
            if (!Has(layer, state)) return false;
            float len = ClipLength(layer, state);
            an.SetFloat(ActionSpeedId, Mathf.Max(.05f, (to - from) * len / Mathf.Max(.05f, secs)));
            an.CrossFadeInFixedTime(state, .12f, layer, from * len);
            if (layer == 0) pose = state; else upper = state;
            action = state; actT = 0; actionEnd = secs;
            return true;
        }

        float ClipLength(int layer, string state)
        {
            foreach (var c in an.runtimeAnimatorController.animationClips) if (c != null && ClipFor(state) == c.name) return c.length;
            return 2f;
        }

        static string ClipFor(string state) => state switch
        {
            "Reload" => "aim reload", "ReloadWalk" => "aim walk reload", "ReloadCrouch" => "crouch aim reload", "ProneReload" => "prone reload",
            "Grenade" => "aim grenade", "GrenadeWalk" => "aim walk grenade", "GrenadeCrouch" => "crouch grenade", "ProneGrenade" => "prone grenade",
            "Knife" => "knife stab", _ => state
        };

        void EndAction()
        {
            if (action == null) return;
            string rest = pistolOut && Has(1, "PistolAim") ? "PistolAim" : "Empty";
            if (!action.StartsWith("Prone") && Has(1, rest)) { an.CrossFadeInFixedTime(rest, .2f, 1); upper = rest; }
            action = null; MagHome();
        }

        /// <summary>The magazine during a reload clip: out of the well into the left hand (20 %), dropped (32 %), a new
        /// one in the hand (45 %), seated (60 %) — the old engine's timing.</summary>
        void MagDuringReload(float u)
        {
            if (hold == null || hold.mag == null) return;
            if (magHome == null)
            {
                magHome = hold.mag.parent; magPos = hold.mag.localPosition; magRot = hold.mag.localRotation;
                magR = hold.mag.GetComponentsInChildren<Renderer>(true);
                lHand = an.GetBoneTransform(HumanBodyBones.LeftHand);
            }
            bool inHand = (u > .2f && u < .32f) || (u > .45f && u < .6f), shown = !(u >= .32f && u <= .45f);
            if (inHand && lHand != null && hold.mag.parent != lHand) hold.mag.SetParent(lHand, true);
            if (!inHand && hold.mag.parent != magHome) { hold.mag.SetParent(magHome, false); hold.mag.SetLocalPositionAndRotation(magPos, magRot); }
            foreach (var r in magR) r.enabled = shown;
        }

        void MagHome()
        {
            if (hold == null || hold.mag == null || magHome == null) return;
            if (hold.mag.parent != magHome) { hold.mag.SetParent(magHome, false); hold.mag.SetLocalPositionAndRotation(magPos, magRot); }
            foreach (var r in magR) r.enabled = true;
        }

        /// <summary>The animator's speed that plays it on the game's clock: the game steps at most .05 s a frame, the
        /// animator the real frame time — below 20 fps the clips ran ahead of the game (a grenade throw over in a frame).</summary>
        public static float GameClock(float gameDt)
        {
            float real = Time.deltaTime;
            return real > 1e-5f ? Mathf.Clamp(gameDt / real, 0, 1) : 1;
        }

        /// <summary>Follows the motor: feet, facing the aim, the clip for the gait and stance, the move direction, the
        /// aim pitch; the actions (reload, grenade, knife) as Mixamo clips on the upper body, as the old engine.</summary>
        [System.NonSerialized] public Vector3 hitFrom;   // the last hit's source (PlayerController.Hit)
        [System.NonSerialized] public string hitPart;
        [System.NonSerialized] public double hitAt = -99;
        string deathPose;

        /// <summary>The death clip, chosen once: away from the last hit (≤ 1 s before) — from the front (the head: the
        /// headshot clip), the back, the right, the left (the right one mirrored); prone, the prone death.</summary>
        string Death(PlayerMotor m, bool prone)
        {
            if (deathPose != null) return deathPose;
            string d = "DeathFront";
            if (prone && Has(0, "DeathProne")) d = "DeathProne";
            else if (m.Time - hitAt < 1)
            {
                var to = hitFrom - transform.position; to.y = 0;
                if (to.sqrMagnitude > .01f)
                {
                    float a = Vector3.SignedAngle(transform.forward, to, Vector3.up);
                    d = Mathf.Abs(a) < 60 ? (hitPart == "head" && Has(0, "DeathHead") ? "DeathHead" : "DeathFront")
                        : Mathf.Abs(a) > 120 ? "DeathBack" : a > 0 ? "DeathRight" : "DeathLeft";
                    if (!Has(0, d)) d = "DeathFront";
                }
            }
            return deathPose = d;
        }

        // ---- foot IK (Q33 M2): on slopes and steps the feet stand on the ground the clip's flat floor assumed ----
        [Tooltip("Foot IK on the ground under each foot (needs the base layer's IK pass)")]
        public bool footIk = true;
        public LayerMask groundMask = 1;   // Default: the terrain and the props' colliders (the player has none)
        float footW;                       // eased in on the ground, out in the air / prone / dead
        float hipDrop;                     // the hips lowered so the lower foot reaches (m, ≤ 0)
        const float FootReach = .55f;      // how far below / above the root a foot may be put

        /// <summary>(8.12, FootSlipTests at 120 fps) the clips' own speeds (EnemySetup.DefaultSpeed) a little short of their strides: the
        /// planted foot was pushed back at 5–16 % of the body's speed (run −5…−10 %, crouch −14 %, sprint −16 %) — played that much slower.</summary>
        static float StrideFix(string pose) => pose == "Sprint" ? .86f : pose == "CrouchWalk" ? .88f : pose == "Run" ? .93f : 1f;

        void OnAnimatorIK(int layer)
        {
            if (layer != 0 || !footIk) return;
            float dt = Time.deltaTime * an.speed;
            footW = Mathf.MoveTowards(footW, footWant ? 1 : 0, dt * 6);
            if (footW <= 1e-3f) { hipDrop = 0; return; }
            float rootY = transform.position.y, lo = 0;
            var lf = Foot(AvatarIKGoal.LeftFoot, rootY, ref lo); var rf = Foot(AvatarIKGoal.RightFoot, rootY, ref lo);
            hipDrop = Mathf.Lerp(hipDrop, lo, Mathf.Min(1, dt * 12));
            an.bodyPosition += Vector3.up * hipDrop * footW;
            Place(AvatarIKGoal.LeftFoot, lf); Place(AvatarIKGoal.RightFoot, rf);
        }

        struct FootHit { public bool ok; public Vector3 pos; public Quaternion rot; }

        /// <summary>The ground under a foot's animated place: its height above the flat floor (the root) kept, the sole
        /// turned to the ground's normal; <paramref name="lo"/> = the lowest ground found below the root.</summary>
        FootHit Foot(AvatarIKGoal goal, float rootY, ref float lo)
        {
            var p = an.GetIKPosition(goal); var r = an.GetIKRotation(goal);
            var from = new Vector3(p.x, rootY + FootReach, p.z);
            if (!Physics.Raycast(from, Vector3.down, out var hit, FootReach * 2, groundMask, QueryTriggerInteraction.Ignore) || hit.normal.y < .5f)
                return default;
            float d = hit.point.y - rootY;
            lo = Mathf.Min(lo, d);
            var up = Quaternion.FromToRotation(Vector3.up, hit.normal);
            return new FootHit { ok = true, pos = new Vector3(p.x, p.y + d, p.z), rot = up * r };
        }

        void Place(AvatarIKGoal goal, FootHit h)
        {
            if (!h.ok) { an.SetIKPositionWeight(goal, 0); an.SetIKRotationWeight(goal, 0); return; }
            an.SetIKPosition(goal, h.pos); an.SetIKRotation(goal, h.rot);
            an.SetIKPositionWeight(goal, footW); an.SetIKRotationWeight(goal, footW * .7f);
        }

        bool footWant;

        float bodyYaw = float.NaN;   // the feet's facing (Unity degrees); standing still it lags the view
        int turning;                 // turning in place: −1 left, 1 right, 0 no
        float airT, landT;           // time off the ground; the landing clip's time left
        public const float TurnStart = 50, TurnRate = 145;

        /// <summary>The body's facing: moving, aiming, firing, in an action or prone it follows the view; standing idle the
        /// feet stay put while the spine turns (GunHold.aimYaw), and past <see cref="TurnStart"/>° they step round (turn
        /// clips, <see cref="TurnRate"/>°/s ≈ the clip's 90° in .62 s) until facing the view again.</summary>
        float Facing(PlayerMotor m, bool engaged, double sp, float dt)
        {
            float view = (float)(-m.Yaw * Mathf.Rad2Deg);
            if (float.IsNaN(bodyYaw)) bodyYaw = view;
            bool idle = sp < .3 && m.OnGround && !m.Dead && m.ProneT < .1 && !engaged;
            float d = Mathf.DeltaAngle(bodyYaw, view);
            if (!idle) { turning = 0; bodyYaw = Mathf.MoveTowardsAngle(bodyYaw, view, 720 * dt); return view; }
            if (turning == 0 && Mathf.Abs(d) > TurnStart) turning = d > 0 ? 1 : -1;
            if (turning != 0)
            {
                bodyYaw = Mathf.MoveTowardsAngle(bodyYaw, view, TurnRate * dt);
                if (Mathf.Abs(Mathf.DeltaAngle(bodyYaw, view)) < 4) turning = 0;
            }
            return view;
        }

        public void Sync(PlayerMotor m, Gunner g, Grenades nades, float knifeT, float dt)
        {
            if (an == null) { transform.SetPositionAndRotation(MapRuntime.ToUnity(m.X, m.Y, m.Z), Quaternion.Euler(0, (float)(-m.Yaw * Mathf.Rad2Deg), 0)); return; }
            an.speed = GameClock(dt);
            double sp = System.Math.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz);
            bool prone = m.ProneT > .5 && Has(0, "ProneIdle"), crouch = !prone && (m.Crouch || m.Prone);
            bool reloading = g != null && g.ReloadT > 0, throwing = nades != null && nades.ThrowT > 0, knifing = knifeT > 0;
            UsePistol(g != null && g.Wi == 1 && !m.Dead);
            if (pistolOut) pistol.gameObject.SetActive(!(throwing || knifing));   // throwing / the knife: the pistol put away a moment
            bool engaged = action != null || reloading || throwing || knifing || m.AdsT > .1 || (g != null && g.FireCd > 0);
            float view = Facing(m, engaged, sp, dt);
            transform.SetPositionAndRotation(MapRuntime.ToUnity(m.X, m.Y, m.Z), Quaternion.Euler(0, bodyYaw, 0));
            // the jump: off the ground after a take-off (or a fall longer than a step down); a landing clip after a real fall
            if (!m.OnGround) airT += dt; else { if (airT > .3f) landT = .28f; airT = 0; }
            landT = Mathf.Max(0, landT - dt);
            bool air = !m.OnGround && !m.Dead && m.ProneT < .1 && (m.Vy > 2 || airT > .15f) && Has(0, "JumpLoop");
            footWant = m.OnGround && !m.Dead && m.ProneT < .1 && !m.Sprinting && landT <= 0;
            // the action layer: start / finish
            if (action != null) actT += dt;
            if (action != null && (actT > actionEnd + .05f || (action.Contains("Reload") && !reloading))) EndAction();
            // a throw or the knife during a reload clip (the game allows it, as the old one): the throw / stab is shown, the
            // rest of the reload goes on with the view model's hand path
            if (action != null && action.Contains("Reload") && ((throwing && nades.ThrowT > .45) || knifing)) EndAction();
            if (action == null && !m.Dead)
            {
                float dur = g != null ? (float)(g.ReloadDur > 0 ? g.ReloadDur : g.Gun.Reload) : 2.3f;
                if (reloading && g.ReloadT > dur - .2f && !pistolOut)
                    Act(prone ? "ProneReload" : crouch ? "ReloadCrouch" : sp > .6 ? "ReloadWalk" : "Reload", 0, 1, (float)g.ReloadT);
                else if (throwing && nades.ThrowT > .45)
                    Act(prone ? "ProneGrenade" : crouch ? "GrenadeCrouch" : sp > .6 ? "GrenadeWalk" : "Grenade", .3f, .72f, (float)nades.ThrowT);
            }
            // the knife is not a clip: GunHold's right-arm stab over the aim pose, the rifle in the left hand
            bool fullBody = action != null && action.StartsWith("Prone");
            // the action layer at rest: the pistol held up in both hands over any gait (the legs keep the rifle gaits)
            if (action == null) Upper(pistolOut && !m.Dead && m.ProneT < .5 ? "PistolAim" : "Empty");
            // stance changes: crouch → prone and back as their clips, played over the motor's change (ProneT eases in
            // ~.67 s to 95 %: the 1.8 s clips at ×2.7)
            bool down = !m.Dead && m.Prone && m.ProneT < .9 && Has(0, "CrouchToProne");
            bool upT = !m.Dead && !m.Prone && m.ProneT > .1 && Has(0, "ProneToCrouch") && (pose == "ProneIdle" || pose == "ProneCrawl" || pose == "ProneToCrouch" || pose == "CrouchToProne");
            an.SetFloat(PoseSpeedId, 2.7f);
            string turn = turning == 0 ? null : crouch ? (turning > 0 ? "CrouchTurnRight" : "CrouchTurnLeft") : (turning > 0 ? "TurnRight" : "TurnLeft");
            if (!m.Dead) deathPose = null;
            string want = m.Dead ? Death(m, prone)
                : fullBody ? action
                : down ? "CrouchToProne" : upT ? "ProneToCrouch"
                : prone ? (sp > .1 && Has(0, "ProneCrawl") ? "ProneCrawl" : "ProneIdle")
                : air ? (m.Vy > 1.5 && airT < .3f && Has(0, "JumpUp") ? "JumpUp" : "JumpLoop")
                : landT > 0 && sp < 3 && Has(0, "JumpDown") ? "JumpDown"
                : turn != null && Has(0, turn) ? turn
                : crouch ? (sp > .4 ? "CrouchWalk" : "CrouchAim")
                : m.Sprinting ? "Sprint" : sp > 2.8 ? "Run" : sp > .4 ? "Walk"
                : "Aim";   // holstered too: the aim pose with the arm lowered (GunHold.lower)
            if (want != pose && Has(0, want)) { pose = want; an.CrossFadeInFixedTime(want, want.StartsWith("Death") ? .1f : want.StartsWith("Prone") || want.Contains("ToProne") ? .3f : want.StartsWith("Jump") ? .1f : .2f); }
            // a turn longer than the clip's 90°: step again
            else if (want == turn && !an.IsInTransition(0) && an.GetCurrentAnimatorStateInfo(0).normalizedTime > .95f) an.CrossFadeInFixedTime(want, .15f, 0, 0);
            if (sp > .05)
            {
                var local = Quaternion.Inverse(transform.rotation) * new Vector3((float)m.Vx, 0, (float)-m.Vz);
                local.y = 0; local.Normalize();
                an.SetFloat(MoveXId, local.x, .12f, dt); an.SetFloat(MoveZId, local.z, .12f, dt);
            }
            an.SetFloat(GroundSpeedId, Mathf.Max(prone ? .15f : .5f, (float)sp * StrideFix(pose)));   // the gait plays at the real ground speed (no sliding)
            if (hold != null)
            {
                bool clipAct = action != null;
                // sprinting, holstered, prone and in an action clip: the rifle is carried as the clip carries it; aiming,
                // the spine follows the view and the left hand stays on the handguard
                bool aimPose = !clipAct && !prone && (want == "Aim" || want == "Walk" || want == "Run" || want == "CrouchAim" || want == "CrouchWalk"
                    || want.StartsWith("Jump") || want == turn);
                // the spine takes the view's yaw the feet have not (yet) turned to
                hold.aimYaw = Mathf.Clamp(Mathf.DeltaAngle(bodyYaw, view), -75, 75);
                hold.lean = m.Dead || prone ? 0 : (float)m.LeanT;
                hold.kick = g != null && !m.Dead ? (float)g.Kick * (prone ? .4f : 1) : 0; hold.kickRoll = g != null ? (float)g.KickRoll : 0;
                bool reloadClip = clipAct && !fullBody && action.Contains("Reload");
                bool throwClip = clipAct && !fullBody && action.Contains("Grenade");
                hold.pitch = aimPose && !m.Holstered ? Mathf.Clamp((float)m.Pitch, -1.1f, 1.1f) : 0;
                hold.lower = Mathf.MoveTowards(hold.lower, m.Holstered && aimPose && !m.Dead ? 1 : 0, dt * 5);   // X: low ready
                // the barrel exactly along the view (the clips hold it ~21° left), eased in / out with the aim pose; in a
                // reload clip the rifle faces forward too but keeps half of the clip's upward tip (magazine change)
                hold.aim = Mathf.MoveTowards(hold.aim, aimPose || reloadClip ? 1 : 0, dt * 5);
                hold.aimPitch = Mathf.MoveTowards(hold.aimPitch, reloadClip ? .5f : 1, dt * 5);
                // throwing and the knife: the rifle in the left hand at low ready, the right arm free
                hold.support = Mathf.MoveTowards(hold.support, (throwClip || knifing) && !prone && !m.Dead && !pistolOut ? 1 : 0, dt * 8);
                hold.stab = knifing && !prone && !m.Dead ? Mathf.Clamp01(1 - knifeT / .5f) : -1;
                // without a reload clip: the view model's reload path for the left hand and the magazine
                float rp = !clipAct && reloading ? (float)(1 - g.ReloadT / (g.ReloadDur > 0 ? g.ReloadDur : g.Gun.Reload)) : 0;
                hold.reload = ViewmodelReload.At(rp, g != null && g.ReloadEmpty);
                float w = m.Dead || clipAct || prone || (pistolOut && (throwing || knifing)) ? 0 : 1;
                hold.weight = Mathf.MoveTowards(hold.weight, w, dt * 6);
                hold.magFree = clipAct && action.Contains("Reload");
                if (hold.magFree) MagDuringReload(Mathf.Clamp01(actT / Mathf.Max(.05f, actionEnd)));
            }
        }
    }
}
