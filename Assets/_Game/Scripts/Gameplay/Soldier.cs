// T4.4 / T5.1 — an enemy soldier's body: the model at its mission spawn, moved and turned by its brain
// (BQ.Core.Ai.EnemyBrain via EnemyDirector), the pose crossfaded from what the brain is doing (aim / walk / run / crouch),
// the old hit spheres (BQ.Core.Player.SoldierHits) for the player's rounds, the death animation away from the shot.
using System.Collections.Generic;
using BQ.Core.Ai;
using BQ.Core.Player;
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class Soldier : MonoBehaviour
    {
        public static readonly List<Soldier> All = new List<Soldier>();
        public bool mg;
        public string role = "rifle";
        public int group;
        public bool isStatic;
        public float[] patrol;          // old x, z pairs
        public float fixedY = float.NaN; // old t.y (roof / tower)
        public float[] windows;         // garrison: x, z, nx, nz per window of its floor
        public bool wave;               // a defend-stage wave soldier
        public double health = 100;
        public EnemyBrain Brain;
        public EnemyDirector Director;
        public bool Dead => Brain != null ? Brain.Dead : health <= 0;
        Animator an; string pose;

        void OnEnable() { All.Add(this); health = SoldierHits.Health(mg, false); an = GetComponentInChildren<Animator>(); }
        void OnDisable() => All.Remove(this);

        /// <summary>Nearest sphere this soldier puts in the way of a ray (old coordinates), within maxT; −1 if none.</summary>
        public int Hit(double ox, double oy, double oz, double dx, double dy, double dz, double maxT, out double t)
        {
            t = maxT;
            if (Dead) return -1;
            MapRuntime.ToOld(transform.position, out double x, out double y, out double z);
            double yaw = -transform.eulerAngles.y * Mathf.Deg2Rad;
            return SoldierHits.Hit(ox, oy, oz, dx, dy, dz, maxT, x, y, z, yaw, Brain != null ? Brain.CrouchT : 0, out t);
        }

        /// <summary>A player round (or blast) landed: the brain's damage (flinch, suppression, intel, death).</summary>
        public string LastPart; public bool LastBlast, LastBySquad;   // what the last hit was (the kill feed; a squad mate's round is not the player's kill)

        public void Damage(double amount, Vector3 from, string part = null, bool explosion = false, bool bySquad = false)
        {
            if (Dead) return;
            LastPart = part; LastBlast = explosion; LastBySquad = bySquad;
            if (Brain != null && Director != null)
            {
                MapRuntime.ToOld(from, out double fx, out _, out double fz);
                if (Brain.Damage(Director, amount, fx, fz, explosion)) Die(from, part);
                return;
            }
            health -= amount;
            if (health <= 0) Die(from, part);
        }

        void Die(Vector3 from, string part)
        {
            var away = transform.position - from; away.y = 0;
            bool fromFront = Vector3.Dot(away, transform.forward) < 0;
            Play(part == "head" ? "DeathHead" : fromFront ? "DeathFront" : "DeathBack", .1f);
            if (hold == null) hold = GetComponentInChildren<GunHold>();
            if (hold != null) { hold.weight = 0; hold.pitch = 0; hold.aim = 0; }
        }

        /// <summary>Body follows the brain (old → Unity coordinates, yaw → −yaw), and the pose.</summary>
        public void Sync(float dt)
        {
            if (Brain == null) return;
            if (an != null) an.speed = TpsBody.GameClock(dt);   // the clips on the game's clock (≤ .05 s a frame), the death too
            if (Brain.Dead) return;
            var p = MapRuntime.ToUnity(Brain.X, Brain.Y, Brain.Z);
            transform.SetPositionAndRotation(p, Quaternion.Euler(0, (float)(-Brain.Yaw * Mathf.Rad2Deg), 0));
            double sp = System.Math.Sqrt(Brain.Vx * Brain.Vx + Brain.Vz * Brain.Vz);
            bool aim = Brain.State == "combat" && (Brain.AimHold > 0 || Brain.BurstLeft > 0) && Brain.ReloadT <= 0;
            string want = Brain.CrouchT > .5 ? (sp > .4 ? "CrouchWalk" : aim ? "CrouchAim" : "Crouch")
                : sp > 4.6 ? "Sprint" : sp > 2.8 ? "Run" : sp > .4 ? "Walk"
                : Brain.State == "idle" || Brain.State == "patrol" ? "Idle" : "Aim";
            Play(want, .25f);
            if (an != null && sp > .05)
            {
                // the move direction in the body's frame (old z is Unity −z): the gait blend trees step that way
                var local = Quaternion.Inverse(transform.rotation) * new Vector3((float)Brain.Vx, 0, (float)-Brain.Vz);
                local.y = 0; local.Normalize();
                an.SetFloat(MoveXId, local.x, .15f, dt); an.SetFloat(MoveZId, local.z, .15f, dt);
            }
            if (hold == null) hold = GetComponentInChildren<GunHold>();
            if (hold != null)
            {
                hold.pitch = aim ? Mathf.Clamp((float)Brain.AimPitch, -.9f, .9f) : 0;
                hold.aim = Mathf.MoveTowards(hold.aim, aim && want != "Sprint" ? 1 : 0, dt * 4);   // the barrel on the target
            }
            if (an != null) an.SetFloat(GroundSpeedId, Mathf.Max(.5f, (float)sp));   // the gait plays at the real speed (no sliding)
        }

        GunHold hold;
        static readonly int MoveXId = Animator.StringToHash("MoveX"), MoveZId = Animator.StringToHash("MoveZ"), GroundSpeedId = Animator.StringToHash("GroundSpeed");

        void Play(string state, float fade)
        {
            if (an == null || state == pose || an.runtimeAnimatorController == null) return;
            if (!an.HasState(0, Animator.StringToHash(state))) return;
            pose = state; an.CrossFadeInFixedTime(state, fade);
        }
    }
}
