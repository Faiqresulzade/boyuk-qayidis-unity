// T4.2 — first-person body: our soldier (the same model the squad and the TPS camera use) under the camera, the head
// hidden, the rifle pose from the Animator, the upper body bent to the camera pitch, the eye on the camera, the gun
// between the palms (grip in the right hand, handguard toward the left) and then carried by the right hand.
using UnityEngine;

namespace BQ.Gameplay
{
    [DefaultExecutionOrder(100)]
    public sealed class FirstPersonBody : MonoBehaviour
    {
        public PlayerController player;
        public Animator animator;
        public Transform gun;                    // Weapon_<id> instance (marks: Grip, Fore, Muzzle)
        [Tooltip("Eye in front of / above the head bone (m)")]
        public Vector3 eyeOffset = new Vector3(0, 0.09f, 0.11f);
        [Range(0, 1)] public float chestShare = 0.6f;

        Transform head, spine, chest, rHand, lHand, rMid, lMid;
        bool gunSet;

        void Start()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (player == null) player = GetComponentInParent<PlayerController>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman) { enabled = false; return; }
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest);
            rHand = animator.GetBoneTransform(HumanBodyBones.RightHand); lHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rMid = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal); lMid = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        void LateUpdate()
        {
            if (player == null || player.cam == null || head == null) return;
            var cam = player.cam.transform;
            // body faces the camera's yaw, feet under the player
            transform.rotation = Quaternion.Euler(0, cam.eulerAngles.y, 0);
            // aim: bend spine + chest by the camera pitch around the body's right axis
            float pitch = Mathf.DeltaAngle(0, cam.eulerAngles.x);
            var axis = transform.right;
            if (spine != null) spine.rotation = Quaternion.AngleAxis(pitch * (1 - chestShare), axis) * spine.rotation;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(pitch * chestShare, axis) * chest.rotation;
            // eye on the camera
            var eye = head.position + transform.rotation * eyeOffset;
            transform.position += cam.position - eye;
            head.localScale = Vector3.one * 0.001f;
            if (!gunSet && gun != null) PutGunInHands();
        }

        Vector3 Palm(Transform hand, Transform mid) => mid != null ? Vector3.Lerp(hand.position, mid.position, 0.55f) : hand.position;

        void PutGunInHands()
        {
            var grip = gun.Find("Grip"); var fore = gun.Find("Fore") ?? gun.Find("Muzzle");
            if (grip == null || fore == null || rHand == null || lHand == null) return;
            Vector3 R = Palm(rHand, rMid), L = Palm(lHand, lMid);
            var dirLocal = (fore.localPosition - grip.localPosition).normalized; var dir = (L - R).normalized;
            var q = Quaternion.FromToRotation(dirLocal, dir);
            var wantUp = Vector3.ProjectOnPlane(transform.up, dir).normalized; var up = Vector3.ProjectOnPlane(q * Vector3.up, dir).normalized;
            q = Quaternion.AngleAxis(Vector3.SignedAngle(up, wantUp, dir), dir) * q;
            gun.SetPositionAndRotation(R - q * grip.localPosition, q);
            gun.SetParent(rHand, true);
            gunSet = true;
        }
    }
}
