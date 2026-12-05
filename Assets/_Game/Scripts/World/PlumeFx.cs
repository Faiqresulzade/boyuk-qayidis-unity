// T3.8 — the far smoke columns of the old maps (Ee.plumes + tE): a few burning places on a ring just outside the playable
// area (data/export/maps/<id>/plumes.json, read from the old page), each fed with one dark puff every (phone 1.4 /
// desktop .9) / w s: ±2 m, drifting +x .8–1.8 m/s, rising 3.2–4.7 m/s, 22 s, 6·w m growing 2.6·w m/s, grey .16–.22 ×
// (1, .97, .93), alpha .62 fading over the last 40 %, unlit, in the fog (the old smokeFar points, the qf() texture).
using UnityEngine;

namespace BQ.World
{
    public sealed class PlumeFx : MonoBehaviour
    {
        public ParticleSystem ps;
        public Vector4[] plumes;        // Unity x, y, z, and w (the old strength)
        public float sizeScale = 1.1f;  // the old smokeFar kept the default point scale (600 px·m), not the camera's: ≈ 1.1 × size
        float[] acc;

        void Start() => Prewarm();

        public void Prewarm()
        {
            acc = new float[plumes != null ? plumes.Length : 0];
            // eE(): the old world ran 14 s of smoke at load (steps of .1 s), so the columns stand from the first frame
            if (ps == null || plumes == null) return;
            for (int i = 0; i < 140; i++) { Feed(.1f); ps.Simulate(.1f, true, false, false); }
            ps.Play();
        }

        void Update() => Feed(Time.deltaTime);

        void Feed(float dt)
        {
            if (ps == null || plumes == null) return;
            float k = Application.isMobilePlatform ? 1.4f : .9f;
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < plumes.Length; i++)
            {
                var p = plumes[i];
                acc[i] += dt;
                if (acc[i] < k / p.w) continue;
                acc[i] = 0;
                float s = .16f + Random.value * .06f;
                e.position = new Vector3(p.x + (Random.value - .5f) * 4, p.y, p.z + (Random.value - .5f) * 4);
                // old velocity (.8 + r, 3.2 + 1.5 r, r − .5) in old axes → Unity z flips
                e.velocity = new Vector3(.8f + Random.value, 3.2f + Random.value * 1.5f, -(Random.value - .5f));
                e.startLifetime = 22f;
                e.startSize = 6f * p.w * sizeScale;
                e.startColor = new Color(s, s * .97f, s * .93f, .62f);
                e.rotation = Random.value * 360f;
                ps.Emit(e, 1);
            }
        }
    }
}
