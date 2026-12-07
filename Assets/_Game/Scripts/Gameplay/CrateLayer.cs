// E9 — the mission's supply crates in the scene (Core Crate): an olive ammo box with a yellow band at each crate spot; within
// 2.5 m [F] (touch: the interact button) takes what fits (rounds up to the reserve's maximum, grenades, smoke) and leaves the rest;
// an empty crate goes dark. Also the mission's "items" (the history notes, old collectibles): a small paper on the ground, [F]
// reads it out (the hint line) and keeps it taken.
using System.Collections.Generic;
using BQ.Core.Mission;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BQ.Gameplay
{
    public sealed class CrateLayer : MonoBehaviour
    {
        MissionDirector md; PlayerController pc;
        readonly List<(Crate c, Transform t)> crates = new List<(Crate, Transform)>();
        readonly List<(JObject o, Transform t)> notes = new List<(JObject, Transform)>();
        static Material olive, band, empty, paper;
        public IReadOnlyList<(Crate c, Transform t)> Crates => crates;

        public void Init(MissionDirector director, PlayerController player)
        {
            md = director; pc = player;
            if (olive == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                olive = new Material(sh) { color = new Color(.25f, .3f, .18f) }; band = new Material(sh) { color = new Color(.85f, .7f, .15f) };
                empty = new Material(sh) { color = new Color(.12f, .13f, .1f) }; paper = new Material(sh) { color = new Color(.92f, .88f, .76f) };
            }
            foreach (var c in Crate.From(md.Runner.Map))
            {
                var root = new GameObject("SupplyCrate").transform; root.SetParent(transform, false);
                double gy = md.Map != null && md.Map.World != null ? md.Map.World.Ground(c.X, c.Z) : c.Y;
                root.position = MapRuntime.ToUnity(c.X, System.Math.Max(gy, c.Y - .3), c.Z);
                Box(root, new Vector3(0, .25f, 0), new Vector3(.95f, .5f, .55f), olive);
                Box(root, new Vector3(0, .25f, 0), new Vector3(.97f, .1f, .57f), band);
                crates.Add((c, root));
            }
            foreach (var it in (md.Runner.Map["items"] as JArray ?? new JArray()))
            {
                if (!(it is JObject o) || o["x"] == null || ((bool?)o["taken"] ?? false)) continue;
                var root = new GameObject("Note").transform; root.SetParent(transform, false);
                double x = (double)o["x"], z = (double)o["z"]; double gy = md.Map != null && md.Map.World != null ? md.Map.World.Ground(x, z) : (double?)o["y"] ?? 0;
                root.position = MapRuntime.ToUnity(x, gy, z);
                Box(root, new Vector3(0, .03f, 0), new Vector3(.28f, .04f, .36f), paper);
                notes.Add((o, root));
            }
        }

        static void Box(Transform root, Vector3 p, Vector3 s, Material m)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(root, false); b.transform.localPosition = p; b.transform.localScale = s; b.GetComponent<Renderer>().sharedMaterial = m;
        }

        void Update()
        {
            if (md == null || pc == null || !pc.Spawned || pc.Motor.Dead || md.Runner == null) return;
            if (md.PromptText != null && md.PromptText != lastPrompt) return;   // another interaction (flag, depot, aid …) owns [F] now
            var m = pc.Motor; bool press = (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) || TakeRequested;
            TakeRequested = false; lastPrompt = null;
            foreach (var (c, t) in crates)
            {
                if (c.Empty) continue;
                double dx = m.X - c.X, dz = m.Z - c.Z; if (dx * dx + dz * dz > 2.5 * 2.5) continue;
                lastPrompt = "Sursat qutusundan götür"; md.SetPrompt(lastPrompt, -1);
                if (press)
                {
                    var got = c.TakeInto(pc.Gun, pc.Nades);
                    if (got.Count > 0) { md.Toast("Götürüldü", string.Join(" · ", got)); if (pc.sound != null) pc.sound.Oe("pickup"); }
                    else md.Say("Daha götürə bilmirsən — hər şey doludur", 2);
                    if (c.Empty) foreach (var r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterial = empty;
                }
                return;
            }
            for (int i = 0; i < notes.Count; i++)
            {
                var (o, t) = notes[i]; double dx = m.X - (double)o["x"], dz = m.Z - (double)o["z"]; if (dx * dx + dz * dz > 2.2 * 2.2) continue;
                lastPrompt = "Qeydi oxu"; md.SetPrompt(lastPrompt, -1);
                if (press)
                {
                    md.Say((string)o["text"], 8); md.AddScore(100); o["taken"] = true; Destroy(t.gameObject); notes.RemoveAt(i);
                    if (pc.sound != null) pc.sound.Oe("pickup");
                }
                return;
            }
        }
        string lastPrompt;
        /// <summary>The touch interact button / tests: take from the crate in reach this frame.</summary>
        public bool TakeRequested;
    }
}
