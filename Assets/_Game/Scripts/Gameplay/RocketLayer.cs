// T4.6 / B1 — the player's rockets in the scene (Core Projectiles: the old EE): the world they fly through (the old bullet world:
// boxes, rocks, trunks, the ground), the targets they meet (the soldiers' hit spheres, the vehicles' boxes), a stand-in rocket (a
// cylinder, until the model) with a smoke puff trail, and the blast — the grenade's effect and sound, the soldiers within R
// dmg · (1 − d / R)^1.3, the player pdmg · (1 − d / R)^1.3, a vehicle hit directly 1050 (İqla 300), a soldier hit directly 400, the
// squad (RocketLayer.Blasted).
using System.Collections.Generic;
using BQ.Core.Mission;
using BQ.Core.Player;
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class RocketLayer : MonoBehaviour, IRocketWorld
    {
        PlayerController pc; MissionDirector md;
        readonly Dictionary<Rocket, Transform> meshes = new Dictionary<Rocket, Transform>();
        static Material body;
        public static event System.Action<double, double, double, double> Blasted;

        void Awake() { pc = GetComponent<PlayerController>(); }
        void Start() { pc.Rockets.Exploded += OnExploded; }
        void OnDestroy() { if (pc != null) pc.Rockets.Exploded -= OnExploded; }

        BoxWorld W => pc != null && pc.map != null ? pc.map.World : null;
        public double Ground(double x, double z) { var w = W; return w != null ? w.Ground(x, z) : 0; }
        public double Hit(double x, double y, double z, double dx, double dy, double dz, double len)
        { var w = W; return w != null && w.Bullet(x, y, z, dx, dy, dz, len, out var h) ? h.T : -1; }
        public double Target(double x, double y, double z, double dx, double dy, double dz, double len, out object who)
        {
            who = null; double best = len;
            foreach (var so in Soldier.All)
            {
                if (so == null || so.Dead || !so.isActiveAndEnabled) continue;
                if (so.Hit(x, y, z, dx, dy, dz, best, out double t) >= 0 && t < best) { best = t; who = so; }
            }
            if (md == null) md = FindAnyObjectByType<MissionDirector>();
            if (md != null && md.Runner != null)
                foreach (var v in md.Runner.Veh.Values)
                {
                    if (v.Dead) continue;
                    double t = RayBox(x, y, z, dx, dy, dz, v);
                    if (t >= 0 && t < best) { best = t; who = v; }
                }
            return who != null ? best : -1;
        }

        /// <summary>The ray against a vehicle's box (half sizes, turned by its yaw; 2.6 m tall): the distance or −1.</summary>
        double RayBox(double x, double y, double z, double dx, double dy, double dz, VehicleTarget v)
        {
            double c = System.Math.Cos(v.Yaw), s = System.Math.Sin(v.Yaw), gy = Ground(v.X, v.Z);
            double lx = (x - v.X) * c - (z - v.Z) * s, lz = (x - v.X) * s + (z - v.Z) * c, ldx = dx * c - dz * s, ldz = dx * s + dz * c;
            double t0 = 0, t1 = 1e9;
            bool Slab(double o, double d, double lo, double hi)
            {
                if (System.Math.Abs(d) < 1e-9) return o >= lo && o <= hi;
                double a = (lo - o) / d, b = (hi - o) / d; if (a > b) { var q = a; a = b; b = q; }
                t0 = System.Math.Max(t0, a); t1 = System.Math.Min(t1, b); return t0 <= t1;
            }
            if (!Slab(lx, ldx, -v.HalfW, v.HalfW) || !Slab(y - gy, dy, 0, 2.6) || !Slab(lz, ldz, -v.HalfD, v.HalfD)) return -1;
            return t0;
        }

        void Update()
        {
            if (pc == null) return;
            float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return;
            pc.Rockets.Update(dt, this);
            foreach (var r in pc.Rockets.Live)
            {
                if (!meshes.TryGetValue(r, out var m) || m == null) meshes[r] = m = Mesh(r.Kind);
                var p = MapRuntime.ToUnity(r.X, r.Y, r.Z); var v = new Vector3((float)r.Vx, (float)r.Vy, (float)-r.Vz);
                m.position = p; if (v.sqrMagnitude > 1e-4f) m.rotation = Quaternion.LookRotation(v);
            }
            var gone = new List<Rocket>(); foreach (var k in meshes.Keys) if (!pc.Rockets.Live.Contains(k)) gone.Add(k);
            foreach (var k in gone) { if (meshes[k] != null) Destroy(meshes[k].gameObject); meshes.Remove(k); }
        }

        Transform Mesh(string kind)
        {
            if (body == null) body = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.3f, .33f, .24f) };
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>()); g.name = "Rocket_" + kind;
            var root = new GameObject("Rocket").transform; root.SetParent(transform.parent, false);
            g.transform.SetParent(root, false); g.transform.localRotation = Quaternion.Euler(90, 0, 0);
            g.transform.localScale = kind == "sam" ? new Vector3(.07f, .55f, .07f) : new Vector3(.09f, .45f, .09f);
            g.GetComponent<Renderer>().sharedMaterial = body;
            var tr = root.gameObject.AddComponent<TrailRenderer>();   // the smoke trail
            tr.time = .9f; tr.startWidth = .25f; tr.endWidth = 1.1f; tr.minVertexDistance = .4f;
            tr.sharedMaterial = new Material(Shader.Find("Sprites/Default")); tr.startColor = new Color(.8f, .78f, .74f, .7f); tr.endColor = new Color(.7f, .7f, .7f, 0);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }

        void OnExploded(Rocket r, double[] at, object who, double direct, double radius, double dmg, double pdmg)
        {
            var p = MapRuntime.ToUnity(at[0], at[1], at[2]); var from = pc.transform.position;
            if (pc.grenadeFx != null) pc.grenadeFx.Explode(p, false);
            if (pc.sound != null) pc.sound.Oe("explosion", p);
            if (who is Soldier hs && !hs.Dead) hs.Damage(400, from, null, true);
            if (who is VehicleTarget hv && !hv.Dead) hv.Damage(direct);
            foreach (var so in Soldier.All.ToArray())
            {
                if (so == null || so.Dead || so == (object)who) continue;
                float d = Vector3.Distance(so.transform.position + Vector3.up * .9f, p);
                if (d < radius) so.Damage(dmg * Mathf.Pow(1 - d / (float)radius, 1.3f), p, null, true);
            }
            if (md == null) md = FindAnyObjectByType<MissionDirector>();
            // (the vehicles take the direct hit only: the old blast's vdmg was 0 for the infantry's rockets)
            double pd = System.Math.Sqrt((pc.Motor.X - at[0]) * (pc.Motor.X - at[0]) + (pc.Motor.Y + 1 - at[1]) * (pc.Motor.Y + 1 - at[1]) + (pc.Motor.Z - at[2]) * (pc.Motor.Z - at[2]));
            if (pd < radius && !pc.Motor.Dead) { pc.Hit(p, null); pc.Motor.TakeDamage(pdmg * System.Math.Pow(1 - pd / radius, 1.3), null, true); }
            pc.shake = Mathf.Max(pc.shake, Mathf.Clamp01(1.2f - (float)pd / 40f));
            var dir = EnemyDirector.Current; if (dir != null) dir.Noise(at[0], at[1], at[2], 120, "explosion", "player");
            Blasted?.Invoke(at[0], at[1], at[2], radius);
        }
    }
}
