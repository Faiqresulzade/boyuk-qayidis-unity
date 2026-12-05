// T4.4 — what a bullet does where it lands, as the old Fd(): a puff of dust in the surface's colour along the normal,
// chips thrown up and falling, sparks off stone and metal, a short flash; and a bullet hole left on the surface (a pool
// of small quads, the oldest reused). Surfaces (old sT table): dirt, stone, wood, metal, water — from the collider:
// terrain = dirt, the map's "Colliders_<surface>" groups, houses = stone.
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class ShotFx : MonoBehaviour
    {
        // the cases / bullet holes stay where they fell: out from under the player (who moves and turns every frame —
        // lying cases rode along with him and looked as if hanging in the air)
        void Awake() { if (Application.isPlaying && transform.parent != null) transform.SetParent(null, true); }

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

        /// <summary>The muzzle flash of a rifle seen from outside (third person): a short bright star at the muzzle and a
        /// puff ahead of it; suppressed: hardly any.</summary>
        public void Muzzle(Vector3 at, Vector3 dir, bool suppressed)
        {
            if (flash == null) return;
            if (!flash.isPlaying) flash.Play();
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            float k = suppressed ? .35f : 1f;
            e.position = at + dir * .04f; e.velocity = dir * .5f; e.startLifetime = .045f; e.startSize = .32f * k; e.startColor = new Color(1, .78f, .42f, 1);
            flash.Emit(e, 1);
            e.position = at + dir * .16f; e.velocity = dir * 1.2f; e.startLifetime = .035f; e.startSize = .22f * k; e.startColor = new Color(1, .62f, .3f, .9f);
            flash.Emit(e, 1);
        }

        /// <summary>A frag grenade / shell going off (the old uT): a dust ball, debris, sparks, a big flash, a scorch mark.</summary>
        public void Blast(Vector3 p)
        {
            foreach (var ps in new[] { dust, chips, sparks, flash }) if (ps != null && !ps.isPlaying) ps.Play();
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            int k = cheap ? 14 : 28;
            if (dust != null)
                for (int i = 0; i < k; i++)
                {
                    var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * .8f + .2f;
                    e.position = p + d * .3f; e.velocity = d * Random.Range(2f, 6f);
                    e.startLifetime = Random.Range(1.4f, 2.8f); e.startSize = Random.Range(1.2f, 2.6f);
                    e.startColor = new Color(.42f, .38f, .32f, .85f); dust.Emit(e, 1);
                }
            if (chips != null)
                for (int i = 0; i < k; i++)
                {
                    var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) + .3f;
                    e.position = p; e.velocity = d.normalized * Random.Range(4f, 11f);
                    e.startLifetime = Random.Range(.8f, 1.6f); e.startSize = Random.Range(.05f, .14f);
                    e.startColor = new Color(.22f, .19f, .15f, 1); chips.Emit(e, 1);
                }
            if (sparks != null)
                for (int i = 0; i < k; i++)
                {
                    var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y);
                    e.position = p; e.velocity = d * Random.Range(6f, 16f);
                    e.startLifetime = Random.Range(.15f, .45f); e.startSize = Random.Range(.05f, .1f);
                    e.startColor = new Color(1, .75f, .4f, 1); sparks.Emit(e, 1);
                }
            if (flash != null) { e.position = p + Vector3.up * .5f; e.velocity = Vector3.zero; e.startLifetime = .12f; e.startSize = 6f; e.startColor = new Color(1, .7f, .35f, 1); flash.Emit(e, 1); }
            if (Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var h, 3f, ~(1 << ViewmodelRig.Layer), QueryTriggerInteraction.Ignore)) Hole(h.point, h.normal, 2.6f);
        }

        /// <summary>A bullet into a soldier (old Og): a small dark-red puff back toward the shooter.</summary>
        public void Blood(Vector3 p, Vector3 back)
        {
            if (dust == null) return;
            if (!dust.isPlaying) dust.Play();
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < 4; i++)
            {
                e.position = p; e.velocity = back * Random.Range(.5f, 1.5f) + Random.insideUnitSphere * .6f;
                e.startLifetime = Random.Range(.25f, .45f); e.startSize = Random.Range(.12f, .25f);
                e.startColor = new Color(.35f, .03f, .03f, .9f); dust.Emit(e, 1);
            }
        }

        /// <summary>Smoke (a smoke grenade): big slow grey puffs.</summary>
        public void Smoke(Vector3 p, int count)
        {
            if (dust == null) return;
            if (!dust.isPlaying) dust.Play();
            var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                e.position = p + new Vector3(Random.Range(-.6f, .6f), Random.Range(0, .5f), Random.Range(-.6f, .6f));
                e.velocity = new Vector3(Random.Range(-.8f, .8f), Random.Range(.3f, 1.2f), Random.Range(-.8f, .8f));
                e.startLifetime = Random.Range(6f, 10f); e.startSize = Random.Range(2.5f, 4.5f);
                e.startColor = new Color(.72f, .74f, .72f, .8f); dust.Emit(e, 1);
            }
        }

        void Hole(Vector3 p, Vector3 n, float size = 0)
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
            t.localScale = Vector3.one * (size > 0 ? size : .06f + Random.value * .03f);
            t.gameObject.SetActive(true);
        }
    }
}
