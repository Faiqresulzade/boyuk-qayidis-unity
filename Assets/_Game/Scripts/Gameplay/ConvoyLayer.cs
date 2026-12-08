// T6.2 / E2 — the escort stage's convoy in the scene (Core Convoy, the old vp): placeholder bodies until the vehicle models (T8.8) —
// the chassis, the cab, the wheels by type (TargetLayer's sizes), a BTR's turret that turns on the ambusher — moved along the path,
// and the turret's rounds: a tracer from the barrel, the machine gun's sound, the noise the enemies hear, and the 3 % that hit
// the nearest soldier for 60 (not the player's kill).
using System.Collections.Generic;
using BQ.Core.Mission;
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class ConvoyLayer : MonoBehaviour
    {
        MissionDirector md; PlayerController pc; EnemyDirector dir; Convoy cv;
        readonly List<(Transform root, Transform turret)> bodies = new List<(Transform, Transform)>();
        static Material olive, dark;

        public void Init(MissionDirector director, PlayerController player, EnemyDirector enemies) { md = director; pc = player; dir = enemies; }

        double Ground(double x, double z) => md.Map != null && md.Map.World != null ? md.Map.World.Ground(x, z) : 0;

        void Update()
        {
            if (md == null || md.Runner == null) return;
            var c = md.Runner.Convoy;
            if (c != cv) Build(c);
            if (cv == null) return;
            for (int i = 0; i < bodies.Count && i < cv.V.Count; i++)
            {
                var v = cv.V[i]; var (root, turret) = bodies[i];
                root.position = MapRuntime.ToUnity(v.X, Ground(v.X, v.Z), v.Z);
                root.rotation = Quaternion.Euler(0, (float)(-v.Yaw * Mathf.Rad2Deg), 0);
                if (turret != null) turret.localRotation = Quaternion.Euler(0, (float)(-v.TurretYaw * Mathf.Rad2Deg), 0);
            }
        }

        void Build(Convoy c)
        {
            foreach (var b in bodies) if (b.root != null) Destroy(b.root.gameObject);
            bodies.Clear();
            if (cv != null) cv.TurretFired -= OnTurret;
            cv = c; if (cv == null) return;
            cv.TurretFired += OnTurret;
            if (olive == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                olive = new Material(sh) { color = new Color(.29f, .33f, .22f) }; dark = new Material(sh) { color = new Color(.12f, .12f, .11f) };
            }
            foreach (var v in cv.V)
            {
                var root = new GameObject("Convoy_" + v.Type).transform; root.SetParent(transform, false);
                VehicleTarget.SizeOf(v.Type, out double hwd, out double hdd); float hw = (float)hwd, hd = (float)hdd;
                void Box(Transform p, Vector3 pos, Vector3 size, Material m)
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(g.GetComponent<Collider>());
                    g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m;
                }
                Transform turret = null;
                if (v.Type == "btr" || v.Type == "tank")
                {
                    Box(root, new Vector3(0, 1.2f, 0), new Vector3(hw * 2, 1.3f, hd * 2), olive);
                    Box(root, new Vector3(0, 1.85f, hd * .75f), new Vector3(hw * 1.6f, .25f, hd * .4f), olive);   // the sloped nose
                    turret = new GameObject("turret").transform; turret.SetParent(root, false); turret.localPosition = new Vector3(0, 2.1f, hd * .15f);
                    Box(turret, Vector3.zero, new Vector3(1.1f, .5f, 1.2f), olive);
                    Box(turret, new Vector3(0, .05f, 1.3f), new Vector3(.12f, .12f, 1.8f), dark);                     // the barrel, forward (+Z)
                }
                else
                {
                    Box(root, new Vector3(0, 1.0f, 0), new Vector3(hw * 2, .9f, hd * 2), olive);
                    Box(root, new Vector3(0, 1.75f, hd * .72f), new Vector3(hw * 1.9f, 1.3f, hd * .5f), olive);
                    Box(root, new Vector3(0, 2.0f, -hd * .2f), new Vector3(hw * 1.95f, 1.6f, hd * 1.1f), olive);     // the covered back
                }
                foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -.7f, 0f, .7f })
                    Box(root, new Vector3(sx * hw * .98f, .55f, sz * hd * .62f), new Vector3(.35f, 1.1f, 1.1f), dark);
                bodies.Add((root, turret));
            }
            Update();
        }

        void OnTurret(Convoy.Vehicle v, bool hit)
        {
            int i = cv.V.IndexOf(v); if (i < 0 || i >= bodies.Count || bodies[i].turret == null) return;
            var tu = bodies[i].turret; var from = tu.position + tu.forward * 2.2f + Vector3.up * .05f;
            var th = cv.Threat; if (th == null) return;
            var to = MapRuntime.ToUnity(th[0] + Random.Range(-1.4f, 1.4f), Ground(th[0], th[1]) + 1.2f + Random.Range(-.8f, .6f), th[1] + Random.Range(-1.4f, 1.4f));
            if (dir != null) { dir.Tracer(from, to); dir.Noise(v.X, Ground(v.X, v.Z) + 2.5, v.Z, 90, "gunshot", "squad"); }
            if (pc != null && pc.sound != null) pc.sound.Oe("mg", from);
            if (!hit) return;
            var at = MapRuntime.ToUnity(th[0], 0, th[1]); Soldier best = null; float bd = 3f;
            foreach (var so in Soldier.All) { if (so == null || so.Dead) continue; float d = new Vector2(so.transform.position.x - at.x, so.transform.position.z - at.z).magnitude; if (d < bd) { bd = d; best = so; } }
            if (best != null) best.Damage(60, from, null, false, true);
        }

        void OnDestroy() { if (cv != null) cv.TurretFired -= OnTurret; }
    }
}
