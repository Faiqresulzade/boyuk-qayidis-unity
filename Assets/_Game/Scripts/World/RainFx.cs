// Rain (the old game's rain, BQ/Rain): the line box sits on the camera every frame, its clock runs, the amount
// (0..1, the time-of-day / mission rain) sets how many lines show (≥ .15 of them while it rains) and their opacity
// (.35 × amount). Phones draw 1100 of the 2600 lines, as the old touch build.
using UnityEngine;

namespace BQ.World
{
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class RainFx : MonoBehaviour
    {
        [Range(0, 1)] public float amount = 1f;
        public Camera follow;
        float t;
        MeshRenderer mr; MaterialPropertyBlock mpb;

        void LateUpdate()
        {
            var c = follow != null ? follow : Camera.main;
            if (c != null) Place(c.transform.position, Time.deltaTime);
        }

        /// <summary>Moves the box onto a point and advances the clock (shots call this directly in the editor).</summary>
        public void Place(Vector3 at, float dt)
        {
            t = (t + dt) % 1000f;
            transform.SetPositionAndRotation(at, Quaternion.identity);
            if (mr == null) mr = GetComponent<MeshRenderer>();
            if (mpb == null) mpb = new MaterialPropertyBlock();
            mr.enabled = amount > 0.02f;
            mr.GetPropertyBlock(mpb);
            mpb.SetFloat("_RainT", t);
            mpb.SetFloat("_RainAmt", Mathf.Clamp(amount, .15f, 1f));
            mpb.SetFloat("_Opacity", .2f * amount);   // the old .35 × amount, matched to the old frames (thin lines read brighter here)
            mpb.SetFloat("_Density", Application.isMobilePlatform ? 1100f / 2600f : 1f);
            mr.SetPropertyBlock(mpb);
        }
    }
}
