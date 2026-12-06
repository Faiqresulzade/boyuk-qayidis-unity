// T6.2 — the minefield stage in the scene: runs BQ.Core.Mission.MineField (the old buildMinefield / updateMines) for the
// current stage — the mines are shown once seen (2 m standing, 4.6 m crouching / prone), a mine under a foot clicks and goes
// off .4 s later (a blast with the grenade's effect, up to 95 hurt within 3.6 m), [F] held 2.5 s beside a seen mine defuses
// it (+50) — and puts the old warning signs along the lane's edges (a pole every 14 m, a red board).
// Created by MissionDirector; the HUD reads Prompt / Progress for the defuse ring.
using System.Collections.Generic;
using BQ.Core.Mission;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BQ.Gameplay
{
    public sealed class MineLayer : MonoBehaviour
    {
        MissionDirector md; PlayerController pc;
        MineField cur; int curStage = -1;
        readonly List<Transform> marks = new List<Transform>(); GameObject root;
        static Material mineMat, signMat, poleMat, triggerMat; static Texture2D signTex;
        bool hinted;

        /// <summary>"Minanı zərərsizləşdir" while a seen armed mine is in reach, else null; and the hold's progress 0…1.</summary>
        public string Prompt { get; private set; }
        public float Progress { get; private set; }

        public void Init(MissionDirector director, PlayerController player) { md = director; pc = player; }

        void Update()
        {
            if (md == null || md.Runner == null || pc == null) return;
            var f = md.Runner.Mines;
            if (f != cur || curStage != md.Runner.StageIdx) Rebuild(f);
            Prompt = null; Progress = 0;
            if (cur == null || !pc.Spawned) return;
            var m = pc.Motor;
            bool hold = Keyboard.current != null && Keyboard.current.fKey.isPressed && !pc.useSimulated;
            int score = cur.Update(Mathf.Min(Time.deltaTime, .05f), m.X, m.Z, m.Crouch || m.Prone, m.OnGround && !m.Dead, hold && !m.Dead);
            if (score != 0) md.AddScore(score);
            for (int i = 0; i < cur.Mines.Count; i++)
            {
                var k = cur.Mines[i]; var t = marks[i];
                bool show = k.Seen && !k.Gone; if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);
                if (show) t.GetComponent<Renderer>().sharedMaterial = k.Armed ? mineMat : DefusedMat(); t.GetChild(0).gameObject.SetActive(k.Armed);
            }
            // the prompt: the nearest seen armed mine in reach (the core decides which one the hold works on)
            var tgt = cur.DefuseTarget;
            if (tgt == null)
                foreach (var k in cur.Mines)
                {
                    if (!k.Armed || !k.Seen || k.Gone) continue;
                    float dx = (float)(m.X - k.X), dz = (float)(m.Z - k.Z);
                    if (dx * dx + dz * dz < MineField.DefuseRange * MineField.DefuseRange) { Prompt = "Minanı zərərsizləşdir"; break; }
                }
            else Prompt = "Minanı zərərsizləşdir";
            Progress = (float)cur.DefuseProgress;
            if (Prompt != null) md.SetPrompt(Prompt, Progress);
        }

        static Material defusedMat;
        static Material DefusedMat() { if (defusedMat == null) { defusedMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.34f, .42f, .22f) }; } return defusedMat; }

        void Rebuild(MineField f)
        {
            if (cur != null) { cur.Revealed -= OnRevealed; cur.Clicked -= OnClicked; cur.Exploded -= OnExploded; cur.Defused -= OnDefused; }
            if (root != null) Destroy(root);
            marks.Clear(); cur = f; curStage = md.Runner.StageIdx; hinted = false;
            if (f == null) return;
            f.Revealed += OnRevealed; f.Clicked += OnClicked; f.Exploded += OnExploded; f.Defused += OnDefused;
            Materials();
            root = new GameObject("Minefield"); root.transform.SetParent(transform, false);
            var w = md.Map != null ? md.Map.World : null;
            foreach (var k in f.Mines)
            {
                // a pressure mine: a dark disc standing out of the grass with a red trigger on top (the old one was a flat disc;
                // our grass is taller, so it is raised)
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(root.transform, false); c.transform.localScale = new Vector3(.46f, .07f, .46f);
                c.transform.position = MapRuntime.ToUnity(k.X, (w != null ? w.Ground(k.X, k.Z) : 0) + .1, k.Z);
                c.GetComponent<Renderer>().sharedMaterial = mineMat; c.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var tr = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(tr.GetComponent<Collider>());
                tr.transform.SetParent(c.transform, false); tr.transform.localPosition = new Vector3(0, 1.1f, 0); tr.transform.localScale = new Vector3(.3f, .6f, .3f);
                tr.GetComponent<Renderer>().sharedMaterial = triggerMat; tr.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                c.SetActive(false); marks.Add(c.transform);
            }
            // the warning signs along the zone's edges (the old: every 14 m, 1.5 m outside, facing the lane)
            var st = md.Runner.Stage; var z = st["zone"] as Newtonsoft.Json.Linq.JObject;
            if (z != null)
            {
                double x0 = (double)z["x0"], x1 = (double)z["x1"], z0 = (double)z["z0"], z1 = (double)z["z1"]; bool axisX = (string)st["axis"] == "x";
                void Sign(double x, double zz, float yaw)
                {
                    double y = w != null ? w.Ground(x, zz) : 0;
                    var pole = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(pole.GetComponent<Collider>());
                    pole.transform.SetParent(root.transform, false); pole.transform.localScale = new Vector3(.06f, 1.1f, .06f);
                    pole.transform.position = MapRuntime.ToUnity(x, y + .55, zz); pole.GetComponent<Renderer>().sharedMaterial = poleMat;
                    var board = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(board.GetComponent<Collider>());
                    board.transform.SetParent(root.transform, false); board.transform.localScale = new Vector3(.75f, .75f, 1);
                    board.transform.position = MapRuntime.ToUnity(x, y + 1.1, zz) + Vector3.up * .0f; board.transform.rotation = Quaternion.Euler(0, yaw, 0);
                    board.GetComponent<Renderer>().sharedMaterial = signMat;
                }
                if (axisX) for (double q = z0; q <= z1; q += 14) { Sign(x0 - 1.5, q, 90); Sign(x1 + 1.5, q, -90); }
                else for (double q = x0; q <= x1; q += 14) { Sign(q, z0 - 1.5, 0); Sign(q, z1 + 1.5, 180); }
            }
        }

        static void Materials()
        {
            if (mineMat != null) return;
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            mineMat = new Material(sh) { color = new Color(.23f, .25f, .19f) };
            poleMat = new Material(sh) { color = new Color(.22f, .17f, .12f) };
            triggerMat = new Material(sh) { color = new Color(.75f, .08f, .06f) };
            // the board: red with a white frame and a white "!" (no lettering — the old one carried none either)
            signTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                bool frame = x < 5 || y < 5 || x > 58 || y > 58;
                bool bar = x > 28 && x < 36 && y > 22 && y < 52, dot = x > 28 && x < 36 && y > 10 && y < 18;
                signTex.SetPixel(x, y, frame || bar || dot ? new Color(.95f, .95f, .9f) : new Color(.74f, .1f, .08f));
            }
            signTex.Apply(); signTex.filterMode = FilterMode.Point;
            signMat = new Material(sh); signMat.SetTexture("_BaseMap", signTex); signMat.SetFloat("_Cull", 0);
        }

        // ------------------------------------------------------------------------------------------------ events
        void OnRevealed(MineField.Mine k)
        {
            if (hinted) return; hinted = true;
            md.Say("Mina aşkarlandı! Yan keç və ya yanında [F] basıb saxla — zərərsizləşdir.", 5);
        }
        void OnClicked(MineField.Mine k) { if (pc.sound != null) pc.sound.Oe("click", MapRuntime.ToUnity(k.X, 0, k.Z)); }
        void OnDefused(MineField.Mine k) { md.Toast("Mina zərərsizləşdirildi", "+50"); if (pc.sound != null) pc.sound.Oe("pickup"); }
        void OnExploded(MineField.Mine k)
        {
            var w = md.Map != null ? md.Map.World : null;
            var at = MapRuntime.ToUnity(k.X, (w != null ? w.Ground(k.X, k.Z) : 0) + .2, k.Z);
            if (pc.grenadeFx != null) pc.grenadeFx.Explode(at, false);
            if (pc.sound != null) pc.sound.Oe("explosion", at);
            float d = Vector3.Distance(at, pc.transform.position + Vector3.up * .9f);
            if (d < MineField.BlastRadius && !pc.Motor.Dead)
            {
                // the old Dr(…, {R: 3.6, pdmg: 95}): pdmg · (1 − d / R)^1.3 (× .25 behind cover, not modelled here); TakeDamage doubles it
                double dmg = MineField.BlastHurtPlayer * System.Math.Pow(1 - d / MineField.BlastRadius, 1.3);
                pc.Hit(at, null); pc.Motor.TakeDamage(dmg, null, true);
            }
            pc.shake = Mathf.Max(pc.shake, Mathf.Clamp01(1.2f - d / 20f));
        }
    }
}
