// Q33 — the rifle slung across the back while the pistol is out (TpsBody.Sling): after the animation and GunHold's turns
// (order 300), each frame the rifle is put by the upper chest at a pose held in the body's frame — the chest's own turn
// differs between the clips (the pistol aim, the rifle aim) and the aim turn, so a pose in the chest's space came out
// sideways; in the body's frame it stays across the back (stock by the right hip, muzzle over the left shoulder).
using UnityEngine;

namespace BQ.Gameplay
{
    [DefaultExecutionOrder(300)]
    public sealed class SlungRifle : MonoBehaviour
    {
        public Transform body, chest;
        public Vector3 offset; public Quaternion rot = Quaternion.identity;

        void LateUpdate()
        {
            if (body == null || chest == null) return;
            transform.SetPositionAndRotation(chest.position + body.rotation * offset, body.rotation * rot);
        }
    }
}
