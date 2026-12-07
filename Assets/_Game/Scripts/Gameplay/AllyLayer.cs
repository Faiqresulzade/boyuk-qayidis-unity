// T6.2 — the overwatch stage's friendly squad in the scene (placeholder bodies until the friendly rigs): each fighter on its
// formation spot along the path (Core AllySquad), lying down while the squad holds, turned to the threat; while lying they fire
// back now and then (the old: every 0.9–2.2 s, 12 % of the shots hit for 34). The squad's health is the Core's.
using System.Collections.Generic;
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class AllyLayer : MonoBehaviour
    {
        MissionDirector md; PlayerController pc; BQ.Core.Mission.AllySquad sq;
        readonly List<Transform> bodies = new List<Transform>(); readonly List<float> fireT = new List<float>();
        static Material cloth, skin, mark;

        public void Init(MissionDirector director, PlayerController player) { md = director; pc = player; }

        double Ground(double x, double z) => md.Map != null && md.Map.World != null ? md.Map.World.Ground(x, z) : 0;

        void Update()
        {
            if (md == null || md.Runner == null) return;
            var s = md.Runner.Squad;
            if (s != sq) Build(s);
            if (sq == null) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            for (int i = 0; i < bodies.Count && i < sq.M.Count; i++)
            {
                var m = sq.M[i]; var b = bodies[i];
                b.position = MapRuntime.ToUnity(m.X, Ground(m.X, m.Z), m.Z);
                b.rotation = Quaternion.Euler(sq.Hold ? -80 : 0, (float)(-m.Yaw * Mathf.Rad2Deg) + 180, 0);   // lying: tipped forward toward the threat
                if (sq.Hold && sq.Threat != null && sq.Alive)
                {
                    fireT[i] -= dt;
                    if (fireT[i] <= 0)
                    {
                        fireT[i] = Random.Range(.9f, 2.2f);
                        if (pc != null && pc.sound != null) pc.sound.Oe("rifle", b.position + Vector3.up);
                        if (Random.value < .12f) Hit(sq.Threat[0], sq.Threat[1], b.position);
                    }
                }
            }
        }

        static void Hit(double x, double z, Vector3 from)
        {
            var at = MapRuntime.ToUnity(x, 0, z); Soldier best = null; float bd = 3f;
            foreach (var so in Soldier.All) { if (so == null || so.Dead) continue; var d = new Vector2(so.transform.position.x - at.x, so.transform.position.z - at.z).magnitude; if (d < bd) { bd = d; best = so; } }
            if (best != null) best.Damage(34, from);
        }

        void Build(BQ.Core.Mission.AllySquad s)
        {
            foreach (var b in bodies) if (b != null) Destroy(b.gameObject);
            bodies.Clear(); fireT.Clear(); sq = s;
            if (s == null) return;
            if (cloth == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                cloth = new Material(sh) { color = new Color(.3f, .36f, .24f) }; skin = new Material(sh) { color = new Color(.72f, .55f, .42f) };
                mark = new Material(sh) { color = new Color(.3f, .85f, .35f) };
            }
            for (int i = 0; i < s.M.Count; i++)
            {
                var root = new GameObject("Ally" + i).transform; root.SetParent(transform, false);
                Part(root, PrimitiveType.Capsule, new Vector3(0, .9f, 0), new Vector3(.5f, .9f, .4f), cloth);
                Part(root, PrimitiveType.Sphere, new Vector3(0, 1.72f, 0), new Vector3(.24f, .24f, .24f), skin);
                Part(root, PrimitiveType.Sphere, new Vector3(0, 1.8f, 0), new Vector3(.28f, .18f, .28f), cloth);
                Part(root, PrimitiveType.Cube, new Vector3(0, 1.25f, -.22f), new Vector3(.12f, .12f, .02f), mark);   // a green patch on the back: ours
                bodies.Add(root); fireT.Add(Random.Range(.5f, 2f));
            }
        }

        static void Part(Transform root, PrimitiveType t, Vector3 pos, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root, false); g.transform.localPosition = pos; g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
        }
    }
}
