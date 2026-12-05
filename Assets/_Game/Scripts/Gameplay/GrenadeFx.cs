// T4.6 — the grenades in the world: the old little egg (radius 9 cm, 1.3 tall; frag #3c4630, smoke #7a8270) spinning in
// flight, the blast (dust ball, debris, sparks, a flash, a scorch mark; the camera shakes by distance as the old
// x.shake) and the smoke screen (a thick grey cloud for ~14 s). Follows BQ.Core.Player.Grenades each frame.
using System.Collections.Generic;
using BQ.Core.Player;
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class GrenadeFx : MonoBehaviour
    {
        public ShotFx fx;
        readonly Dictionary<Grenade, Transform> views = new Dictionary<Grenade, Transform>();
        Material frag, smoke; Mesh egg;
        readonly List<(Vector3 p, float t)> clouds = new List<(Vector3, float)>();

        void Init()
        {
            if (egg != null) return;
            egg = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            frag = new Material(sh) { color = new Color(.235f, .275f, .19f) }; smoke = new Material(sh) { color = new Color(.48f, .51f, .44f) };
        }

        /// <summary>Moves the grenade eggs to their flight (old coordinates → Unity) and drops the gone ones.</summary>
        public void Sync(Grenades g, float dt)
        {
            Init();
            foreach (var e in g.Live)
            {
                if (!views.TryGetValue(e, out var t))
                {
                    var go = new GameObject("Grenade"); go.transform.SetParent(transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = egg;
                    go.AddComponent<MeshRenderer>().sharedMaterial = e.Smoke ? smoke : frag;
                    t = go.transform; t.localScale = new Vector3(.18f, .234f, .18f); views[e] = t;
                }
                t.position = MapRuntime.ToUnity(e.X, e.Y, e.Z);
                if (!e.Rest) t.rotation = Quaternion.Euler(-8 * dt * Mathf.Rad2Deg, 0, 5 * dt * Mathf.Rad2Deg) * t.rotation;
            }
            if (views.Count > g.Live.Count)
            {
                var gone = new List<Grenade>();
                foreach (var kv in views) if (!g.Live.Contains(kv.Key)) gone.Add(kv.Key);
                foreach (var k in gone) { Destroy(views[k].gameObject); views.Remove(k); }
            }
            // smoke screens keep pouring for a while
            for (int i = clouds.Count - 1; i >= 0; i--)
            {
                var (p, left) = clouds[i]; left -= dt;
                if (fx != null && Random.value < dt * 14) fx.Smoke(p, 1);
                if (left <= 0) clouds.RemoveAt(i); else clouds[i] = (p, left);
            }
        }

        /// <summary>A grenade went off at p (Unity): blast or smoke.</summary>
        public void Explode(Vector3 p, bool isSmoke)
        {
            if (fx == null) return;
            if (isSmoke) { fx.Smoke(p, 12); clouds.Add((p, 14f)); }
            else fx.Blast(p);
        }
    }
}
