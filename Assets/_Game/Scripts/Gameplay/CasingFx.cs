// T4.4 — spent cases, as the old dT()/YL(): every shot throws a brass case out of the right side of the gun (from the
// eye: .24 m right, .22 m ahead, .22 m down; right 1.6–2.3 m/s plus the player's speed, up 1.4–2 m/s, tumbling), it
// falls (9.8 m/s²), bounces off the ground and walls a couple of times and lies there for a while; the oldest is reused.
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class CasingFx : MonoBehaviour
    {
        // the cases / bullet holes stay where they fell: out from under the player (who moves and turns every frame —
        // lying cases rode along with him and looked as if hanging in the air)
        void Awake() { if (Application.isPlaying && transform.parent != null) transform.SetParent(null, true); }

        public Mesh mesh;
        public Material material;
        public int max = 48;
        public float lieTime = 12f;
        [Tooltip("What the cases bounce on (not the view model)")]
        public LayerMask mask = ~(1 << ViewmodelRig.Layer);

        sealed class Case { public Transform t; public Renderer r; public Vector3 v, w; public float age, hide, size = 1; public int bounces; public bool resting; }
        Case[] pool; int next;
        /// <summary>Where a case lands at (x, z) from height y (Unity): the map's ground / box tops (old Z / indoor floor).
        /// Without it the physics colliders are used.</summary>
        public System.Func<float, float, float, float> ground;

        void Init()
        {
            if (pool != null) return;
            pool = new Case[max];
            for (int i = 0; i < max; i++)
            {
                var g = new GameObject("Case"); g.transform.SetParent(transform, false); g.SetActive(false);
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pool[i] = new Case { t = g.transform, r = r };
            }
        }

        /// <summary>One case from a shot. cam = the player's eye; vel = the player's velocity; size 1 rifle, .5 pistol.</summary>
        public void Eject(Transform cam, Vector3 vel, float size = 1f)
        {
            if (mesh == null || material == null) return;
            Init();
            var fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized; if (fwd.sqrMagnitude < .01f) fwd = cam.up;
            var right = Vector3.Cross(Vector3.up, fwd);
            var c = pool[next]; next = (next + 1) % pool.Length;
            c.t.position = cam.position + right * .24f + fwd * .22f + Vector3.down * .22f;
            c.t.rotation = Quaternion.LookRotation(right, Vector3.up) * Quaternion.Euler(Random.value * 20f, 0, 0);
            c.t.localScale = Vector3.one * size; c.size = size;
            c.v = right * Random.Range(1.6f, 2.3f) + new Vector3(vel.x, 0, vel.z) + Vector3.up * Random.Range(1.4f, 2f) + fwd * Random.Range(-.3f, .3f);
            c.w = new Vector3((Random.value - .5f) * 30f, (Random.value - .5f) * 20f, (Random.value - .5f) * 30f) * Mathf.Rad2Deg;
            c.age = 0; c.resting = false; c.bounces = 0; c.hide = .22f; c.r.enabled = false;   // old dT: hidden for .22 s (it starts behind the view model)
            c.t.gameObject.SetActive(true);
        }

        /// <summary>A case out of a rifle seen from outside (third person): from its ejection port, thrown to the gun's
        /// right and a little up, seen at once.</summary>
        public void EjectAt(Vector3 port, Vector3 right, Vector3 fwd, Vector3 vel, float size = 1f)
        {
            if (mesh == null || material == null) return;
            Init();
            var c = pool[next]; next = (next + 1) % pool.Length;
            c.t.position = port;
            c.t.rotation = Quaternion.LookRotation(right, Vector3.up) * Quaternion.Euler(Random.value * 20f, 0, 0);
            c.t.localScale = Vector3.one * size; c.size = size;
            c.v = right * Random.Range(1.6f, 2.3f) + new Vector3(vel.x, 0, vel.z) + Vector3.up * Random.Range(1.2f, 1.8f) + fwd * Random.Range(-.4f, .1f);
            c.w = new Vector3((Random.value - .5f) * 30f, (Random.value - .5f) * 20f, (Random.value - .5f) * 30f) * Mathf.Rad2Deg;
            c.age = 0; c.resting = false; c.bounces = 0; c.hide = 0; c.r.enabled = true;
            c.t.gameObject.SetActive(true);
        }

        void Update() => Step(Time.deltaTime);

        /// <summary>Advances every flying case (shots call this in the editor).</summary>
        /// <summary>A case struck something: where, and how hard (0..1) — the casing tinkle.</summary>
        public event System.Action<Vector3, float> Struck;

        public void Step(float dt)
        {
            if (pool == null) return;
            foreach (var c in pool)
            {
                if (!c.t.gameObject.activeSelf) continue;
                c.age += dt;
                if (c.hide > 0) { c.hide -= dt; if (c.hide <= 0) c.r.enabled = true; }
                if (c.resting)
                {
                    // old YL: lies 12 s, then shrinks away in .6 s
                    if (c.age > lieTime) { float k = Mathf.Max(0, 1 - (c.age - lieTime) / .6f); c.t.localScale = Vector3.one * c.size * k; if (k <= 0) c.t.gameObject.SetActive(false); }
                    continue;
                }
                c.v.y -= 9.8f * dt;
                var p = c.t.position + c.v * dt;
                c.t.rotation = Quaternion.Euler(c.w * dt) * c.t.rotation;
                if (ground != null)
                {
                    float u = ground(p.x, p.z, c.t.position.y) + .004f;
                    if (p.y <= u)
                    {
                        p.y = u;
                        if (c.v.y < -.7f && c.bounces < 3)
                        {
                            if (c.bounces == 0) Struck?.Invoke(p, Mathf.Clamp01(c.v.magnitude / 3f));
                            c.bounces++; c.v.y *= -.33f; c.v.x *= .5f; c.v.z *= .5f; c.w.x *= .5f; c.w.z *= .5f;
                        }
                        else
                        {
                            c.resting = true; c.age = Mathf.Min(c.age, lieTime);
                            c.t.rotation = Quaternion.Euler(0, Random.value * 360f, 0) * Quaternion.LookRotation(Vector3.right);   // flat on the ground
                        }
                    }
                    c.t.position = p;
                    continue;
                }
                var from = c.t.position; var d = p - from;
                if (Physics.Raycast(from, d.normalized, out var h, d.magnitude + .006f, mask, QueryTriggerInteraction.Ignore))
                {
                    c.t.position = h.point + h.normal * .006f;
                    if (c.bounces++ == 0) Struck?.Invoke(h.point, Mathf.Clamp01(c.v.magnitude / 3f));
                    c.v = Vector3.Reflect(c.v, h.normal) * .3f; c.w *= .5f;
                    if (c.v.magnitude < .6f && h.normal.y > .6f) { c.resting = true; c.t.rotation = Quaternion.FromToRotation(Vector3.up, h.normal) * Quaternion.Euler(0, Random.value * 360f, 0); }
                    continue;
                }
                c.t.position = p;
            }
        }
    }
}
