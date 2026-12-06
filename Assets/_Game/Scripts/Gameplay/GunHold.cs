// T4.2 / T5.1 — a third-person soldier holding the rifle the right way whatever the clip does: the rifle rides in the
// right hand (fitted grip-in-palm in the rifle-aim pose when the model was built); after the animation each frame
//   1) the spine bends with the aim pitch (the player's camera, an enemy's aim), so the rifle points where the shots go;
//   2) the left arm is brought onto the handguard by a two-bone IK — the hand held as it was in the aim pose, relative
//      to the rifle (the locomotion clips swing the left hand off the gun otherwise);
//   3) during a reload the hand follows the view model's reload path (ViewmodelReload) and the magazine is rocked out
//      and back in, the same motion in both views.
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
        /// <summary>The reload pose (gun space): the hand's path and the magazine (identity = none).</summary>
        public ViewmodelReload.State reload;
        public Transform mag;
        [Tooltip("A reload clip has the magazine (in the left hand): leave it alone")]
        public bool magFree;

        Transform up, low, hand, spine, chest, upperChest;
        Renderer[] rends;
        Vector3 magHomePos; Quaternion magHomeRot; bool magHome;
        Renderer[] magRends;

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
            spine = an.GetBoneTransform(HumanBodyBones.Spine); chest = an.GetBoneTransform(HumanBodyBones.Chest);
            upperChest = an.GetBoneTransform(HumanBodyBones.UpperChest);
            rends = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            return hand != null && low != null && up != null;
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
            if (aim > 1e-3f) Aim();
            else if (Mathf.Abs(pitch) > 1e-4f) Bend(pitch);
            if (weight > 0) LeftHand();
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
                float dYaw = Mathf.DeltaAngle(a.x, 0) * aim, dPitch = (pitch * Mathf.Rad2Deg - a.y) * aim;
                if (Mathf.Abs(dYaw) < .05f && Mathf.Abs(dPitch) < .05f) break;
                Turn(Quaternion.AngleAxis(dYaw, transform.up));
                Turn(Quaternion.AngleAxis(-dPitch, transform.right));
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
        void Bend(float p)
        {
            var axis = transform.right; float deg = -p * Mathf.Rad2Deg;
            if (upperChest == null && chest == null) { if (spine != null) spine.rotation = Quaternion.AngleAxis(deg, axis) * spine.rotation; return; }
            if (spine != null) spine.rotation = Quaternion.AngleAxis(deg * .3f, axis) * spine.rotation;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(deg * (upperChest != null ? .3f : .7f), axis) * chest.rotation;
            if (upperChest != null) upperChest.rotation = Quaternion.AngleAxis(deg * .4f, axis) * upperChest.rotation;
        }

        void LeftHand()
        {
            // where the hand goes (gun space): its fitted place, moved along the reload path
            var hp = reload.Hand.R * leftPos + reload.Hand.T; var hr = reload.Hand.R * leftRot;
            Vector3 T = gun.TransformPoint(hp); Quaternion R = gun.rotation * hr;
            if (weight < 1) { T = Vector3.Lerp(hand.position, T, weight); R = Quaternion.Slerp(hand.rotation, R, weight); }
            Vector3 S = up.position;
            float a = (low.position - S).magnitude, b = (hand.position - low.position).magnitude;
            var d = T - S; float dl = Mathf.Clamp(d.magnitude, .01f, a + b - .001f); var dir = d.normalized;
            // the elbow stays on the side the clip put it
            var pole = Vector3.ProjectOnPlane(low.position - S, dir);
            if (pole.sqrMagnitude < 1e-6f) pole = Vector3.ProjectOnPlane(-transform.up, dir);
            pole.Normalize();
            float x = (a * a - b * b + dl * dl) / (2 * dl), h = Mathf.Sqrt(Mathf.Max(0, a * a - x * x));
            var E = S + dir * x + pole * h;
            up.rotation = Quaternion.FromToRotation(low.position - S, E - S) * up.rotation;
            low.rotation = Quaternion.FromToRotation(hand.position - low.position, T - low.position) * low.rotation;
            hand.rotation = R;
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
