// T4.2 — the first-person view model as the old game drew it (N2 in the old code: a scene and a camera of its own):
// the AK-74M in the lower right at the old hip pose, seen through a camera of its own (fov 56, near 1 cm, the depth
// cleared — it never sinks into a wall) stacked on the world camera, lit by the old view-model lights (BQ/Viewmodel —
// the same at noon and at night), held by our soldier's arms (an arms-only copy of the model, gloved hands).
// Each frame the arms are placed so that the gun — carried by the right hand as the clip animates — lands on the old
// pose: muzzle where the old muzzle was, barrel and up as the old gun pointed.
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BQ.Gameplay
{
    [DefaultExecutionOrder(200)]
    public sealed class ViewmodelRig : MonoBehaviour
    {
        /// <summary>The layer only the view-model camera draws.</summary>
        public const int Layer = 30;

        public Camera worldCam, vmCam;
        public Animator body;
        public Transform gun, muzzle;
        [Range(0, 1)] public float ads;
        [Tooltip("The weapon's zoom (75 = none): the view-model FOV goes 56 → 56·(zoom/75)^.25 when aiming, as the old game")]
        public float zoom = 52;
        /// <summary>Extra position / rotation on the old hip pose, three.js camera space (sway, bob, kick: N2.update terms).</summary>
        [HideInInspector] public Vector3 offset, offsetRot;

        // the old AK-74M view-model pose (three.js camera space: x right, y up, looking down −Z): group at the rear sight
        // base, rotation XYZ in radians; the muzzle .485 m ahead of the group origin
        public static readonly Vector3 HipPos = new Vector3(.135f, -.155f, -.55f), HipRot = new Vector3(.05f, .08f, -.1f);
        public const float MuzzleAhead = .485f, Fov = 56f;

        /// <summary>The old pose → Unity camera space (z forward): where the muzzle is and how the gun is turned.</summary>
        public static void Target(Vector3 pos, Vector3 rot, out Vector3 muzzlePos, out Quaternion gunRot)
        {
            var q = Quaternion.AngleAxis(rot.x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(rot.y * Mathf.Rad2Deg, Vector3.up)
                  * Quaternion.AngleAxis(rot.z * Mathf.Rad2Deg, Vector3.forward);      // three.js Euler XYZ = Rx·Ry·Rz
            Vector3 m = pos + q * new Vector3(0, 0, -MuzzleAhead), f = q * Vector3.back, u = q * Vector3.up;
            muzzlePos = new Vector3(m.x, m.y, -m.z);
            gunRot = Quaternion.LookRotation(new Vector3(f.x, f.y, -f.z), new Vector3(u.x, u.y, -u.z));
        }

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

        void LateUpdate() => Align();

        /// <summary>Moves the arms so the gun in the right hand sits on the old pose in front of the world camera.</summary>
        public void Align()
        {
            if (worldCam == null || body == null || gun == null || muzzle == null) return;
            var cam = worldCam.transform;
            Target(HipPos + offset, HipRot + offsetRot, out var mp, out var gr);
            Vector3 want = cam.TransformPoint(mp); var wantRot = cam.rotation * gr;
            var b = body.transform;
            var d = wantRot * Quaternion.Inverse(gun.rotation);
            var pivot = muzzle.position;
            b.SetPositionAndRotation(want + d * (b.position - pivot), d * b.rotation);
            if (vmCam != null)
            {
                vmCam.transform.SetPositionAndRotation(cam.position, cam.rotation);
                vmCam.fieldOfView = Mathf.Lerp(Fov, Fov * Mathf.Pow(Mathf.Max(1f, zoom) / 75f, .25f), ads);
            }
        }
    }
}
