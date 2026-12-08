// T5.1 — runs the enemy brains (BQ.Core.Ai) over the map: it is their world (IAiWorld: the player as they sense him, the
// old sight test on the box world, the noises the player makes, live grenades), ticks squads / fire tokens / brains,
// moves the soldier bodies, and turns enemy rounds into tracers, impacts and the player's damage.
using System;
using System.Collections.Generic;
using System.Linq;
using BQ.Core;
using BQ.Core.Ai;
using BQ.Core.Player;
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class EnemyDirector : MonoBehaviour, IAiWorld
    {
        public PlayerController player;
        public string diffKey = "normal";
        public bool aiEnabled = true;
        public static EnemyDirector Current { get; private set; }

        readonly AiPlayer ap = new AiPlayer();
        readonly List<EnemyBrain> brains = new List<EnemyBrain>();
        readonly Dictionary<string, Squad> squads = new Dictionary<string, Squad>();
        readonly List<AiSound> sounds = new List<AiSound>();
        readonly List<AiGrenade> grenades = new List<AiGrenade>();
        readonly System.Random rng = new System.Random(7);
        readonly List<int> q = new List<int>();
        int seq; double time;
        EnemyStats stats;
        Material tracerMat;
        readonly List<(LineRenderer lr, float t)> tracers = new List<(LineRenderer, float)>();

        public event Action<EnemyBrain> Spotted;
        public event Action<EnemyBrain> Killed;
        public event Action<EnemyShot.Result> PlayerShotAt;
        public int Kills, RoundsAtPlayer, HitsOnPlayer;
        public IReadOnlyList<EnemyBrain> Brains => brains;

        // ---------------------------------------------------------------- IAiWorld
        public double Time => time;
        public AiPlayer Player => ap;
        public EnemyStats Stats => stats;
        public string DiffKey => diffKey;
        public double FogFar => RenderSettings.fog ? RenderSettings.fogEndDistance : 0;
        public bool SafeStart => false;
        public double Rand() => rng.NextDouble();
        BoxWorld W => player != null && player.map != null ? player.map.World : null;
        public bool Blocked(double x, double y, double z, double tx, double ty, double tz) => W != null && W.Blocked(x, y, z, tx, ty, tz);
        public bool Smoke(double x, double y, double z, double tx, double ty, double tz) => false;   // smoke clouds block sight with T4.6b
        public bool Bullet(double x, double y, double z, double dx, double dy, double dz, double len, out BoxWorld.BulletHit hit)
        { hit = default; return W != null && W.Bullet(x, y, z, dx, dy, dz, len, out hit); }
        public double Ground(double x, double z) => W != null ? W.Ground(x, z) : 0;

        /// <summary>$i where the map has no nav grid: dry, and no solid box at body height within .35 m.</summary>
        public bool Walkable(double x, double z)
        {
            var w = W; if (w == null) return true;
            if (w.Water(x, z)) return false;
            double g = w.Ground(x, z);
            w.Query(x - .35, z - .35, x + .35, z + .35, q);
            foreach (int id in q) { var b = w.Boxes[id]; if (b.Solid && b.MaxY > g + .45 && b.MinY < g + 1.6 && b.Ray == null) return false; }
            return true;
        }
        public NavGrid Nav => player != null && player.map != null ? player.map.Nav : null;
        public CoverGrid Covers => player != null && player.map != null ? player.map.Covers : null;
        public int PathBudget { get; set; }
        public int CoverBudget { get; set; }
        public void Settle(ref double x, ref double y, ref double z)
        {
            var w = W; if (w == null) return;
            w.Collide(ref x, ref z, .33, y, y + 1.7);
            y = w.Support(x, z, y + .1, .3);
        }

        public double NextEnemyGrenade { get; set; }
        public void EnemyGrenade(EnemyBrain e, double x, double y, double z, double vx, double vy, double vz, double fuse)
        {
            if (player == null) return;
            var g = player.Nades.Spawn(x, y, z, vx, vy, vz, fuse, false, false); g.Owner = e;
            if (player.sound != null) player.sound.Oe("throw");
        }

        public IReadOnlyList<AiSound> Sounds => sounds;
        public int SoundSeq => seq;
        public IReadOnlyList<AiGrenade> Grenades => grenades;
        public IReadOnlyList<EnemyBrain> Enemies => brains;

        public void Noise(double x, double y, double z, double radius, string type, string src)
        {
            sounds.Add(new AiSound { Seq = ++seq, X = x, Y = y, Z = z, Radius = radius, Type = type, Src = src, T = time });
            if (sounds.Count > 40) sounds.RemoveAt(0);
        }

        /// <summary>The player's squad (SquadLayer): may take an enemy round instead of the player (the old x.psq.absorb).</summary>
        public Func<EnemyBrain, bool, bool> AbsorbHook;
        public bool Absorb(EnemyBrain e, bool sniper) => AbsorbHook != null && AbsorbHook(e, sniper);

        /// <summary>An enemy round that went elsewhere (a squad mate): the tracer from the muzzle and the shot's sound.</summary>
        public void ShotFx(EnemyBrain e, Vector3 to)
        {
            var so = e.Tag as Soldier; Vector3 from = MapRuntime.ToUnity(e.MuzzleX, e.MuzzleY, e.MuzzleZ);
            if (so != null) { var mz = Muzzle(so); if (mz != null) from = mz.position; }
            Tracer(from, to);
            if (player != null && player.sound != null) player.sound.Oe(e.Role == "mg" ? "mg" : e.Role == "sniper" ? "sniper" : "enemyRifle", from);
        }

        public void EnemyShot(EnemyBrain e, EnemyShot.Result r)
        {
            RoundsAtPlayer++;
            var so = e.Tag as Soldier;
            Vector3 from = MapRuntime.ToUnity(r.Mx, r.My, r.Mz), to = MapRuntime.ToUnity(r.Ex, r.Ey, r.Ez);
            if (so != null) { var mz = Muzzle(so); if (mz != null) from = mz.position; }
            Tracer(from, to);
            var snd = player != null ? player.sound : null;
            if (snd != null) snd.Oe(e.Role == "mg" ? "mg" : e.Role == "sniper" ? "sniper" : "enemyRifle", from);
            if (r.Hit && player != null && !player.Motor.Dead)
            {
                HitsOnPlayer++;
                player.Hit(from, r.Part);
                player.Motor.TakeDamage(r.Damage, r.Part);
                player.shake = Mathf.Max(player.shake, .35f);
            }
            else if (r.Impact && player != null)
            {
                var ip = MapRuntime.ToUnity(r.Ix, r.Iy, r.Iz);
                if (player.shotFx != null) player.shotFx.Play(ip, new Vector3((float)r.Surface.Nx, (float)r.Surface.Ny, (float)-r.Surface.Nz), r.Surface.Mat);
                double tt = Math.Sqrt((r.Ix - ap.X) * (r.Ix - ap.X) + (r.Iy - ap.Y) * (r.Iy - ap.Y) + (r.Iz - ap.Z) * (r.Iz - ap.Z));
                if (tt < 14 && snd != null && r.Surface.Mat != "water") snd.Oe("impact", ip, .75, r.Surface.Terrain ? "dirt" : r.Surface.Mat, tt < 6);
            }
            if (r.Hit && snd != null) snd.Oe("impact", MapRuntime.ToUnity(ap.HeadX, ap.HeadY - .4, ap.HeadZ), .7, "flesh");
            if (r.Whiz && player != null) { player.shake = Mathf.Max(player.shake, .12f); if (snd != null) snd.Oe("whiz", MapRuntime.ToUnity(ap.HeadX, ap.HeadY, ap.HeadZ)); }
            PlayerShotAt?.Invoke(r);
        }

        // ---------------------------------------------------------------- setup

        void Awake() { Current = this; }

        void Start()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            // Ss(): the yg row eased by map (Mincivan) and map order (__lvE); the new-player ease and co-op come with the save (Faz 6)
            var info = player != null && player.map != null ? player.map.info : null;
            var table = new Dictionary<string, EnemyStats> { { "easy", Table("easy") }, { "normal", Table("normal") }, { "hard", Table("hard") } };
            var md = FindAnyObjectByType<MissionDirector>(); var ctx = md != null && md.Runner != null ? md.Runner.Diff : null;   // the mission's context: the variant, the squad, a new player's ease
            DifficultyContext c0 = ctx ?? default; c0.DiffKey = diffKey;
            stats = Difficulty.Resolve(table, ctx.HasValue ? c0 : new DifficultyContext { DiffKey = diffKey, MapId = info != null ? info.id : null, MapOrder = info != null ? info.order : 0, Variant = "std", SquadSize = 2 });
            Build();
            if (player != null)
            {
                player.Gun.Fired += s => Noise(s.Ox, s.Oy, s.Oz, s.Gun.Noise, "gunshot", "player");
                player.Motor.Step += (vol, radius) => { if (radius > 0) Noise(player.Motor.X, player.Motor.Y, player.Motor.Z, radius, "step", "player"); };
                player.ShotHit += (from, at, hit, gun) => { MapRuntime.ToOld(at, out double x, out double y, out double z); Noise(x, y, z, gun.Id == "pistol" ? 7 : 10, "impact", "player"); };
                player.Nades.Exploded += OnBlast;
            }
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            tracerMat = new Material(sh) { color = new Color(1f, .62f, .32f, 1f) };
        }

        /// <summary>The old yg row (normal unless set).</summary>
        static EnemyStats Table(string k) => k == "easy" ? new EnemyStats { Name = "Asan", Acc = .5, Dmg = 6, React = 1.35, Detect = 1.4, Hp = 125, Atk = 3 }
            : k == "hard" ? new EnemyStats { Name = "Çətin", Acc = 1.35, Dmg = 15, React = .6, Detect = .75, Hp = 80, Atk = 5 }
            : new EnemyStats { Name = "Normal", Acc = .78, Dmg = 8, React = 1, Detect = 1.05, Hp = 100, Atk = 4 };

        void Build()
        {
            FireTokens.Reset();   // (the mission may already have brought soldiers in before this Start: keep them)
            foreach (var so in Soldier.All.ToArray()) Add(so);
            Covers?.Reset();
            Debug.Log($"[BQ-AI] {brains.Count} düşmən, {squads.Count} dəstə ({diffKey}), nav {(Nav != null ? $"{Nav.W}×{Nav.D}" : "yoxdur")}, örtük nöqtəsi {Covers?.All.Count ?? 0}");
        }

        int nextId;

        /// <summary>A soldier joins the fight (at the start, or spawned by the mission later): its brain, its squad (the mission
        /// group, or its own patrol squad).</summary>
        public EnemyBrain Add(Soldier so)
        {
            if (so.Brain != null) return so.Brain;
            MapRuntime.ToOld(so.transform.position, out double x, out _, out double z);
            double yaw = -so.transform.eulerAngles.y * Mathf.Deg2Rad;
            double[][] pat = null;
            if (so.patrol != null && so.patrol.Length >= 4) { pat = new double[so.patrol.Length / 2][]; for (int k = 0; k < pat.Length; k++) pat[k] = new double[] { so.patrol[2 * k], so.patrol[2 * k + 1] }; }
            var b = new EnemyBrain(this, nextId++, so.mg ? "mg" : so.role, x, z, yaw, so.isStatic, so.wave, null, pat) { Tag = so };
            if (!float.IsNaN(so.fixedY)) { b.FixedY = so.fixedY; b.Y = so.fixedY; }
            if (so.windows != null && so.windows.Length >= 4)
            { b.Windows = new double[so.windows.Length / 4][]; for (int k = 0; k < b.Windows.Length; k++) b.Windows[k] = new double[] { so.windows[4 * k], so.windows[4 * k + 1], so.windows[4 * k + 2], so.windows[4 * k + 3] }; }
            string key = so.group > 0 ? "g" + so.group : "p" + b.Id;
            if (!squads.TryGetValue(key, out var sq)) squads[key] = sq = new Squad(key);
            sq.Add(b);
            if (so.wave) sq.Report(this, ap.X, ap.Y, ap.Z, false);
            b.Spotted += e => { Spotted?.Invoke(e); if (player != null && player.sound != null) player.sound.Oe("alert"); };
            b.Died += e => { Kills++; Killed?.Invoke(e); };
            so.Brain = b; so.Director = this;
            brains.Add(b);
            return b;
        }

        /// <summary>Some live mission soldier (not a wave one) is in combat — the stealth stage's alarm.</summary>
        public bool AnyCombat() { foreach (var b in brains) if (!b.Dead && !b.Wave && b.State == "combat") return true; return false; }

        /// <summary>The old alertGroup: the group's soldiers go into combat knowing where the player is.</summary>
        public void Alert(int group)
        {
            foreach (var b in brains)
            {
                var so = b.Tag as Soldier; if (b.Dead || so == null || so.group != group) continue;
                b.LastX = ap.X; b.LastY = ap.Y; b.LastZ = ap.Z; b.LastSeenT = Time - 2; b.EnterCombat(this, false);
                b.Squad.Report(this, ap.X, ap.Y, ap.Z, false);
            }
        }

        public bool Engaged(int group) => squads.TryGetValue("g" + group, out var s) && s.Engaged;

        static readonly Dictionary<Soldier, Transform> muzzles = new Dictionary<Soldier, Transform>();
        static Transform Muzzle(Soldier so)
        {
            if (muzzles.TryGetValue(so, out var t) && t != null) return t;
            foreach (var c in so.GetComponentsInChildren<Transform>()) if (c.name == "Muzzle") { muzzles[so] = c; return c; }
            muzzles[so] = null; return null;
        }

        void OnBlast(Grenade g)
        {
            Noise(g.X, g.Y, g.Z, g.Smoke ? 20 : 120 + BQ.Core.Player.Grenades.Radius * 4, g.Smoke ? "impact" : "explosion", g.ByPlayer ? "player" : "enemy");
            if (g.Smoke || W == null) return;
            foreach (var b in brains)
            {
                if (b.Dead) continue;
                double dx = b.X - g.X, dy = b.Y + 1 - g.Y, dz = b.Z - g.Z, d = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (d >= BQ.Core.Player.Grenades.Radius) { if (d < 14) b.Suppress(this, .6, g.X, g.Z); continue; }
                bool covered = W.Bullet(g.X, g.Y, g.Z, dx / d, dy / d, dz / d, Math.Max(0, d - .4), out _);
                var so = b.Tag as Soldier;
                if (so != null) so.Damage(BQ.Core.Player.Grenades.Damage(d, false, g.ByPlayer, covered), MapRuntime.ToUnity(g.X, g.Y, g.Z), null, true);
            }
        }

        // ---------------------------------------------------------------- the frame

        void Update()
        {
            float dt = Mathf.Min(UnityEngine.Time.deltaTime, .05f);
            if (dt <= 0) return;
            time += dt;
            if (sounds.Count > 0 && time - sounds[0].T > 2) sounds.RemoveAt(0);   // x.sounds: one old noise forgotten per frame after 2 s
            if (player != null)
            {
                var m = player.Motor;
                ap.X = m.X; ap.Y = m.Y; ap.Z = m.Z; ap.HeadX = m.HeadX; ap.HeadY = m.HeadY; ap.HeadZ = m.HeadZ;
                ap.Vx = m.Vx; ap.Vz = m.Vz; ap.EyeH = m.EyeH; ap.Crouch = m.Crouch; ap.Prone = m.Prone; ap.Sprinting = m.Sprinting;
                ap.LeanT = m.LeanT; ap.Dead = m.Dead || !player.Spawned; ap.Hidden = false;
                grenades.Clear();
                foreach (var g in player.Nades.Live) grenades.Add(new AiGrenade { X = g.X, Z = g.Z, Fuse = g.Fuse, Smoke = g.Smoke, Owner = g.Owner ?? player });
            }
            if (aiEnabled)
            {
                // the old per-frame budgets (desktop 4 paths / 3 cover searches / 7000 A* nodes; phones 2 / 2 / 3500)
                bool phone = Application.isMobilePlatform;
                PathBudget = phone ? 2 : 4; CoverBudget = phone ? 2 : 3; Nav?.Budget(phone ? 3500 : 7000);
                FireTokens.Update(this, dt);
                foreach (var s in squads.Values) s.Update(this, dt);
                foreach (var b in brains) if (!(b.Tag is Soldier so) || so.isActiveAndEnabled) b.Update(this, dt);
            }
            foreach (var so in Soldier.All) so.Sync(dt);
            for (int i = tracers.Count - 1; i >= 0; i--)
            {
                var (lr, t) = tracers[i]; t -= dt;
                if (t <= 0) { lr.enabled = false; tracers.RemoveAt(i); pool.Push(lr); } else tracers[i] = (lr, t);
            }
        }

        readonly Stack<LineRenderer> pool = new Stack<LineRenderer>();
        public void Tracer(Vector3 a, Vector3 b)
        {
            LineRenderer lr;
            if (pool.Count > 0) lr = pool.Pop();
            else
            {
                var go = new GameObject("Tracer"); go.transform.SetParent(transform, false);
                lr = go.AddComponent<LineRenderer>(); lr.sharedMaterial = tracerMat; lr.positionCount = 2;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
                lr.widthMultiplier = .025f; lr.numCapVertices = 0;
            }
            // a short streak, not the whole line: 6 m of it, starting a little out of the muzzle
            var d = b - a; float len = d.magnitude; if (len < .01f) return;
            var n = d / len; float s0 = Mathf.Min(len, 1.5f + (float)rng.NextDouble() * Mathf.Max(0, len - 8f));
            lr.SetPosition(0, a + n * s0); lr.SetPosition(1, a + n * Mathf.Min(len, s0 + 6f));
            lr.enabled = true; tracers.Add((lr, .05f));
        }
    }
}
