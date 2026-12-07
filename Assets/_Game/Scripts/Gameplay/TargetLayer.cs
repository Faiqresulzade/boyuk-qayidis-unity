// T6.2 — the destroy stage in the scene: the stage's named vehicles (a placeholder body until the vehicle models, T8.8 —
// the real size by type, olive paint, a Grad's launcher pack), the explosives ([F] held 2.5 s within the vehicle's plant
// range, then 5 s of beeps and the blast: the vehicle takes 5000, the player the blast's share — the old Dr with R 7,
// pdmg 130, (1 − d / R)^1.3, noVehicles) and the wreck (scorched, the launcher dropped).
// Bullets do not hurt the vehicles yet (the old per-type armour table comes with the vehicles).
using System.Collections.Generic;
using BQ.Core.Mission;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BQ.Gameplay
{
    public sealed class TargetLayer : MonoBehaviour
    {
        MissionDirector md; PlayerController pc; int stage = -1; bool failedSeen;
        sealed class Vis { public VehicleTarget v; public Transform root; public Renderer[] rs; public bool wrecked; public float beep; public BoxCollider box; }
        readonly List<Vis> vis = new List<Vis>(); GameObject holder;
        VehicleTarget holdV; float holdT;
        static Material olive, dark, burnt;

        public void Init(MissionDirector director, PlayerController player) { md = director; pc = player; }

        void Update()
        {
            if (md == null || md.Runner == null || pc == null || !pc.Spawned) return;
            var r = md.Runner;
            if (r.StageIdx != stage || (failedSeen && !r.IsFailed)) { Rebuild(); }
            failedSeen = r.IsFailed;
            if (vis.Count == 0) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);

            // wrecks
            foreach (var x in vis) if (x.v.Dead && !x.wrecked) Wreck(x);
            // beeps of the planted explosives (the old: 1 s apart, .35 s in the last 2 s)
            foreach (var c in r.Charges)
            {
                var x = vis.Find(q => q.v == c.V); if (x == null) continue;
                x.beep -= dt; if (x.beep <= 0) { x.beep = c.T > 2 ? 1f : .35f; if (pc.sound != null) pc.sound.Oe("click", x.root.position); }
            }

            // planting: [F] held beside an alive, uncharged target
            var m = pc.Motor; bool hold = Keyboard.current != null && Keyboard.current.fKey.isPressed && !pc.useSimulated && !m.Dead;
            VehicleTarget near = null;
            foreach (var x in vis)
            {
                var v = x.v; if (v.Dead || v.Charged) continue;
                double dx = m.X - v.X, dz = m.Z - v.Z;
                if (Mathf.Sqrt((float)(dx * dx + dz * dz)) < v.PlantRange) { near = v; break; }
            }
            if (near == null) { holdV = null; holdT = 0; return; }
            if (hold) { if (holdV != near) { holdV = near; holdT = 0; } holdT += dt; if (holdT >= (float)Charge.PlantTime) { r.Plant(near); holdV = null; holdT = 0; if (pc.sound != null) pc.sound.Oe("click"); md.SetPrompt(null, 0); return; } }
            else { holdV = null; holdT = 0; }
            md.SetPrompt("Partlayıcı yerləşdir", holdT / (float)Charge.PlantTime);
        }

        void Rebuild()
        {
            var r = md.Runner;
            if (holder != null) Destroy(holder);
            vis.Clear(); stage = r.StageIdx; holdV = null; holdT = 0;
            foreach (var v in r.Veh.Values) { v.Died -= OnDied; }
            r.ChargeBlast -= OnBlast; r.ChargeBlast += OnBlast;
            if (r.Stage["targets"] == null) return;
            Materials();
            holder = new GameObject("Targets"); holder.transform.SetParent(transform, false);
            var w = md.Map != null ? md.Map.World : null;
            foreach (var v in r.Targets(r.Stage))
            {
                v.Died += OnDied;
                var root = new GameObject(v.Key).transform; root.SetParent(holder.transform, false);
                root.position = MapRuntime.ToUnity(v.X, (w != null ? w.Ground(v.X, v.Z) : v.Y), v.Z);
                root.rotation = Quaternion.Euler(0, (float)(-v.Yaw * Mathf.Rad2Deg), 0);
                var rs = new List<Renderer>();
                Renderer Box(string n, Vector3 pos, Vector3 size, Material mat)
                {
                    var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.name = n; Destroy(b.GetComponent<Collider>());
                    b.transform.SetParent(root, false); b.transform.localPosition = pos; b.transform.localScale = size;
                    var rd = b.GetComponent<Renderer>(); rd.sharedMaterial = mat; rs.Add(rd); return rd;
                }
                float hw = (float)v.HalfW, hd = (float)v.HalfD;
                // the chassis, the cab at the front (+Z), wheels, and for a Grad the launcher pack (tubes) over the rear
                Box("chassis", new Vector3(0, 1.0f, 0), new Vector3(hw * 2, .9f, hd * 2), olive);
                Box("cab", new Vector3(0, 1.75f, hd * .72f), new Vector3(hw * 1.9f, 1.3f, hd * .5f), olive);
                foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -.7f, 0f, .7f })
                    Box("wheel", new Vector3(sx * hw * .98f, .55f, sz * hd * .62f), new Vector3(.35f, 1.1f, 1.1f), dark);
                if (v.Type == "grad")
                {
                    var pack = new GameObject("launcher").transform; pack.SetParent(root, false);
                    pack.localPosition = new Vector3(0, 2.0f, -hd * .25f); pack.localRotation = Quaternion.Euler(-25, 0, 0);
                    for (int i = 0; i < 6; i++) for (int j = 0; j < 5; j++)
                    {
                        var t = GameObject.CreatePrimitive(PrimitiveType.Cylinder); t.name = "tube"; Destroy(t.GetComponent<Collider>());
                        t.transform.SetParent(pack, false); t.transform.localScale = new Vector3(.21f, 1.55f, .21f);
                        t.transform.localRotation = Quaternion.Euler(90, 0, 0);
                        t.transform.localPosition = new Vector3((i - 2.5f) * .27f, (j - 2) * .27f, 0);
                        var rd = t.GetComponent<Renderer>(); rd.sharedMaterial = dark; rs.Add(rd);
                    }
                }
                var bc = root.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 1.3f, 0); bc.size = new Vector3(hw * 2, 2.6f, hd * 2); bc.isTrigger = true;
                vis.Add(new Vis { v = v, root = root, rs = rs.ToArray(), box = bc });
                if (v.Dead) Wreck(vis[vis.Count - 1]);
            }
        }

        /// <summary>A bullet against the live vehicles: the nearest hit within maxT (a box per vehicle), damaged by the old soft-body rule.</summary>
        public bool Shoot(Vector3 from, Vector3 dir, float maxT, double dmg, out float t)
        {
            t = maxT; Vis best = null;
            foreach (var x in vis)
            {
                if (x.v.Dead || x.box == null) continue;
                if (x.box.Raycast(new Ray(from, dir), out var h, t)) { t = h.distance; best = x; }
            }
            if (best == null) return false;
            if (best.v.Type != "tank" && best.v.Type != "btr") best.v.Damage(dmg * .15);   // armour shrugs rifles off
            return true;
        }

        void Wreck(Vis x)
        {
            x.wrecked = true;
            foreach (var rd in x.rs) if (rd != null) rd.sharedMaterial = burnt;
            var pack = x.root.Find("launcher"); if (pack != null) { pack.localRotation = Quaternion.Euler(-4, 28, 8); pack.localPosition += Vector3.down * .5f; }
            x.root.localRotation *= Quaternion.Euler(0, 0, 3f);
        }

        void OnDied(VehicleTarget v) { }

        void OnBlast(VehicleTarget v)
        {
            var w = md.Map != null ? md.Map.World : null;
            var at = MapRuntime.ToUnity(v.X, (w != null ? w.Ground(v.X, v.Z) : v.Y) + 1.2, v.Z);
            if (pc.grenadeFx != null) pc.grenadeFx.Explode(at, false);
            if (pc.sound != null) pc.sound.Oe("explosion", at);
            float d = Vector3.Distance(at, pc.transform.position + Vector3.up * .9f);
            if (d < Charge.BlastRadius && !pc.Motor.Dead)
            {
                double dmg = Charge.BlastHurtPlayer * System.Math.Pow(1 - d / Charge.BlastRadius, 1.3);
                pc.Hit(at, null); pc.Motor.TakeDamage(dmg, null, true);
            }
            pc.shake = Mathf.Max(pc.shake, Mathf.Clamp01(1.2f - d / 30f));
            md.Toast("«" + v.Name.Trim('«', '»') + "» məhv edildi", "+250"); md.AddScore(250);
        }

        static void Materials()
        {
            if (olive != null) return;
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            olive = new Material(sh) { color = new Color(.27f, .31f, .2f) };
            dark = new Material(sh) { color = new Color(.1f, .11f, .1f) };
            burnt = new Material(sh) { color = new Color(.07f, .065f, .06f) };
        }
    }
}
