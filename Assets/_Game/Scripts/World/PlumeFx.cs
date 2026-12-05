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

        // the near burning wrecks / ruins (old Ee.emitters, fed in the old world update): smoke (qf, normal blend), fire (Eg,
        // additive), glow (soft additive)
        [System.Serializable] public struct Emitter { public Vector3 pos; public bool fire, smoke, big; public float rate; [System.NonSerialized] public float acc, facc; }
        public Emitter[] emitters;
        public ParticleSystem smoke, fire, glow;
        public float sizeScale = 1.1f;  // the old smokeFar kept the default point scale (600 px·m), not the camera's: ≈ 1.1 × size
        float[] acc;

        void Start() => Prewarm();

        public void Prewarm()
        {
            acc = new float[plumes != null ? plumes.Length : 0];
            // eE(): the old world ran 14 s of smoke at load (steps of .1 s), so the columns stand from the first frame
            if (ps == null || plumes == null) return;
            for (int i = 0; i < 140; i++)
            {
                Feed(.1f); ps.Simulate(.1f, true, false, false);
                if (smoke != null) { NearPrewarm(.1f); smoke.Simulate(.1f, true, false, false); }
            }
            ps.Play(); if (smoke != null) smoke.Play();
        }

        void Update() { Feed(Time.deltaTime); Near(Time.deltaTime); }

        /// <summary>The old emitter loop: only within max(fog × 1.1, 120) m of the camera; smoke every (phone .55 / desktop
        /// .32) / (big 1 / small .7) / rate s (×1.8 beyond 90 m), fire puffs every (phone .12 / desktop .07) s within
        /// (60 / 90) m, a glow with 35 % of them.</summary>
        void Near(float n)
        {
            if (emitters == null || emitters.Length == 0) return;
            var cam = Camera.main; if (cam == null) return;
            bool r = Application.isMobilePlatform;
            float fog = RenderSettings.fog ? RenderSettings.fogEndDistance : 150, a = cam.transform.position.x, o = cam.transform.position.z;
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int h = 0; h < emitters.Length; h++)
            {
                ref var u = ref emitters[h];
                float f = new Vector2(u.pos.x - a, u.pos.z - o).magnitude;
                if (f > Mathf.Max(fog * 1.1f, 120)) continue;
                u.acc += n;
                float p = (r ? .55f : .32f) / (u.big ? 1 : .7f) / Mathf.Max(.05f, u.rate) * (f > 90 ? 1.8f : 1);
                if (u.smoke && smoke != null && u.acc > p)
                {
                    u.acc = 0;
                    float g = u.fire ? .13f + Random.value * .05f : .3f + Random.value * .1f;
                    e.position = u.pos + new Vector3((Random.value - .5f) * 1.2f, 0, (Random.value - .5f) * 1.2f);
                    e.velocity = new Vector3(.4f + Random.value * .4f, 1.6f + Random.value * .8f, -(Random.value - .5f) * .4f);
                    e.startLifetime = r ? 6 : 8 + Random.value * 2; e.startSize = u.big ? 2.2f : 1.4f; e.rotation = Random.value * 360f;
                    e.startColor = new Color(g, g * .95f, g * .9f, u.fire ? .65f : .45f);
                    smoke.Emit(e, 1);
                }
                if (u.fire && fire != null && f < (r ? 60 : 90))
                {
                    u.facc += n;
                    if (u.facc > (r ? .12f : .07f))
                    {
                        u.facc = 0;
                        e.position = u.pos + new Vector3((Random.value - .5f) * 1.4f, -.8f + Random.value * .4f, (Random.value - .5f) * 1.4f);
                        e.velocity = new Vector3((Random.value - .5f) * .4f, 1.6f + Random.value * 1.2f, -(Random.value - .5f) * .4f);
                        e.startLifetime = .45f + Random.value * .3f; e.startSize = .9f + Random.value * .7f; e.rotation = Random.value * 360f;
                        e.startColor = new Color(1, .5f + Random.value * .2f, .18f, .9f);
                        fire.Emit(e, 1);
                        if (glow != null && Random.value < .35f)
                        {
                            e.position = u.pos + new Vector3(0, -.4f, 0); e.velocity = new Vector3(0, .2f, 0);
                            e.startLifetime = .3f; e.startSize = 4.5f + Random.value * 2; e.startColor = new Color(1, .45f, .15f, .35f);
                            glow.Emit(e, 1);
                        }
                    }
                }
            }
        }

        /// <summary>eE(): the near smoke also ran 14 s at load (fires do not need it: they live under a second).</summary>
        void NearPrewarm(float n)
        {
            if (emitters == null) return;
            bool r = Application.isMobilePlatform;
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int s = 0; s < emitters.Length; s++)
            {
                ref var a = ref emitters[s];
                if (!a.smoke) continue;
                a.acc += n;
                if (a.acc <= (r ? .55f : .32f) / (a.big ? 1 : .7f) / Mathf.Max(.05f, a.rate)) continue;
                a.acc = 0;
                float o = a.big ? 2.2f : 1.4f, l = a.fire ? .15f : .32f;
                e.position = a.pos; e.velocity = new Vector3(.4f + Random.value * .4f, 1.6f + Random.value * .8f, -(Random.value - .5f) * .4f);
                e.startLifetime = r ? 6 : 8 + Random.value * 2; e.startSize = o; e.rotation = Random.value * 360f;
                e.startColor = new Color(l, l * .95f, l * .9f, a.fire ? .65f : .45f);
                smoke.Emit(e, 1);
            }
        }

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
