// T4.4 — what a bullet does where it lands, as the old Fd(): a puff of dust in the surface's colour along the normal,
// chips thrown up and falling, sparks off stone and metal, a short flash; and a bullet hole left on the surface (a pool
// of small quads, the oldest reused). Surfaces (old sT table): dirt, stone, wood, metal, water — from the collider:
// terrain = dirt, the map's "Colliders_<surface>" groups, houses = stone.
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class ShotFx : MonoBehaviour
    {
        public ParticleSystem dust, chips, sparks, flash;
        public Material holeMat;
        public Mesh holeMesh;
        public int holes = 64;
        [Tooltip("Half the particles on weak phones, as the old Xf()")]
        public bool cheap;

        struct Surf { public Color dust, chip; public int nd, nc, sp; public float ds; }
        static Surf S(float dr, float dg, float db, float cr, float cg, float cb, int nd, int nc, int sp, float ds) =>
            new Surf { dust = new Color(dr, dg, db), chip = new Color(cr, cg, cb), nd = nd, nc = nc, sp = sp, ds = ds };
        static readonly Surf Dirt = S(.45f, .39f, .3f, .3f, .25f, .18f, 3, 4, 0, .3f), Stone = S(.72f, .69f, .62f, .55f, .53f, .5f, 2, 3, 3, .24f),
                             Wood = S(.62f, .5f, .34f, .5f, .36f, .2f, 2, 4, 0, .2f), Metal = S(.5f, .5f, .5f, .4f, .4f, .4f, 1, 0, 7, .16f),
                             Water = S(.78f, .84f, .86f, .7f, .78f, .82f, 2, 6, 0, .28f);

        Transform[] pool; int next;

        public static string SurfaceOf(Collider c)
        {
            if (c == null) return "stone";
            if (c is TerrainCollider) return "dirt";
            for (var t = c.transform; t != null; t = t.parent)
            {
                string n = t.name;
                if (n.StartsWith("Colliders_")) { string m = n.Substring(10); return m == "wood" || m == "metal" || m == "water" || m == "dirt" ? m : m == "bag" || m == "sand" ? "dirt" : "stone"; }
                if (n.StartsWith("Water")) return "water";
            }
            return "stone";
        }

        static Surf Of(string s) => s == "dirt" ? Dirt : s == "wood" ? Wood : s == "metal" ? Metal : s == "water" ? Water : Stone;

        /// <summary>One impact at a point with the surface normal.</summary>
        public void Play(Vector3 p, Vector3 n, string surface)
        {
            var l = Of(surface); float h = cheap ? .5f : 1f;
            foreach (var ps in new[] { dust, chips, sparks, flash }) if (ps != null && !ps.isPlaying) ps.Play();
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            if (dust != null)
                for (int i = 0, k = Mathf.Max(1, Mathf.RoundToInt(l.nd * 1.6f * h)); i < k; i++)
                {
                    e.position = p + n * .05f;
                    e.velocity = n * 2 + new Vector3((Random.value - .5f) * 1.5f, Random.value * 1.5f, (Random.value - .5f) * 1.5f);
                    e.startLifetime = .5f + Random.value * .45f; e.startSize = l.ds + Random.value * .2f;
                    e.startColor = new Color(l.dust.r, l.dust.g, l.dust.b, .75f);
                    dust.Emit(e, 1);
                }
            if (chips != null)
                for (int i = 0, k = Mathf.RoundToInt(l.nc * h + .4f); i < k; i++)
                {
                    float up = surface == "water" ? 3.5f + Random.value * 2.5f : 1.5f + Random.value * 2.5f;
                    e.position = p + n * .03f;
                    e.velocity = new Vector3(n.x * 2.5f + (Random.value - .5f) * 3, n.y * 1.5f + up, n.z * 2.5f + (Random.value - .5f) * 3);
                    e.startLifetime = .45f + Random.value * .3f; e.startSize = .05f + Random.value * .04f;
                    e.startColor = new Color(l.chip.r, l.chip.g, l.chip.b, .95f);
                    chips.Emit(e, 1);
                }
            if (sparks != null)
                for (int i = 0, k = Mathf.RoundToInt(l.sp * h); i < k; i++)
                {
                    e.position = p + n * .03f;
                    e.velocity = new Vector3(n.x * 4 + (Random.value - .5f) * 7, n.y * 3 + Random.value * 4, n.z * 4 + (Random.value - .5f) * 7);
                    e.startLifetime = .12f + Random.value * .14f; e.startSize = .045f + Random.value * .03f;
                    e.startColor = new Color(1, .85f, .5f, 1);
                    sparks.Emit(e, 1);
                }
            if (flash != null)
            {
                e.position = p + n * .04f; e.velocity = Vector3.zero; e.startLifetime = .05f;
                e.startSize = surface == "metal" ? .4f : .22f; e.startColor = new Color(1, .8f, .5f, 1);
                flash.Emit(e, 1);
            }
            if (surface != "water") Hole(p, n);
        }

        void Hole(Vector3 p, Vector3 n)
        {
            if (holeMat == null || holeMesh == null || holes <= 0) return;
            if (pool == null)
            {
                pool = new Transform[holes];
                for (int i = 0; i < holes; i++)
                {
                    var g = new GameObject("Hole"); g.transform.SetParent(transform, false); g.SetActive(false);
                    g.AddComponent<MeshFilter>().sharedMesh = holeMesh;
                    var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = holeMat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    pool[i] = g.transform;
                }
            }
            var t = pool[next]; next = (next + 1) % pool.Length;
            t.SetPositionAndRotation(p + n * .004f, Quaternion.LookRotation(-n, Mathf.Abs(n.y) > .9f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, Random.value * 360f));
            t.localScale = Vector3.one * (.06f + Random.value * .03f);
            t.gameObject.SetActive(true);
        }
    }
}
