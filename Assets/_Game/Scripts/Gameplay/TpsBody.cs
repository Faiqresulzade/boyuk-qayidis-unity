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

        static readonly int ActionSpeedId = Animator.StringToHash("ActionSpeed");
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
            if (layer == 0) pose = state;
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
            if (!action.StartsWith("Prone") && Has(1, "Empty")) an.CrossFadeInFixedTime("Empty", .2f, 1);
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
        public void Sync(PlayerMotor m, Gunner g, Grenades nades, float knifeT, float dt)
        {
            transform.SetPositionAndRotation(MapRuntime.ToUnity(m.X, m.Y, m.Z), Quaternion.Euler(0, (float)(-m.Yaw * Mathf.Rad2Deg), 0));
            if (an == null) return;
            an.speed = GameClock(dt);
            double sp = System.Math.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz);
            bool prone = m.ProneT > .5 && Has(0, "ProneIdle"), crouch = !prone && (m.Crouch || m.Prone);
            bool reloading = g != null && g.ReloadT > 0, throwing = nades != null && nades.ThrowT > 0, knifing = knifeT > 0;
            // the action layer: start / finish
            if (action != null) actT += dt;
            if (action != null && (actT > actionEnd + .05f || (action.Contains("Reload") && !reloading))) EndAction();
            if (action == null && !m.Dead)
            {
                float dur = g != null ? (float)(g.ReloadDur > 0 ? g.ReloadDur : g.Gun.Reload) : 2.3f;
                if (reloading && g.ReloadT > dur - .2f)
                    Act(prone ? "ProneReload" : crouch ? "ReloadCrouch" : sp > .6 ? "ReloadWalk" : "Reload", 0, 1, (float)g.ReloadT);
                else if (throwing && nades.ThrowT > .45)
                    Act(prone ? "ProneGrenade" : crouch ? "GrenadeCrouch" : sp > .6 ? "GrenadeWalk" : "Grenade", .3f, .72f, (float)nades.ThrowT);
            }
            // the knife is not a clip: GunHold's right-arm stab over the aim pose, the rifle in the left hand
            bool fullBody = action != null && action.StartsWith("Prone");
            string want = m.Dead ? (prone && Has(0, "DeathProne") ? "DeathProne" : "DeathFront")
                : fullBody ? action
                : prone ? (sp > .1 && Has(0, "ProneCrawl") ? "ProneCrawl" : "ProneIdle")
                : crouch ? (sp > .4 ? "CrouchWalk" : "CrouchAim")
                : m.Sprinting ? "Sprint" : sp > 2.8 ? "Run" : sp > .4 ? "Walk"
                : m.Holstered ? "Idle" : "Aim";
            if (want != pose && Has(0, want)) { pose = want; an.CrossFadeInFixedTime(want, want.StartsWith("Death") ? .1f : want.StartsWith("Prone") ? .35f : .2f); }
            if (sp > .05)
            {
                var local = Quaternion.Inverse(transform.rotation) * new Vector3((float)m.Vx, 0, (float)-m.Vz);
                local.y = 0; local.Normalize();
                an.SetFloat(MoveXId, local.x, .12f, dt); an.SetFloat(MoveZId, local.z, .12f, dt);
            }
            an.SetFloat(GroundSpeedId, Mathf.Max(prone ? .15f : .5f, (float)sp));   // the gait plays at the real ground speed (no sliding)
            if (hold != null)
            {
                bool clipAct = action != null;
                // sprinting, holstered, prone and in an action clip: the rifle is carried as the clip carries it; aiming,
                // the spine follows the view and the left hand stays on the handguard
                bool aimPose = !clipAct && !prone && (want == "Aim" || want == "Walk" || want == "Run" || want == "CrouchAim" || want == "CrouchWalk");
                bool reloadClip = clipAct && !fullBody && action.Contains("Reload");
                bool throwClip = clipAct && !fullBody && action.Contains("Grenade");
                hold.pitch = aimPose ? Mathf.Clamp((float)m.Pitch, -1.1f, 1.1f) : 0;
                // the barrel exactly along the view (the clips hold it ~21° left), eased in / out with the aim pose; in a
                // reload clip the rifle faces forward too but keeps half of the clip's upward tip (magazine change)
                hold.aim = Mathf.MoveTowards(hold.aim, aimPose || reloadClip ? 1 : 0, dt * 5);
                hold.aimPitch = Mathf.MoveTowards(hold.aimPitch, reloadClip ? .5f : 1, dt * 5);
                // throwing and the knife: the rifle in the left hand at low ready, the right arm free
                hold.support = Mathf.MoveTowards(hold.support, (throwClip || knifing) && !prone && !m.Dead ? 1 : 0, dt * 8);
                hold.stab = knifing && !prone && !m.Dead ? Mathf.Clamp01(1 - knifeT / .5f) : -1;
                // without a reload clip: the view model's reload path for the left hand and the magazine
                float rp = !clipAct && reloading ? (float)(1 - g.ReloadT / (g.ReloadDur > 0 ? g.ReloadDur : g.Gun.Reload)) : 0;
                hold.reload = ViewmodelReload.At(rp, g != null && g.ReloadEmpty);
                float w = m.Dead || m.Holstered || clipAct || prone ? 0 : 1;
                hold.weight = Mathf.MoveTowards(hold.weight, w, dt * 6);
                hold.magFree = clipAct && action.Contains("Reload");
                if (hold.magFree) MagDuringReload(Mathf.Clamp01(actT / Mathf.Max(.05f, actionEnd)));
            }
        }
    }
}
