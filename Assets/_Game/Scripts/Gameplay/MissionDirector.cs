// T6.1 — runs the map's main mission (BQ.Core.Mission.MissionRunner) in the scene: the imported soldiers wait switched
// off until their group spawns (stage start or the player within 110 m), reserves and defend waves are cloned from them,
// the player comes back at the stage checkpoint 3 s after dying, raise stages take [F] / the touch button near the flag.
// The HUD here is a plain stand-in (banner, objective, hints, toasts) until the real HUD (T6.7).
using System.Collections.Generic;
using System.Linq;
using BQ.Core.Mission;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BQ.Gameplay
{
    public sealed class MissionDirector : MonoBehaviour, MissionRunner.IHost
    {
        public string missionId = "main";
        public MissionRunner Runner { get; private set; }
        PlayerController pc; EnemyDirector dir; MapRuntime map;
        readonly Dictionary<JObject, Soldier> soldierOf = new Dictionary<JObject, Soldier>();
        readonly List<Soldier> waveSoldiers = new List<Soldier>();
        readonly HashSet<Soldier> counted = new HashSet<Soldier>();
        Soldier template;
        readonly System.Random rng = new System.Random(11);
        float deadT; double time;
        [System.NonSerialized] public bool RespawnRequested;
        /// <summary>How long the player has been dead (s); 0 while alive. The death screen reads it.</summary>
        public float DeadTime => deadT;
        /// <summary>"Son nöqtədən davam et" — free, at the stage's checkpoint.</summary>
        public void Respawn() { RespawnRequested = true; }
        /// <summary>The mission's clock (s).</summary>
        public double Elapsed => time;
        public string Difficulty => (string)Runner?.Map["diff"] ?? "normal";
        string banner, bannerSub, hint, toast; float bannerT, hintT, toastT;
        public int Score, Kills, Heads;
        readonly List<(string text, float t)> feed = new List<(string, float)>();

        /// <summary>The old onEnemyKilled: +100, a head shot +150, by grenade, the sniper / machine-gunner named; the kill feed.</summary>
        /// <summary>The kill streak (5 drone recon, 10 air strike, 15 artillery) and the player's deaths in this mission.</summary>
        public readonly KillStreak Streak = new KillStreak();
        public int Deaths { get; private set; }
        Soldier lastKill; double lastKillT = -99; bool wasDead;

        void OnKill(Soldier so, bool head, bool blast)
        {
            lastKill = so; lastKillT = time;
            switch (Streak.OnKill(Deaths))
            {
                case "uav": Toast("PUA kəşfiyyatı", "5 seriya · düşmənlər işarələndi"); Say("PUA havadadır, düşmənləri işarələyirik.", 4); break;
                case "air": DroneStrike.AirLeft++; Toast("Hava zərbəsi hazırdır", "10 seriya · K / HAVA"); Say("Su-25 yoldadır. Hədəfi göstər — nişanı yerə tut və K bas.", 4); if (pc.sound != null) pc.sound.Oe("stage"); break;
                case "arty": DroneStrike.ArtyLeft++; Toast("Artilleriya dəstəyi", "15 seriya · N"); if (pc.sound != null) pc.sound.Oe("stage"); break;
            }
            Kills++; int i = 100; string t = "Düşmən zərərsizləşdirildi";
            if (blast) t = "Qumbara ilə";
            else if (head) { Heads++; i += 50; t = "Başdan dəqiq atış"; }
            if (so.role == "sniper") t = "Snayper zərərsizləşdirildi";
            if (so.mg) t = "Pulemyotçu zərərsizləşdirildi";
            Score += i; feed.Add(($"{t}  +{i}", 3.5f)); if (feed.Count > 4) feed.RemoveAt(0);
        }

        // what the HUD (Hud.cs) reads: the banner / hint / toast while they last, the kill feed, the stage's remaining enemies
        public string BannerText => bannerT > 0 ? banner : null;
        public string BannerSubText => bannerT > 0 ? bannerSub : null;
        public string HintText => hintT > 0 ? hint : null;
        public string ToastText => toastT > 0 ? toast : null;
        public IReadOnlyList<(string text, float t)> Feed => feed;
        public MapRuntime Map => map;
        /// <summary>Enemies left in the current clear stage (its group alive + its reserve); −1 when the stage is not one.</summary>
        public int StageRemaining()
        {
            if (Runner == null || Runner.Victory) return -1;
            var r = Runner.Stage; string type = (string)r["type"] ?? "clear"; int g = (int?)r["group"] ?? 0;
            return g == 0 || type != "clear" ? -1 : AliveIn(g) + Runner.ReserveOf(g);
        }
        /// <summary>A real HUD is on screen: the plain stand-in below stays quiet.</summary>
        [System.NonSerialized] public bool hasHud;

        /// <summary>For the mission's helpers (MineLayer …): score, the HUD's hint line and toast.</summary>
        public void AddScore(int n) { Score += n; }
        /// <summary>The headquarters line (the old hud.hint): a long one arriving within 4 s of the last waits its turn (two at most, no
        /// repeats); HintSeq counts the lines shown (the HUD types each new one out with a burst of radio static).</summary>
        public void Say(string text, float secs)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (text == hint && hintT > 0) { hintT = Mathf.Max(hintT, secs); return; }
            if (hintT > 0 && secs >= 3.5f && time - hintAt < 4 && text != hint) { hq.RemoveAll(q => q.text == text); hq.Add((text, secs)); if (hq.Count > 2) hq.RemoveAt(0); return; }
            hint = text; hintT = secs; hintAt = time; HintSeq++; hintStatus = false;
        }
        /// <summary>A live status line (the drone's readout): replaces the line at once, no queue, no static, no typing.</summary>
        public void Status(string text, float secs) { hint = text; hintT = secs; hintStatus = true; }
        public bool HintIsStatus => hintStatus;
        bool hintStatus;
        readonly List<(string text, float secs)> hq = new List<(string, float)>(); double hintAt = -99;
        public int HintSeq { get; private set; }
        public void Toast(string a, string b) { toast = $"{a}  {b}"; toastT = 2.5f; }

        // the shared "[F] hold" prompt of the mission's helpers (mines, explosives): the last caller's text and progress, for the HUD
        string promptText; float promptProgress; int promptFrame = -9;
        public void SetPrompt(string text, float progress) { promptText = text; promptProgress = progress; promptFrame = UnityEngine.Time.frameCount; }
        public string PromptText => UnityEngine.Time.frameCount - promptFrame <= 1 ? promptText : null;
        public float PromptProgress => promptProgress;
        /// <summary>The failed stage's text (null while playing).</summary>
        public string FailText => Runner != null && Runner.IsFailed ? Runner.FailText : null;
        /// <summary>"Yenidən cəhd et": the failed stage from its start, the player at the checkpoint with full health.</summary>
        public void Retry()
        {
            if (Runner == null || !Runner.IsFailed) return;
            foreach (var ws in waveSoldiers)   // an endless run starts over: no wave soldier is left (silently dead, switched off — the AI keeps its list)
                if (ws != null && !ws.Dead) { if (ws.Brain != null && dir != null) ws.Brain.Damage(dir, 1e9, null, null, false, true); ws.gameObject.SetActive(false); }
            waveSoldiers.Clear();
            Runner.RetryStage(this);
            pc.Spawn(MapRuntime.ToUnity(Runner.CheckX, 0, Runner.CheckZ), (float)(-Runner.CheckYaw * Mathf.Rad2Deg));
            deadT = 0; bannerT = 0; hq.Clear(); hintT = 0; Say("Yenidən cəhd — son nəzarət nöqtəsi", 3);
        }

        public double Time => time;
        public double PlayerX => pc != null ? pc.Motor.X : 0;
        public double PlayerZ => pc != null ? pc.Motor.Z : 0;
        public double Rand() => rng.NextDouble();

        /// <summary>Before anything starts: the mission's soldiers matched to its unit list (group and spot) and switched off.</summary>
        void Awake()
        {
            map = GetComponent<MapRuntime>() ?? FindAnyObjectByType<MapRuntime>();
            // the mission the menu chose (GameFlow.MissionId; the variants "main@night" still run the base layout): its soldiers' group on, main's off
            string want = GameFlow.MissionId; if (!string.IsNullOrEmpty(want)) missionId = want;
            string layout = missionId.Split('@')[0];   // the variants (main@night, main@sniper) share their base mission's markers and soldiers
            if (layout != "main")
            {
                var ms = transform.Find("Missions"); var mm = ms != null ? ms.Find("Mission_main") : null; var cur = ms != null ? ms.Find("Mission_" + layout) : null;
                if (cur != null) { if (mm != null) mm.gameObject.SetActive(false); cur.gameObject.SetActive(true); }
            }
            var mi = map != null && map.info != null ? map.info.Mission(missionId) : null;
            if (mi == null || mi.json == null) { enabled = false; return; }
            Runner = new MissionRunner(JObject.Parse(mi.json.text)); if (map.info != null) Runner.MapName = map.info.nameAz.Replace("i", "İ").ToUpperInvariant();
            // the mission's own time of day and rain (the scene is baked with the main mission's)
            var baked = map.info.Mission("main"); var tt = Profile.Tables;
            if (baked != null && (mi.tod != baked.tod || System.Math.Abs(mi.rain - baked.rain) > .01f) && tt != null && mi.tod >= 0 && mi.tod < tt.tod.Count)
                BQ.World.TodLook.Apply(mi.tod != baked.tod ? tt.tod[mi.tod] : null, mi.tod, mi.rain);
            var root = transform.Find("Missions/Mission_" + layout);
            var all = root != null ? root.GetComponentsInChildren<Soldier>(true).ToList() : new List<Soldier>();
            var used = new HashSet<Soldier>();
            foreach (var u in Runner.Units)
                foreach (var o in u.List)
                {
                    var at = MapRuntime.ToUnity((double)o["x"], 0, (double)o["z"]);
                    Soldier best = null; float bd = 2.5f;
                    foreach (var so in all) { if (used.Contains(so)) continue; var d = new Vector2(so.transform.position.x - at.x, so.transform.position.z - at.z).magnitude; if (d < bd) { bd = d; best = so; } }
                    if (best != null) { soldierOf[o] = best; used.Add(best); best.gameObject.SetActive(false); }
                }
            template = all.FirstOrDefault(s => !s.isStatic && (s.windows == null || s.windows.Length == 0) && float.IsNaN(s.fixedY));
            // a mission with no soldiers of its own (the endless one) takes the template from any mission's group (inactive too)
            if (template == null) template = FindObjectsByType<Soldier>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(s => !s.isStatic && (s.windows == null || s.windows.Length == 0) && float.IsNaN(s.fixedY));
            // C2: the squad's size makes the groups bigger (__more) and the waves (Runner.Diff)
            Runner.Diff = Context(missionId, map, Runner.Map);
            if (template != null && map.World != null)
                foreach (var o in Runner.More(rng.NextDouble, (x, z) => !map.World.Water(x, z) && (map.Nav == null || map.Nav.Free(x, z))))
                {
                    var g = Instantiate(template.gameObject, transform); g.name = "More_" + (int)o["group"];
                    double y = map.World.Ground((double)o["x"], (double)o["z"]);
                    g.transform.SetPositionAndRotation(MapRuntime.ToUnity((double)o["x"], y, (double)o["z"]), Quaternion.Euler(0, (float)(-((double?)o["yaw"] ?? 0) * Mathf.Rad2Deg), 0));
                    var so = g.GetComponent<Soldier>(); so.Brain = null; so.group = (int)o["group"]; so.patrol = null; so.windows = null; so.isStatic = false; so.mg = false; so.role = "rifle"; so.fixedY = float.NaN; so.wave = false;
                    g.SetActive(false); soldierOf[o] = so; moreN++;
                }
        }

        int moreN;

        /// <summary>The difficulty context of this mission (the old Ss() / __sqF inputs): normal, the map's order, the variant, the squad the
        /// brief chose (one on the sniper variant), a new player's ease by the maps finished, the vehicle maps.</summary>
        public static BQ.Core.DifficultyContext Context(string missionId, MapRuntime map, JObject def)
        {
            string id = map != null && map.info != null ? map.info.id : null;
            string variant = missionId != null && missionId.EndsWith("@night") ? "night" : missionId != null && missionId.EndsWith("@sniper") ? "sniper" : "std";
            bool T(string k) { var v = def?[k]; return v != null && v.Type != JTokenType.Null && !(v.Type == JTokenType.Boolean && !(bool)v); }
            return new BQ.Core.DifficultyContext
            {
                DiffKey = "normal", MapId = id, MapOrder = map != null && map.info != null ? map.info.order : 0, Variant = variant,
                SquadSize = SquadLayer.ForceSize >= 0 ? SquadLayer.ForceSize : variant == "sniper" ? 1 : GameFlow.SquadN(id),
                NewPlayerLevel = BQ.Core.Difficulty.NewPlayerLevelFor(Profile.MapsDone, false), Heli = T("heli"), Tank = T("tank"), Uav = T("uav")
            };
        }

        void Start()
        {
            pc = FindAnyObjectByType<PlayerController>();
            if (Runner == null || pc == null) { enabled = false; return; }
            dir = pc.GetComponent<EnemyDirector>() ?? pc.gameObject.AddComponent<EnemyDirector>();
            dir.player = pc;
            Runner.Banner += (a, b) => { banner = a; bannerSub = b; bannerT = 4f; };
            Runner.Hint += (a, s) => Say(a, (float)s);
            Runner.Toast += (a, b) => { toast = $"{a}  {b}"; toastT = 2.5f; };
            Runner.StageDone += _ => { if (pc.sound != null) pc.sound.Oe("stage"); };
            Runner.Won += () =>
            {
                // the final kill: the last stage cleared by a kill just now → the slow circle around him
                if (lastKill != null && time - lastKillT < 1.5 && hasHud && !pc.useSimulated) KillCam.Play(lastKill.transform.position, pc.transform.position);
            };
            Runner.Won += () => { var v = Runner.Map["victory"] as JObject; banner = (string)v?["title"] ?? "QƏLƏBƏ"; bannerSub = (string)v?["text"] ?? ""; bannerT = 30f; };
            pc.Notice += a => Say(a, 2f);
            dir.Killed += b => { if (b.Tag is Soldier so && !counted.Contains(so) && !so.LastBySquad) { counted.Add(so); OnKill(so, so.LastPart == "head", so.LastBlast); } };
            Runner.StageDone += _ => Score += 500;
            Runner.Scored += p => AddScore(p);
            Runner.EndlessCleared += n =>   // the resupply crate (old eCrate): ammo, a medkit, a grenade
            {
                for (int i = 0; i < pc.Gun.Ammo.Length; i++) pc.Gun.Ammo[i].Reserve = System.Math.Min(pc.Gun.Guns[i].ReserveMax, pc.Gun.Ammo[i].Reserve + pc.Gun.Guns[i].MagSize * 3);
                pc.medkits = System.Math.Min(3, pc.medkits + 1); pc.Nades.Frags = System.Math.Min(3, pc.Nades.Frags + 1);
                int best = PlayerPrefs.GetInt("bq.endless." + map.info.id, 0); if (n > best) PlayerPrefs.SetInt("bq.endless." + map.info.id, n);
                Toast("Təchizat yeniləndi", "güllə · aptek · qumbara");
            };
            Runner.Start(this);
            if (Runner.Map["lend"]?["rifle"]?["muzzle"] != null && (string)Runner.Map["lend"]["rifle"]["muzzle"] == "supp") { var rg = pc.Gun.Guns[0]; rg.Suppressed = true; rg.Noise = 24; }   // the night loadout: a suppressed rifle (old noise 24)
            // B1: the map's rockets (the old def "rpg": one in the tube, the rest in reserve) and the sniper variant's SVD (the old "SVD ilə")
            var defj = map.info != null && map.info.defJson != null ? JObject.Parse(map.info.defJson.text) : null;
            int rpg = (int?)defj?["rpg"] ?? 0; var ra = pc.Gun.Ammo[2]; ra.Mag = rpg > 0 ? 1 : 0; ra.Reserve = System.Math.Max(0, System.Math.Min(rpg - 1, pc.Gun.Guns[2].ReserveMax));
            if (missionId.EndsWith("@sniper") && Arsenal.Get("svd") is BQ.Core.Player.GunDef svd && pc.Gun.AddPrimary(svd))
            { pc.Gun.PoolOf("762").Reserve = 60; while (pc.Gun.Gun.Name != svd.Name && pc.Gun.CyclePrimary(pc.Motor)) pc.Gun.SwitchT = 0; pc.Gun.SwitchT = 0; }
            if (missionId != "main") pc.Spawn(MapRuntime.ToUnity(Runner.CheckX, 0, Runner.CheckZ), (float)(-Runner.CheckYaw * Mathf.Rad2Deg));   // the side mission's own start
            gameObject.AddComponent<MineLayer>().Init(this, pc);     // the minefield stages (mines, signs, defusing)
            gameObject.AddComponent<StealthLayer>().Init(this, pc); gameObject.AddComponent<WoundedLayer>().Init(this); gameObject.AddComponent<AllyLayer>().Init(this, pc); gameObject.AddComponent<CrateLayer>().Init(this, pc); gameObject.AddComponent<DroneStrike>().Init(this, pc); gameObject.AddComponent<TargetLayer>().Init(this, pc); gameObject.AddComponent<SquadLayer>().Init(this, pc, dir); gameObject.AddComponent<ConvoyLayer>().Init(this, pc, dir);   // the destroy stages (the vehicles, the explosives)
            Debug.Log($"[BQ-MIS] {map.info.id}/{missionId}: {Runner.Total} mərhələ, {Runner.Units.Count} qrup, {soldierOf.Count} əsgər yerində (dəstəyə görə əlavə {moreN}, F {BQ.Core.Difficulty.SquadFactor(Runner.Diff ?? default):0.00}), şablon: {(template != null ? template.name : "YOXDUR")}, səhnədə əsgər: {FindObjectsByType<Soldier>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}");
        }

        // ---------------------------------------------------------------- IHost

        public void Spawn(MissionRunner.Unit u, IList<JObject> soldiers, bool reinforce, double atX, double atZ)
        {
            int i = 0;
            foreach (var o in soldiers)
            {
                if (!soldierOf.TryGetValue(o, out var so) || so == null) continue;
                if (reinforce)   // reserves come in from the group's edge (old reinfPoint: away from the player), not their posts
                {
                    double ang = System.Math.Atan2(atZ - PlayerZ, atX - PlayerX) + (i++ - 1) * .4, r = 12;
                    double x = atX + System.Math.Cos(ang) * r, z = atZ + System.Math.Sin(ang) * r;
                    so.transform.position = MapRuntime.ToUnity(x, map.World != null ? map.World.Ground(x, z) : so.transform.position.y, z);
                    so.patrol = null; so.windows = null;
                }
                so.gameObject.SetActive(true);
                if (dir != null) dir.Add(so);
            }
        }

        public void SpawnWave(int group, double x, double z)
        {
            if (template == null) return;
            var g = Instantiate(template.gameObject, transform);   // (the director's own, always active: the template may sit under a mission group that is switched off)
            g.name = "Wave_" + group;
            double y = map.World != null ? map.World.Ground(x, z) : 0;
            g.transform.SetPositionAndRotation(MapRuntime.ToUnity(x, y, z), Quaternion.Euler(0, 180, 0));
            var so = g.GetComponent<Soldier>(); so.Brain = null; so.wave = true; so.group = group; so.patrol = null; so.isStatic = false;
            g.SetActive(true);
            if (dir != null) dir.Add(so);
            waveSoldiers.Add(so);
        }

        public int AliveIn(int group) => Soldier.All.Count(s => s.group == group && !s.Dead && !s.wave);
        public int AliveWave() => waveSoldiers.Count(s => s != null && !s.Dead);
        /// <summary>The old setupEndless ring: 24 angles, at 60 / 70 / 52 / 82 / 44 m the first spot inside the map, dry and open; the ones the zone cannot see first, 0.8 rad apart.</summary>
        public double[][] EndlessFrom(double zx, double zz)
        {
            var w = map != null ? map.World : null; if (w == null) return null;
            double ey = w.Ground(zx, zz) + 1.6; var cand = new List<(double x, double z, double a, bool hid)>();
            for (int h = 0; h < 24; h++)
            {
                double a = h / 24.0 * System.Math.PI * 2;
                foreach (double u in new[] { 60, 70, 52, 82, 44 })
                {
                    double x = zx + System.Math.Cos(a) * u, z = zz + System.Math.Sin(a) * u;
                    if (x < w.MinX + 6 || x > w.MaxX - 6 || z < w.MinZ + 6 || z > w.MaxZ - 6 || w.Water(x, z)) continue;
                    double dx = x - zx, dy = w.Ground(x, z) + 1.5 - ey, dz = z - zz, d = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    cand.Add((x, z, a, w.Bullet(zx, ey, zz, dx / d, dy / d, dz / d, d, out _))); break;
                }
            }
            var ord = cand.OrderByDescending(c => c.hid ? 1 : 0).ToList(); var pick = new List<(double x, double z, double a, bool hid)>();
            foreach (var c in ord) { if (pick.All(q => System.Math.Abs(System.Math.IEEERemainder(q.a - c.a, System.Math.PI * 2)) > .8)) pick.Add(c); }
            return pick.Take(6).Select(c => new[] { c.x, c.z }).ToArray();
        }
        public void SpawnEndless(double x, double z, double zx, double zz, string role)
        {
            SpawnWave(77, x, z);
            var so = waveSoldiers[waveSoldiers.Count - 1]; if (so == null) return;
            if (role == "mg") { so.mg = true; so.role = "mg"; } else if (role == "sniper") so.role = "sniper";
            so.transform.rotation = Quaternion.Euler(0, Mathf.Atan2((float)(zx - x), (float)-(zz - z)) * Mathf.Rad2Deg, 0);
        }
        public IList<double[]> EnemiesOf(IList<int> groups)
        {
            var l = new List<double[]>();
            foreach (var so in Soldier.All)
            {
                if (so == null || so.Dead || !so.gameObject.activeInHierarchy || !groups.Contains(so.group)) continue;
                MapRuntime.ToOld(so.transform.position, out double x, out _, out double z);
                l.Add(new[] { x, z, so.mg || so.role == "mg" ? 1 : so.role == "sniper" ? 2 : 0 });
            }
            return l;
        }
        public double EnemyDmg => dir != null && dir.Stats != null ? dir.Stats.Dmg : 9;
        /// <summary>A soldier of a group the recon stage marked (the binocular look), while the marks last.</summary>
        public bool IsRevealed(Soldier so)
        {
            if (Runner == null || so == null || so.Dead || !so.gameObject.activeInHierarchy) return false;
            if (Runner.RevealT > 0 && Runner.RevealGroups.Contains(so.group)) return true;
            return Streak.UavT > 0 && pc != null && (so.transform.position - pc.transform.position).sqrMagnitude < (float)(KillStreak.UavRange * KillStreak.UavRange);   // the streak's drone
        }
        public bool Detected => dir != null && dir.AnyCombat();
        public void AlertGroup(int group) { if (group == 0) return; Runner.SpawnGroup(this, group); if (dir != null) dir.Alert(group); }
        public bool Engaged(int group) => dir != null && dir.Engaged(group);
        public bool Interact => (Keyboard.current != null && Keyboard.current.fKey.isPressed) || (pc != null && pc.useSimulated) || Application.isMobilePlatform;

        // ---------------------------------------------------------------- the frame

        void Update()
        {
            if (Runner == null) return;
            float dt = Mathf.Min(UnityEngine.Time.deltaTime, .05f); time += dt;
            Runner.Update(this, dt);
            // raise: [F] / touch within 3 m of the stage's flag
            if (Runner.Phase == "raise" && Runner.Stage["flag"] is JObject fl)
            {
                double dx = PlayerX - (double)fl["x"], dz = PlayerZ - (double)fl["z"];
                bool near = dx * dx + dz * dz < 9;
                bool press = (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) || (pc.useSimulated && near) || (Application.isMobilePlatform && near);
                if (near && press) Runner.FlagRaised(this);
            }
            // death: back at the checkpoint after 3 s (old onPlayerRespawn)
            if (pc.Motor.Dead && (string)Runner.Stage["type"] == "endless" && !Runner.IsFailed)
            {
                int best = PlayerPrefs.GetInt("bq.endless." + map.info.id, 0); int w = Runner.EndlessWave - 1; if (w < 0) w = 0; if (w > best) PlayerPrefs.SetInt("bq.endless." + map.info.id, w);
                Runner.EndRun($"Dalğa {Runner.EndlessWave}-də yıxıldın · {w} dalğa dəf edildi" + (w > 0 && w >= best ? " · YENİ REKORD" : best > 0 ? $" · rekord: {best}" : ""));
            }
            if (pc.Motor.Dead && !Runner.IsFailed)
            {
                deadT += dt;
                // with the HUD the player chooses ("Son nöqtədən davam et": Respawn()); without one (tests, bots) it is automatic as before
                if (RespawnRequested || deadT > (hasHud && !pc.useSimulated ? 30f : 3f)) { RespawnRequested = false; deadT = 0; pc.Spawn(MapRuntime.ToUnity(Runner.CheckX, 0, Runner.CheckZ), (float)(-Runner.CheckYaw * Mathf.Rad2Deg)); hq.Clear(); hintT = 0; Say("Yenidən başla — son nəzarət nöqtəsi", 3); }
            }
            Streak.Update(dt);
            if (pc.Motor.Dead && !wasDead) Deaths++;
            wasDead = pc.Motor.Dead;
            bannerT -= dt; hintT -= dt; toastT -= dt;
            if (hintT <= 0 && hq.Count > 0) { var q = hq[0]; hq.RemoveAt(0); hint = q.text; hintT = q.secs; hintAt = time; HintSeq++; }
            for (int i = feed.Count - 1; i >= 0; i--) { var f = feed[i]; f.t -= dt; if (f.t <= 0) feed.RemoveAt(i); else feed[i] = f; }
        }

        GUIStyle big, small, mid;
        void OnGUI()
        {
            if (Runner == null || hasHud) return;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * .045f), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                mid = new GUIStyle(big) { fontSize = Mathf.RoundToInt(Screen.height * .028f), fontStyle = FontStyle.Normal };
                small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * .024f), alignment = TextAnchor.UpperLeft, wordWrap = true };
            }
            float w = Screen.width, h = Screen.height;
            GUI.Label(new Rect(w * .02f, h * .02f, w * .45f, h * .1f), $"<b>{Runner.StageIdx + 1}/{Runner.Total}</b>  {Runner.Objective}", small);
            if (bannerT > 0) { GUI.Label(new Rect(0, h * .2f, w, h * .07f), banner, big); GUI.Label(new Rect(0, h * .27f, w, h * .05f), bannerSub, mid); }
            if (hintT > 0) GUI.Label(new Rect(w * .2f, h * .78f, w * .6f, h * .1f), hint, mid);
            if (toastT > 0) GUI.Label(new Rect(0, h * .34f, w, h * .05f), toast, mid);
            for (int i = 0; i < feed.Count; i++) GUI.Label(new Rect(w * .62f, h * (.03f + i * .04f), w * .36f, h * .04f), feed[i].text, small);
            if (pc != null)
                GUI.Label(new Rect(w * .02f, h * .9f, w * .6f, h * .08f),
                    $"Can {System.Math.Ceiling(pc.Motor.Health):0}   ·   {pc.Gun.Am.Mag} / {pc.Gun.Am.Reserve}   ·   Qumbara {pc.Nades.Frags}   ·   Aptek {pc.medkits}   ·   Xal {Score}", small);
        }
    }
}
