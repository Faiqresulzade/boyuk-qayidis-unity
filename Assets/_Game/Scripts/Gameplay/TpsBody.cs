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
        static readonly int MoveXId = Animator.StringToHash("MoveX"), MoveZId = Animator.StringToHash("MoveZ");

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

        /// <summary>Follows the motor: feet, facing the aim, the clip for the gait and stance, the move direction, the
        /// aim pitch, the reload.</summary>
        public void Sync(PlayerMotor m, Gunner g, float dt)
        {
            transform.SetPositionAndRotation(MapRuntime.ToUnity(m.X, m.Y, m.Z), Quaternion.Euler(0, (float)(-m.Yaw * Mathf.Rad2Deg), 0));
            if (an == null) return;
            double sp = System.Math.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz);
            bool down = m.Crouch || m.Prone;
            string want = m.Dead ? "DeathFront"
                : down ? (sp > .4 ? "CrouchWalk" : "CrouchAim")
                : m.Sprinting ? "Sprint" : sp > 2.8 ? "Run" : sp > .4 ? "Walk"
                : m.Holstered ? "Idle" : "Aim";
            if (want != pose && an.HasState(0, Animator.StringToHash(want))) { pose = want; an.CrossFadeInFixedTime(want, want.StartsWith("Death") ? .1f : .2f); }
            if (sp > .05)
            {
                var local = Quaternion.Inverse(transform.rotation) * new Vector3((float)m.Vx, 0, (float)-m.Vz);
                local.y = 0; local.Normalize();
                an.SetFloat(MoveXId, local.x, .12f, dt); an.SetFloat(MoveZId, local.z, .12f, dt);
            }
            an.speed = want == "Walk" ? Mathf.Clamp((float)sp / 1.6f, .7f, 1.8f) : want == "Run" ? Mathf.Clamp((float)sp / 4.3f, .8f, 1.3f)
                     : want == "CrouchWalk" ? Mathf.Clamp((float)sp / 1.4f, .7f, 1.6f) : 1f;
            if (hold != null)
            {
                // sprinting and holstered: the rifle is carried as the clip carries it; aiming, the spine follows the view
                bool aimPose = want == "Aim" || want == "Walk" || want == "Run" || want == "CrouchAim" || want == "CrouchWalk";
                hold.pitch = aimPose ? Mathf.Clamp((float)m.Pitch, -1.1f, 1.1f) : 0;
                float rp = g != null && g.ReloadT > 0 ? (float)(1 - g.ReloadT / (g.ReloadDur > 0 ? g.ReloadDur : g.Gun.Reload)) : 0;
                hold.reload = ViewmodelReload.At(rp, g != null && g.ReloadEmpty);
                hold.weight = m.Dead || m.Holstered ? 0 : 1;
            }
        }
    }
}
