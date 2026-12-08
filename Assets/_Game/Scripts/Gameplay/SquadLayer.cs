// T5.4 / C1, C3, C4 — the player's squad in the scene: Core PlayerSquad (the old PSq) on the map's box world, the bodies (placeholder
// figures until the friendly rigs: olive, a green patch on the back, the rifle in front; crouched when aiming, lying when down),
// the rounds (tracers, the shot's sound, the noise the enemies hear, the damage — not the player's kill), the enemy rounds a mate
// takes instead of the player (EnemyDirector.AbsorbHook), the grenades' and strikes' blasts.
// Orders: [O] / touch ƏMR (İZLƏ → QAL → HÜC). Revive: [F] / touch QALDIR held 3 s by a downed mate (a medkit, +200).
// The size: GameFlow.SquadN (the brief's row) — none on the vehicle maps, one on the sniper variant.
using System.Collections.Generic;
using BQ.Core;
using BQ.Core.Ai;
using BQ.Core.Player;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BQ.Gameplay
{
    public sealed class SquadLayer : MonoBehaviour, ISquadWorld
    {
        /// <summary>Tests: the size to use instead of the brief's (−1: the brief's).</summary>
        public static int ForceSize = -1;
        public static SquadLayer Current { get; private set; }

        MissionDirector md; PlayerController pc; EnemyDirector dir; PlayerSquad sq;
        public PlayerSquad Squad => sq;
        readonly List<Transform> bodies = new List<Transform>();
        readonly List<EnemyBrain> live = new List<EnemyBrain>();
        readonly List<int> q = new List<int>();
        double time; float reviveT;
        static Material cloth, skin, mark, metal;

        public void Init(MissionDirector director, PlayerController player, EnemyDirector enemies)
        {
            md = director; pc = player; dir = enemies; Current = this;
            if (dir != null) dir.AbsorbHook = Absorb;
            if (pc != null) pc.Nades.Exploded += OnGrenade;
            DroneStrike.Blasted += OnStrike; RocketLayer.Blasted += OnStrike;
        }

        void OnDestroy()
        {
            DroneStrike.Blasted -= OnStrike; RocketLayer.Blasted -= OnStrike;
            if (pc != null) pc.Nades.Exploded -= OnGrenade;
            if (dir != null && dir.AbsorbHook == (System.Func<EnemyBrain, bool, bool>)Absorb) dir.AbsorbHook = null;
            if (Current == this) Current = null;
        }

        // ---------------------------------------------------------------- ISquadWorld
        BoxWorld W => md != null && md.Map != null ? md.Map.World : null;
        public double Time => time;
        public double PlayerX => pc.Motor.X; public double PlayerY => pc.Motor.Y; public double PlayerZ => pc.Motor.Z; public double PlayerYaw => pc.Motor.Yaw;
        public bool InBox(double x, double z)
        {
            var w = W; if (w == null) return false;
            const double e = .45; double g = w.Ground(x, z);
            w.Query(x - e, z - e, x + e, z + e, q, false);
            foreach (int id in q)
            {
                var s = w.Boxes[id];
                if (s.Solid && x > s.MinX - e && x < s.MaxX + e && z > s.MinZ - e && z < s.MaxZ + e && g + .3 < s.MaxY && g + 1.6 > s.MinY) return true;
            }
            return false;
        }
        public bool Free(double x, double z)
        {
            var w = W; if (w == null) return true;
            if (x < w.MinX + 2 || x > w.MaxX - 2 || z < w.MinZ + 2 || z > w.MaxZ - 2) return false;
            var nav = Nav; if (nav != null) return nav.Free(x, z) && !w.Water(x, z);   // the grid the enemies walk (the box test's .45 m shuts narrow lanes the grid keeps open)
            return !w.Water(x, z) && !InBox(x, z);
        }
        public void Settle(ref double x, ref double z, double y) { var w = W; if (w != null) w.Collide(ref x, ref z, .33, y, y + 1.7); }
        public double Ground(double x, double z) { var w = W; return w != null ? w.Ground(x, z) : 0; }
        public double Support(double x, double z, double top) { var w = W; return w != null ? w.Support(x, z, top, .15) : 0; }
        public bool Blocked(double x, double y, double z, double tx, double ty, double tz) { var w = W; return w != null && w.Blocked(x, y, z, tx, ty, tz); }
        public IReadOnlyList<EnemyBrain> Enemies => live;
        public NavGrid Nav => md != null && md.Map != null ? md.Map.Nav : null;
        public string DiffKey => dir != null ? dir.diffKey : "normal";
        public double Rand() => Random.value;

        // ---------------------------------------------------------------- the size
        static bool Truthy(JToken t) => t != null && t.Type != JTokenType.Null && !(t.Type == JTokenType.Boolean && !(bool)t) && !(t.Type == JTokenType.Integer && (int)t == 0);

        int Size()
        {
            if (ForceSize >= 0) return ForceSize;
            var m = md.Runner != null ? md.Runner.Map : null;
            bool veh = m != null && (Truthy(m["heli"]) || Truthy(m["tank"]) || Truthy(m["uav"]));
            bool sniper = (GameFlow.MissionId != null && GameFlow.MissionId.EndsWith("@sniper")) || (m != null && (int?)m["xtSq"] == 1);
            string id = md.Map != null && md.Map.info != null ? md.Map.info.id : null;
            return PlayerSquad.SizeFor(GameFlow.SquadN(id), veh, sniper);
        }

        void Build()
        {
            sq = new PlayerSquad(Size());
            sq.Radio += s => md.Say(s, 4.5f);
            sq.Fired += OnFired;
            if (cloth == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                cloth = new Material(sh) { color = new Color(.33f, .38f, .25f) }; skin = new Material(sh) { color = new Color(.72f, .55f, .42f) };
                mark = new Material(sh) { color = new Color(.3f, .85f, .35f) }; metal = new Material(sh) { color = new Color(.12f, .12f, .11f) };
            }
            foreach (var a in sq.M)
            {
                var root = new GameObject("Mate_" + a.Name).transform; root.SetParent(transform, false);
                var body = new GameObject("body").transform; body.SetParent(root, false);
                Part(body, PrimitiveType.Capsule, new Vector3(0, .9f, 0), new Vector3(.5f, .9f, .4f), cloth);
                Part(body, PrimitiveType.Sphere, new Vector3(0, 1.72f, 0), new Vector3(.24f, .24f, .24f), skin);
                Part(body, PrimitiveType.Sphere, new Vector3(0, 1.8f, 0), new Vector3(.28f, .18f, .28f), cloth);
                Part(body, PrimitiveType.Cube, new Vector3(0, 1.25f, -.22f), new Vector3(.14f, .14f, .02f), mark);   // ours: the green patch on the back
                Part(body, PrimitiveType.Cube, new Vector3(.12f, 1.3f, .45f), new Vector3(.06f, .09f, .85f), metal);  // the rifle
                bodies.Add(root);
            }
            sq.Regroup(this);
            Debug.Log($"[BQ-SQ] dəstə: {sq.M.Count} nəfər");
        }

        static void Part(Transform root, PrimitiveType t, Vector3 pos, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(root, false); g.transform.localPosition = pos; g.transform.localScale = size;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        // ---------------------------------------------------------------- the frame
        void Update()
        {
            if (md == null || pc == null || md.Runner == null) return;
            if (sq == null) { if (!pc.Spawned) return; Build(); }
            float dt = Mathf.Min(UnityEngine.Time.deltaTime, .05f);
            var tc = pc.touch != null && pc.touch.Active ? pc.touch : null;
            if (tc != null) tc.SetOrder(sq.M.Count > 0 ? sq.OrderLabel : null, sq.OrderKey);
            if (dt <= 0) return;   // paused
            time += dt;
            live.Clear();
            if (dir != null) foreach (var b in dir.Brains) if (!b.Dead && (!(b.Tag is Soldier so) || so.isActiveAndEnabled)) live.Add(b);
            bool free = !pc.Motor.Dead && !DroneStrike.Active && !Hud.BagOpen;
            var kb = Keyboard.current;
            if (free && ((kb != null && kb.oKey.wasPressedThisFrame) || (tc != null && tc.OrderPressed))) Order();
            if (!pc.Motor.Dead) sq.Update(this, dt);
            Revive(dt, free, kb, tc);
            Sync(dt);
        }

        /// <summary>The next order (İZLƏ → QAL → HÜC), the attack point where the player looks.</summary>
        public bool Order()
        {
            if (sq == null || sq.M.Count == 0) return false;
            var m = pc.Motor; double cp = System.Math.Cos(m.Pitch);
            bool ok = sq.NextOrder(this, m.HeadX, m.HeadY, m.HeadZ, -System.Math.Sin(m.Yaw) * cp, System.Math.Sin(m.Pitch), -System.Math.Cos(m.Yaw) * cp);
            if (ok && pc.sound != null) pc.sound.Oe("radioStatic");
            return ok;
        }

        void Revive(float dt, bool free, Keyboard kb, TouchControls tc)
        {
            var a = free ? sq.DownNear(this) : null;
            if (tc != null) tc.SetRevive(a != null);
            if (a == null) { reviveT = 0; return; }
            bool held = (kb != null && kb.fKey.isPressed) || (tc != null && tc.ReviveHeld);
            int left = BQ.Core.Revive.BleedSecondsLeft((float)a.DeathT);
            if (!held) { reviveT = 0; md.SetPrompt($"qaldır: {a.Name} ({left} s)", 0); return; }   // (the HUD puts "[F] basıb saxla — " before it)
            if (pc.medkits <= 0) { reviveT = 0; md.Say("Tibbi çanta qalmayıb", 2); return; }
            reviveT += dt;
            md.SetPrompt($"Qaldırılır: {a.Name}", Mathf.Clamp01(reviveT / (float)PlayerSquad.ReviveHold));
            if (reviveT < PlayerSquad.ReviveHold) return;
            reviveT = 0; RevivePlayerMate(a);
        }

        /// <summary>__rvUp: a medkit, back in line at 50 hp, +200.</summary>
        public void RevivePlayerMate(PlayerSquad.Member a)
        {
            pc.medkits = System.Math.Max(0, pc.medkits - 1);
            sq.Revive(this, a); md.AddScore(BQ.Core.Revive.ReviveScore); md.Toast("Yoldaş qaldırıldı", "+200");
            if (pc.sound != null) pc.sound.Oe("pickup");
        }

        void Sync(float dt)
        {
            for (int i = 0; i < bodies.Count && i < sq.M.Count; i++)
            {
                var a = sq.M[i]; var b = bodies[i];
                b.position = MapRuntime.ToUnity(a.X, a.Y, a.Z);
                b.rotation = Quaternion.Euler(0, (float)(-a.Yaw * Mathf.Rad2Deg), 0);
                var body = b.GetChild(0);
                Quaternion want = a.Dead ? Quaternion.Euler(-84, 0, 0) : Quaternion.identity;   // down / fallen: on his back
                body.localRotation = Quaternion.Slerp(body.localRotation, want, Mathf.Min(1, dt * 8));
                body.localPosition = a.Dead ? new Vector3(0, .2f, 0) : Vector3.zero;
                float sy = !a.Dead && a.Crouch ? .7f : 1f;
                body.localScale = new Vector3(1, Mathf.MoveTowards(body.localScale.y, sy, dt * 3), 1);
            }
        }

        // ---------------------------------------------------------------- rounds and blasts
        void OnFired(PlayerSquad.Member a, EnemyBrain t, double[] mz, double[] end, bool hit, double dmg)
        {
            Vector3 from = MapRuntime.ToUnity(mz[0], mz[1], mz[2]), to = MapRuntime.ToUnity(end[0], end[1], end[2]);
            if (dir != null) { dir.Tracer(from, to); dir.Noise(a.X, a.Y + 1.5, a.Z, 70, "gunshot", "squad"); }
            if (pc.sound != null) pc.sound.Oe("enemyRifle", from);
            if (hit && t.Tag is Soldier so) so.Damage(dmg, MapRuntime.ToUnity(a.X, a.Y + 1.4, a.Z), null, false, true);
        }

        bool Absorb(EnemyBrain e, bool sniper)
        {
            if (sq == null || pc.Motor.Dead) return false;
            var st = dir != null ? dir.Stats : null;
            var m = sq.Absorb(this, e, sniper, st != null ? st.Acc : .78, st != null ? st.Dmg : 8, e.MuzzleX, e.MuzzleY, e.MuzzleZ, out _);
            if (m == null) return false;
            dir.ShotFx(e, MapRuntime.ToUnity(m.X + Random.Range(-.6f, .6f), m.Y + 1.2 + Random.Range(-.5f, .5f), m.Z + Random.Range(-.6f, .6f)));
            return true;
        }

        void OnGrenade(Grenade g) { if (sq != null && !g.Smoke) sq.Blast(this, g.X, g.Y, g.Z, BQ.Core.Player.Grenades.Radius, g.ByPlayer); }
        void OnStrike(double x, double y, double z, double r) { if (sq != null) sq.Blast(this, x, y, z, r, true); }
    }
}
