// T4.2 / T5.1 — a third-person soldier holding the rifle the right way whatever the clip does: the rifle rides in the
// right hand (fitted grip-in-palm in the rifle-aim pose when the model was built); after the animation each frame
//   1) aiming, the spine is turned until the barrel points where the shots go (the view's yaw and pitch) — the Mixamo
//      aim clips hold it ~21° left and a few degrees low; without aim, the spine only bends with the pitch;
//   2) the left arm is brought onto the handguard by a two-bone IK — the hand held as it was in the aim pose, relative
//      to the rifle (the locomotion clips swing the left hand off the gun otherwise);
//   3) during a reload the hand follows the view model's reload path (ViewmodelReload) and the magazine is rocked out
//      and back in, the same motion in both views;
//   4) throwing a grenade or using the knife the rifle goes into the left hand, hanging at low ready (support), so the
//      right arm is free; the knife is a procedural right-arm stab (wind up by the hip, thrust forward, back).
using UnityEngine;

namespace BQ.Gameplay
{
    [DefaultExecutionOrder(250)]
    public sealed class GunHold : MonoBehaviour
    {
        public Animator an;
        public Transform gun;
        [Tooltip("The left hand bone in the rifle's space (its palm on the handguard), fitted in the rifle-aim pose")]
        public Vector3 leftPos; public Quaternion leftRot = Quaternion.identity;
        [Range(0, 1)] public float weight = 1;
        [Tooltip("Aim pitch (radians, up +): bent into the spine")]
        public float pitch;
        [Range(0, 1)]
        [Tooltip("Aiming: the spine is turned until the barrel points straight along the body's forward at the aim pitch " +
                 "(the Mixamo aim clips hold the rifle ~21° to the left and a few degrees low). 0 = the clip's own aim + pitch bend")]
        public float aim;
        [Range(0, 1)]
        [Tooltip("How much of the barrel's pitch error the aim turn takes out (1 aiming; less in a reload clip, which tips the rifle up)")]
        public float aimPitch = 1;
        [Tooltip("The aim's yaw relative to the body (degrees, + right): standing still the feet lag the view and the spine turns the rest")]
        public float aimYaw;
        [Tooltip("Lean (Q / E: −1 left … 1 right): the spine rolls about the body's forward")]
        public float lean;
        public const float LeanDeg = 26;
        [Range(0, 1)]
        [Tooltip("Low ready (holstered, X): the right arm turned down at the shoulder, the rifle with it, the left hand kept on it")]
        public float lower;
        public const float LowerDeg = 38, LowerInDeg = 22;
        [Tooltip("The shot's kick (Gunner.Kick: 1 on a shot, decaying) and its roll (−.5 … .5): the upper chest rocks back")]
        public float kick, kickRoll;
        public const float KickDeg = 4.5f, KickRollDeg = 3f;
        [Range(0, 1)]
        [Tooltip("The rifle in the left hand at low ready (grenade throw, knife): the right hand is free")]
        public float support;
        [Tooltip("The knife stab's phase 0…1 (the right arm); < 0 = no knife")]
        public float stab = -1;
        /// <summary>The reload pose (gun space): the hand's path and the magazine (identity = none).</summary>
        public ViewmodelReload.State reload;
        public Transform mag;
        [Tooltip("A reload clip has the magazine (in the left hand): leave it alone")]
        public bool magFree;

        Transform up, low, hand, rUp, rLow, rHand, spine, chest, upperChest;
        Renderer[] rends;
        Vector3 magHomePos; Quaternion magHomeRot; bool magHome;
        Renderer[] magRends;
        Vector3 gunHomePos; Quaternion gunHomeRot; Transform gunParent;
        Transform knife;

        void Awake()
        {
            if (an == null) an = GetComponent<Animator>();
            reload.Hand.R = Quaternion.identity; reload.Mag.R = Quaternion.identity; reload.MagVisible = true;
        }

        bool Bones()
        {
            if (hand != null) return true;
            if (an == null || !an.isHuman) return false;
            up = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); low = an.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            hand = an.GetBoneTransform(HumanBodyBones.LeftHand);
            rUp = an.GetBoneTransform(HumanBodyBones.RightUpperArm); rLow = an.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rHand = an.GetBoneTransform(HumanBodyBones.RightHand);
            spine = an.GetBoneTransform(HumanBodyBones.Spine); chest = an.GetBoneTransform(HumanBodyBones.Chest);
            upperChest = an.GetBoneTransform(HumanBodyBones.UpperChest);
            rends = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (gun != null && gunParent == null) { gunParent = gun.parent; gunHomePos = gun.localPosition; gunHomeRot = gun.localRotation; }
            return hand != null && low != null && up != null;
        }

        /// <summary>Another weapon in the right hand (the rifle ↔ the pistol): the old one back on its home pose (a support
        /// pose may have moved it), the new one's home, left-hand place and magazine taken.</summary>
        public void SetGun(Transform g, Vector3 lp, Quaternion lr, Transform m)
        {
            if (g == gun) return;
            if (gun != null && gunParent != null && gun.parent == gunParent) gun.SetLocalPositionAndRotation(gunHomePos, gunHomeRot);
            if (mag != null && magHome && !magFree) { mag.SetPositionAndRotation(gun.TransformPoint(magHomePos), gun.rotation * magHomeRot); foreach (var r in magRends) r.enabled = true; }
            gun = g; leftPos = lp; leftRot = lr; mag = m; magHome = false;
            gunParent = g != null ? g.parent : null;
            if (g != null) { gunHomePos = g.localPosition; gunHomeRot = g.localRotation; }
            if (knife != null) knife.SetLocalPositionAndRotation(gunHomePos, gunHomeRot);
        }

        bool Seen()
        {
            // a culled animator did not write the pose this frame: bending it again would add up
            if (an.cullingMode == AnimatorCullingMode.AlwaysAnimate) return true;
            foreach (var r in rends) if (r != null && r.isVisible) return true;
            return false;
        }

        void LateUpdate() { if (an != null && an.isActiveAndEnabled) Apply(); }

        /// <summary>The hold on the pose the animator (or an editor pose sampler) left this frame.</summary>
        public void Apply()
        {
            if (gun == null || an == null || !Bones() || !Seen()) return;
            // the rifle back in the right hand (a support pose moved it last frame)
            if (gun.parent == gunParent) gun.SetLocalPositionAndRotation(gunHomePos, gunHomeRot);
            if (Mathf.Abs(lean) > 1e-3f) Turn(Quaternion.AngleAxis(-lean * LeanDeg, transform.forward));
            if (aim > 1e-3f) Aim();
            else if (Mathf.Abs(pitch) > 1e-4f) Bend(pitch);
            if (kick > 1e-3f)
            {
                // after the aim (not taken out by it): the shoulders rock back and roll, the left hand follows the rifle
                var c = upperChest != null ? upperChest : chest != null ? chest : spine;
                var aimRot = Quaternion.AngleAxis(aimYaw, transform.up);
                if (c != null) c.rotation = Quaternion.AngleAxis(kickRoll * KickRollDeg * kick, aimRot * transform.forward)
                                          * Quaternion.AngleAxis(-KickDeg * kick, aimRot * transform.right) * c.rotation;
            }
            if (lower > 1e-3f && rUp != null)
            {
                // the muzzle down and in across the body, about the right shoulder (the aim's frame: the spine already turned)
                var aimR = Quaternion.AngleAxis(aimYaw, transform.up);
                float w = Mathf.SmoothStep(0, 1, lower);
                var q = Quaternion.AngleAxis(-LowerInDeg * w, transform.up) * Quaternion.AngleAxis(LowerDeg * w, aimR * transform.right);
                rUp.rotation = q * rUp.rotation;
            }
            Stab();   // before the support pose: the rifle is still the right hand's child and is placed after it
            if (support > 1e-3f) Support();
            else if (weight > 0) LeftHand();
            Magazine();
        }

        /// <summary>The barrel's yaw / pitch in the body's frame (degrees; yaw + = right, pitch + = up).</summary>
        public Vector2 BarrelAngles()
        {
            var d = transform.InverseTransformDirection(gun.forward);
            return new Vector2(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Asin(Mathf.Clamp(d.y, -1, 1)) * Mathf.Rad2Deg);
        }

        /// <summary>The spine turned (30 / 30 / 40 %) about the body's up and right until the barrel points along the body's
        /// forward at the aim pitch; twice, the yaw and pitch turns being about different axes. The hips and legs keep the clip.</summary>
        void Aim()
        {
            for (int it = 0; it < 2; it++)
            {
                var a = BarrelAngles();
                float dYaw = Mathf.DeltaAngle(a.x, aimYaw) * aim, dPitch = (pitch * Mathf.Rad2Deg - a.y) * aim * aimPitch;
                if (Mathf.Abs(dYaw) < .05f && Mathf.Abs(dPitch) < .05f) break;
                Turn(Quaternion.AngleAxis(dYaw, transform.up));
                Turn(Quaternion.AngleAxis(-dPitch, Quaternion.AngleAxis(aimYaw, transform.up) * transform.right));   // about the aim's right
            }
        }

        void Turn(Quaternion q)
        {
            float ang; Vector3 axis; q.ToAngleAxis(out ang, out axis);
            if (ang > 180) ang -= 360;
            if (Mathf.Abs(ang) < 1e-4f) return;
            if (upperChest == null && chest == null) { if (spine != null) spine.rotation = q * spine.rotation; return; }
            if (spine != null) spine.rotation = Quaternion.AngleAxis(ang * .3f, axis) * spine.rotation;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(ang * (upperChest != null ? .3f : .7f), axis) * chest.rotation;
            if (upperChest != null) upperChest.rotation = Quaternion.AngleAxis(ang * .4f, axis) * upperChest.rotation;
        }

        /// <summary>The aim pitch spread over the spine (30 / 30 / 40 %), about the body's right.</summary>
        void Bend(float p) => Turn(Quaternion.AngleAxis(-p * Mathf.Rad2Deg, transform.right));

        void LeftHand()
        {
            // where the hand goes (gun space): its fitted place, moved along the reload path
            var hp = reload.Hand.R * leftPos + reload.Hand.T; var hr = reload.Hand.R * leftRot;
            Vector3 T = gun.TransformPoint(hp); Quaternion R = gun.rotation * hr;
            if (weight < 1) { T = Vector3.Lerp(hand.position, T, weight); R = Quaternion.Slerp(hand.rotation, R, weight); }
            TwoBone(up, low, hand, T, R);
        }

        /// <summary>The chest's frame for the hand targets: the chest bone's place, the body's turn.</summary>
        Vector3 ChestPoint(Vector3 local)
        {
            var c = upperChest != null ? upperChest : chest != null ? chest : spine;
            return (c != null ? c.position : transform.position + Vector3.up * 1.3f) + transform.rotation * local;
        }

        /// <summary>The rifle in the left hand, hanging at low ready: the hand by the left hip, the muzzle forward and down
        /// across the body; blended from the right-hand hold by <see cref="support"/>.</summary>
        void Support()
        {
            var gR = transform.rotation * Quaternion.Euler(42, 22, -15);
            var handT = ChestPoint(new Vector3(-.12f, -.32f, .2f));
            var gP = handT - gR * Vector3.Scale(leftPos, gun.lossyScale);
            float w = Mathf.SmoothStep(0, 1, support);
            gun.SetPositionAndRotation(Vector3.Lerp(gun.position, gP, w), Quaternion.Slerp(gun.rotation, gR, w));
            TwoBone(up, low, hand, gun.TransformPoint(leftPos), gun.rotation * leftRot);
        }

        /// <summary>The knife: wind up by the right hip (0–.3), thrust forward at chest height (.3–.45, the blow), hold, back
        /// (.6–1); the blade along the hand as the rifle's barrel was.</summary>
        void Stab()
        {
            if (knife != null) knife.gameObject.SetActive(stab >= 0);
            if (stab < 0 || rHand == null || rLow == null || rUp == null) return;
            if (knife == null) knife = MakeKnife();
            Vector3 rest = new Vector3(.24f, -.3f, .18f), wind = new Vector3(.28f, -.14f, -.04f), hit = new Vector3(.08f, -.02f, .58f);
            float u = Mathf.Clamp01(stab);
            Vector3 p; float tilt;
            if (u < .3f) { float k = Mathf.SmoothStep(0, 1, u / .3f); p = Vector3.Lerp(rest, wind, k); tilt = Mathf.Lerp(20, -10, k); }
            else if (u < .45f) { float k = (u - .3f) / .15f; k = 1 - (1 - k) * (1 - k); p = Vector3.Lerp(wind, hit, k); tilt = Mathf.Lerp(-10, 8, k); }
            else if (u < .6f) { p = hit; tilt = 8; }
            else { float k = Mathf.SmoothStep(0, 1, (u - .6f) / .4f); p = Vector3.Lerp(hit, rest, k); tilt = Mathf.Lerp(8, 20, k); }
            // the hand turned so the blade (the rifle's home axes in the hand) points forward, tipped down by tilt
            var bladeR = transform.rotation * Quaternion.Euler(tilt, 0, 0);
            float blend = Mathf.Min(1, Mathf.Min(u, 1 - u) * 12);   // eased on / off at the ends
            var T = Vector3.Lerp(rHand.position, ChestPoint(p), blend);
            var R = Quaternion.Slerp(rHand.rotation, bladeR * Quaternion.Inverse(gunHomeRot), blend);
            TwoBone(rUp, rLow, rHand, T, R);
        }

        Transform MakeKnife()
        {
            var k = new GameObject("Knife").transform;
            k.SetParent(rHand, false); k.SetLocalPositionAndRotation(gunHomePos, gunHomeRot);
            var mat = gun.GetComponentInChildren<Renderer>(true)?.sharedMaterial;
            void Part(Vector3 pos, Vector3 size)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var col = c.GetComponent<Collider>();
                if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
                c.transform.SetParent(k, false); c.transform.localPosition = pos; c.transform.localScale = size;
                var r = c.GetComponent<Renderer>(); if (mat != null) r.sharedMaterial = mat;
            }
            Part(new Vector3(0, .01f, .0f), new Vector3(.026f, .03f, .11f));     // the handle in the fist
            Part(new Vector3(0, .012f, .145f), new Vector3(.005f, .026f, .17f)); // the blade
            return k;
        }

        /// <summary>A two-bone arm brought to the hand target T / R; the elbow stays on the side the clip put it.</summary>
        void TwoBone(Transform a0, Transform a1, Transform a2, Vector3 T, Quaternion R)
        {
            Vector3 S = a0.position;
            float a = (a1.position - S).magnitude, b = (a2.position - a1.position).magnitude;
            var d = T - S; float dl = Mathf.Clamp(d.magnitude, .01f, a + b - .001f); var dir = d.normalized;
            var pole = Vector3.ProjectOnPlane(a1.position - S, dir);
            if (pole.sqrMagnitude < 1e-6f) pole = Vector3.ProjectOnPlane(-transform.up, dir);
            pole.Normalize();
            float x = (a * a - b * b + dl * dl) / (2 * dl), h = Mathf.Sqrt(Mathf.Max(0, a * a - x * x));
            var E = S + dir * x + pole * h;
            a0.rotation = Quaternion.FromToRotation(a1.position - S, E - S) * a0.rotation;
            a1.rotation = Quaternion.FromToRotation(a2.position - a1.position, T - a1.position) * a1.rotation;
            a2.rotation = R;
        }

        void Magazine()
        {
            if (mag == null || magFree) return;
            if (!magHome)
            {
                magHomePos = gun.InverseTransformPoint(mag.position); magHomeRot = Quaternion.Inverse(gun.rotation) * mag.rotation; magHome = true;
                magRends = mag.GetComponentsInChildren<Renderer>(true);
            }
            var m = reload.Mag;
            mag.SetPositionAndRotation(gun.TransformPoint(m.R * magHomePos + m.T), gun.rotation * (m.R * magHomeRot));
            foreach (var r in magRends) r.enabled = reload.MagVisible;
        }
    }
}
