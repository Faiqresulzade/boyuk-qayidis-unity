// T4.4 / Faz 5 groundwork — an enemy soldier as a target: the model standing at its mission spawn, the old hit spheres and
// health (BQ.Core.Player.SoldierHits), shot → hurt flinch, killed → falls away from the shot and lies there. The AI
// (patrol, cover, firing back) comes with Faz 5; until then they stand guard.
using System.Collections;
using System.Collections.Generic;
using BQ.Core.Player;
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class Soldier : MonoBehaviour
    {
        public static readonly List<Soldier> All = new List<Soldier>();
        public bool mg;
        public double health = 100;
        public bool Dead { get; private set; }

        void OnEnable() { All.Add(this); health = SoldierHits.Health(mg, false); }
        void OnDisable() => All.Remove(this);

        /// <summary>Nearest sphere this soldier puts in the way of a ray (old coordinates), within maxT; −1 if none.</summary>
        public int Hit(double ox, double oy, double oz, double dx, double dy, double dz, double maxT, out double t)
        {
            t = maxT;
            if (Dead) return -1;
            MapRuntime.ToOld(transform.position, out double x, out double y, out double z);
            double yaw = -transform.eulerAngles.y * Mathf.Deg2Rad;
            return SoldierHits.Hit(ox, oy, oz, dx, dy, dz, maxT, x, y, z, yaw, 0, out t);
        }

        public void Damage(double amount, Vector3 from)
        {
            if (Dead) return;
            health -= amount;
            if (health <= 0) { Dead = true; StartCoroutine(Fall(from)); }
        }

        IEnumerator Fall(Vector3 from)
        {
            var an = GetComponentInChildren<Animator>(); if (an != null) an.enabled = false;
            var away = transform.position - from; away.y = 0; if (away.sqrMagnitude < 1e-4f) away = -transform.forward;
            var axis = Vector3.Cross(Vector3.up, away.normalized);
            var r0 = transform.rotation; var p0 = transform.position;
            for (float t = 0; t < 1; t += Time.deltaTime / .6f)
            {
                float k = t * t;
                transform.SetPositionAndRotation(p0, Quaternion.AngleAxis(88f * k, axis) * r0);
                yield return null;
            }
            transform.SetPositionAndRotation(p0, Quaternion.AngleAxis(88f, axis) * r0);
        }
    }
}
