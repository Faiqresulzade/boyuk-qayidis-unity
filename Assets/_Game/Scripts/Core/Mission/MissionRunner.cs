// T6.1 — the old mission loop (class with buildUnits / pacing / spawnUnit / beginStage / completeStage / update), engine-free:
// stage by stage, the stage's group spawned when it begins, other groups when the player comes within 110 m + their radius,
// big groups (> 6) keep a reserve that reinforces (all of them down, or the engaged squad down to 2 with 8 s between), the
// checkpoint moving with each stage, victory after the last. Stage kinds now: clear (default), raise (clear, then raise the
// flag), reach, defend (waves from waveFrom), hold (clear, then hold the zone while counter-attacks come), destroy without
// vehicles (= clear), recon (hold [F] at the spot; the reveal groups spawn — not yet marked on screen). Not yet: escort,
// overwatch, stealth, rescue, minefield, endless, depots, timers, landmarks.
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BQ.Core.Mission
{
    public sealed class MissionRunner
    {
        public sealed class Unit
        {
            public int Group; public List<JObject> List = new List<JObject>(); public bool Spawned; public List<JObject> Reserve = new List<JObject>();
            public double WaveCd, Cx, Cz, R; public int Total;
            /// <summary>A group an escort / overwatch stage names: it comes in by the convoy / squad (the old anchorOnly: the player counts 50 m farther).</summary>
            public bool AnchorOnly;
        }

        public interface IHost
        {
            double Time { get; }
            double PlayerX { get; } double PlayerZ { get; }
            /// <summary>Bring these soldiers of the mission's unit list into the world (spawnUnit).</summary>
            void Spawn(Unit u, IList<JObject> soldiers, bool reinforce, double atX, double atZ);
            /// <summary>Wave soldiers of a defend stage (new Pl({..., wave: true})) at (x, z).</summary>
            void SpawnWave(int group, double x, double z);
            int AliveIn(int group);           // aliveN
            bool Interact { get; }            // [F] held (touch: the interact button) this frame
            int AliveWave();                  // wave enemies not dead
            bool Engaged(int group);          // its squad is engaged
            double Rand();
            /// <summary>Some live enemy is in combat (the stealth stage's alarm).</summary>
            bool Detected => false;
            /// <summary>The old alertGroup: the group is spawned and goes into combat knowing where the player is.</summary>
            void AlertGroup(int group) { }
            /// <summary>The endless stage's attack points around the zone (the old eFrom: a ring of 24 angles at 60 / 70 / 52 / 82 / 44 m, the first free
            /// spot of each, hidden ones first, 0.8 rad apart, at most 6) as {x, z}; null = the runner's two fallback points.</summary>
            double[][] EndlessFrom(double zx, double zz) => null;
            /// <summary>An endless wave soldier (group 77) at (x, z), facing the zone, with the role ("mg", "sniper" or null).</summary>
            void SpawnEndless(double x, double z, double zx, double zz, string role) => SpawnWave(77, x, z);
            /// <summary>The live enemies of these groups as {x, z, kind} (kind 0 rifle, 1 machine gun, 2 sniper) — the overwatch stage's threats.</summary>
            IList<double[]> EnemiesOf(IList<int> groups) => new List<double[]>();
            /// <summary>The difficulty's enemy damage (the old Ss().dmg; normal 9).</summary>
            double EnemyDmg => 9;
        }

        /// <summary>The map's name for the banner (the host sets it; the old x.map.name), else the map id.</summary>
        public string MapName;

        /// <summary>C2 — the difficulty context (the squad's size, the variant, the vehicle maps): the groups' first wave and the defend /
        /// hold / endless waves grow with __sqF (__wv: n · F · 1.15). Null (the tests' runner): the counts as written.</summary>
        public DifficultyContext? Diff;
        double SqF => Diff.HasValue ? Difficulty.SquadFactor(Diff.Value) : 1;
        int Wv(int n) => Diff.HasValue ? Difficulty.Wave(n, Diff.Value) : n;

        public const double SpawnRange = 110;   // AH

        /// <summary>The stage kinds this runner plays (the menu offers only the missions made of them).</summary>
        public static readonly string[] SupportedTypes = { "clear", "raise", "reach", "defend", "hold", "destroy", "recon", "minefield", "stealth", "rescue", "endless", "overwatch", "escort" };
        public static bool Supports(JObject mission) => ((JArray)mission["stages"] ?? new JArray()).OfType<JObject>().All(st => Array.IndexOf(SupportedTypes, (string)st["type"] ?? "clear") >= 0);

        public readonly JObject Map;
        public readonly List<JObject> Stages;
        public readonly List<Unit> Units = new List<Unit>();
        readonly Dictionary<int, Unit> unitOf = new Dictionary<int, Unit>();
        public int StageIdx; public string Phase = "clear";
        /// <summary>The current stage's mines (a minefield stage), else null. The host feeds it the player each frame (MineField.Update).</summary>
        public MineField Mines { get; private set; }

        // ---- destroy stages (T6.2): the named vehicles, the planted explosives, the stage's clock and its failure
        public readonly Dictionary<string, VehicleTarget> Veh = new Dictionary<string, VehicleTarget>();
        public readonly List<Charge> Charges = new List<Charge>();
        public double? Timer; public bool IsFailed; public string FailText; bool timerWarn;
        public event Action<string> MissionFailed;          // the failure text ("Yenidən cəhd et")
        // ---- stealth stages (T6.2): sneak to the depot, [F] 3.5 s plants the charge, the fuse, the blast, (exfil), done
        public bool Alarm; public double ChargeT; double chargeBeep, holdT;
        /// <summary>The hold prompt this frame (text, 0..1) or null — the host shows it.</summary>
        public string PromptText; public double PromptProgress;
        public event Action<double, double, double> ChargeBeep;   // the depot x, z; the seconds left (the host: the beep)
        public event Action<double, double> DepotBlown;           // the depot x, z (the host: the blast, fire, the player's share)
        public event Action<int> Scored;                          // points (the old stats.score)
        // ---- the endless stage (T6.2): waves for ever from the ring around the zone, a resupply between them, the best wave is the score
        public int EndlessWave; public double EndlessT; int ewQueue, ewSpawnN; double ewSpawnT, ewLone; bool ewCleared, ewMG, ewSn; List<double[]> eFrom = new List<double[]>(); List<int> ewDir = new List<int> { 0 };
        public int EndlessQueue => ewQueue;
        public event Action<int> EndlessCleared;   // wave n beaten (the host: the resupply crate)
        public int AliveWaveHint;   // the host's live wave soldiers (for the objective line)
        string pendingHint; double pendingHintT;
        public double RevealT; public readonly HashSet<int> RevealGroups = new HashSet<int>();   // the recon stage's marked groups, for RevealT more seconds
        /// <summary>The overwatch stage's friendly squad (null otherwise).</summary>
        public AllySquad Squad; bool? allyHold;
        /// <summary>The escort stages' convoy (made at the first, extended by the next ones; null before / without one).</summary>
        public Convoy Convoy;
        public bool Aided;   // the rescue stage's wounded man has had his first aid
        public int Silent;                                        // stealth stages finished without the alarm
        public event Action<VehicleTarget> ChargeBlast;     // an explosive went off on it (the host: effect, sound, the blast's share to the player)

        void BuildVehicles()
        {
            var names = map_("veh"); var recs = map_("vehicles");
            if (names == null || recs == null) return;
            for (int i = 0; i < names.Count && i < recs.Count; i++)
            {
                var o = recs[i] as JObject; if (o == null || o["pos"] == null) continue;
                var v = new VehicleTarget
                {
                    Id = (string)o["id"], Key = (string)names[i], Type = (string)o["type"], Name = (string)o["name"],
                    X = (double)o["pos"]["x"], Y = (double?)o["pos"]["y"] ?? 0, Z = (double)o["pos"]["z"], Yaw = (double?)o["yaw"] ?? 0,
                    MaxHp = (double?)o["maxHp"] ?? 800, Static = (bool?)o["static"] ?? false
                };
                v.Hp = (double?)o["hp"] ?? v.MaxHp;
                VehicleTarget.SizeOf(v.Type, out v.HalfW, out v.HalfD);
                Veh[v.Key] = v;
            }
        }
        JArray map_(string k) => Map[k] as JArray;

        /// <summary>The stage's named vehicles still alive.</summary>
        public int TargetsLeft(JObject stage)
        {
            if (!(stage["targets"] is JArray t)) return 0;
            int n = 0; foreach (var k in t) if (Veh.TryGetValue((string)k, out var v) && !v.Dead) n++;
            return n;
        }
        public IEnumerable<VehicleTarget> Targets(JObject stage)
        {
            if (stage["targets"] is JArray t) foreach (var k in t) if (Veh.TryGetValue((string)k, out var v)) yield return v;
        }

        /// <summary>[F] held long enough beside a static vehicle (Charge.PlantTime within its PlantRange): the explosive is on, 5 s.</summary>
        public bool Plant(VehicleTarget v)
        {
            if (v == null || v.Dead || v.Charged) return false;
            v.Charged = true; Charges.Add(new Charge { V = v });
            Toast?.Invoke("Partlayıcı yerləşdirildi", "5 saniyə — uzaqlaş!");
            return true;
        }

        void UpdateCharges(double t)
        {
            for (int i = Charges.Count - 1; i >= 0; i--)
            {
                var c = Charges[i]; c.T -= t; c.Beep -= t;
                if (c.Beep <= 0) c.Beep = c.T > 2 ? 1 : .35;
                if (c.T <= 0) { Charges.RemoveAt(i); c.V.Damage(Charge.Damage); ChargeBlast?.Invoke(c.V); }
            }
        }

        void Fail(string text) { if (IsFailed) return; IsFailed = true; FailText = text; Phase = "failed"; MissionFailed?.Invoke(text); }

        /// <summary>"Yenidən cəhd et": the failed stage again from its start — the clock, the vehicles' hit points, the explosives.</summary>
        public void RetryStage(IHost h)
        {
            IsFailed = false; FailText = null; Phase = "clear"; Charges.Clear();
            foreach (var v in Targets(Stage)) { v.Hp = v.MaxHp; v.Charged = false; }
            BeginStage(h, true);
        }
        public double CheckX, CheckZ, CheckYaw;
        public int Wave; double waveT, waveClock; bool done;
        public double HoldLeft; int holdWave; double holdWaveT; public bool OutZone; bool outHint;
        double paceT;
        public bool Victory;

        public event Action<string, string> Banner;     // big text, small text
        public event Action<string, double> Hint;       // text, seconds
        public event Action<string, string> Toast;
        public event Action<int> StageBegan;
        public event Action<int> StageDone;
        public event Action Won;

        public JObject Stage => Stages[Math.Min(StageIdx, Stages.Count - 1)];
        public int Total => Stages.Count;

        public MissionRunner(JObject map)
        {
            Map = map;
            Stages = ((JArray)map["stages"] ?? new JArray()).OfType<JObject>().ToList();
            var st = map["start"] as JObject;
            CheckX = (double?)st?["x"] ?? 0; CheckZ = (double?)st?["z"] ?? 0; CheckYaw = (double?)st?["yaw"] ?? 0;
            BuildUnits(); BuildVehicles();
        }

        void BuildUnits()
        {
            foreach (var u in ((JArray)Map["units"] ?? new JArray()).OfType<JObject>())
                foreach (var o in ((JArray)u["list"] ?? new JArray()).OfType<JObject>())
                {
                    if (o["x"] == null || o["x"].Type == JTokenType.Null) continue;
                    int g = (int?)o["group"] ?? (int?)u["group"] ?? 0;
                    if (g != 0)
                    {
                        if (!unitOf.TryGetValue(g, out var s)) { s = new Unit { Group = g }; unitOf[g] = s; Units.Add(s); }
                        s.List.Add(o);
                    }
                    else Units.Add(new Unit { Group = 0, List = { o } });
                }
            foreach (var i in Units)
            {
                double s = 0, r = 0;
                foreach (var o in i.List) { s += (double)o["x"]; r += (double)o["z"]; }
                s /= i.List.Count; r /= i.List.Count;
                double a = 0;
                foreach (var o in i.List) a = Math.Max(a, Math.Sqrt(Math.Pow((double)o["x"] - s, 2) + Math.Pow((double)o["z"] - r, 2)));
                i.Cx = s; i.Cz = r; i.R = a; i.Total = i.List.Count;
            }
            foreach (var st in Stages)   // the old build(): every group a stage names in "groups" waits for the ally (anchorOnly)
                if (st["groups"] is JArray gs) foreach (var g in gs) if (unitOf.TryGetValue((int)g, out var u)) u.AnchorOnly = true;
        }

        static bool Fixed(JObject c) => (c["y"] != null && c["y"].Type != JTokenType.Null) || c["garrison"] != null ||
            (c["static"] != null && c["static"].Type == JTokenType.Boolean && (bool)c["static"]) || (string)c["role"] == "mg" || (string)c["role"] == "sniper";

        /// <summary>spawnUnit(): a group of more than 6 brings its fixed posts and max(2, 5 − posts) others; the rest wait.</summary>
        public void SpawnUnit(IHost h, Unit t)
        {
            if (t.Spawned) return;
            t.Spawned = true;
            IList<JObject> i = t.List; var s = new List<JObject>();
            if (t.Group != 0 && t.List.Count > 6)
            {
                var a = t.List.Where(Fixed).ToList(); var o = t.List.Where(c => !Fixed(c)).ToList();
                int l = Math.Max(2, Js.RoundInt(5 * Math.Min(1.8, SqF)) - a.Count);   // old: max(2, round(5 · min(1.8, __sqF())) − posts)
                i = a.Concat(o.Take(l)).ToList(); s = o.Skip(l).ToList();
            }
            h.Spawn(t, i, false, 0, 0);
            t.Reserve = s; t.WaveCd = 0;
        }

        /// <summary>__more: each group of two or more gets round(n · ((1 + k) · F − 1)) more soldiers (k: easy .4 / normal .65 / hard .9, eased
        /// for a new player), copies of its base riflemen (not on a roof, in a window, static, machine gun or sniper) on a ring 2.5–5.5 m
        /// around one (skipped where ok(x, z) says no: water, a wall). None on the vehicle maps. Returns the new soldiers.</summary>
        public List<JObject> More(Func<double> rand, Func<double, double, bool> ok)
        {
            var added = new List<JObject>();
            if (!Diff.HasValue || Diff.Value.Heli || Diff.Value.Tank || Diff.Value.Uav) return added;
            foreach (var u in Units)
            {
                if (u.Group == 0 || u.List.Count < 2) continue;
                var bs = u.List.Where(o => !Fixed(o) && o["fixedY"] == null).ToList(); if (bs.Count == 0) continue;
                int n = Difficulty.ExtraSoldiers(u.List.Count, Diff.Value);
                for (int j = 0; j < n; j++)
                {
                    var o = bs[j % bs.Count]; double a = rand() * Math.PI * 2, r = 2.5 + rand() * 3;
                    double px = (double)o["x"] + Math.Cos(a) * r, pz = (double)o["z"] + Math.Sin(a) * r;
                    if (!ok(px, pz)) continue;
                    var c = (JObject)o.DeepClone(); c["x"] = px; c["z"] = pz; c.Remove("patrol"); c.Remove("role"); c["more"] = true;
                    u.List.Add(c); added.Add(c);
                }
                u.Total = u.List.Count;
            }
            return added;
        }

        /// <summary>The convoy's / overwatch squad's head during its stage (the old x.allyTarget.anchor), else null.</summary>
        double[] AllyAnchor()
        {
            string ty = (string)Stage["type"];
            if (ty == "escort" && Convoy != null) return new[] { Convoy.Anchor.X, Convoy.Anchor.Z };
            if (ty == "overwatch" && Squad != null) return new[] { Squad.Anchor.X, Squad.Anchor.Z };
            return null;
        }

        public void SpawnGroup(IHost h, int g) { if (unitOf.TryGetValue(g, out var u)) SpawnUnit(h, u); }
        public int ReserveOf(int g) => unitOf.TryGetValue(g, out var e) ? (e.Spawned ? e.Reserve.Count : e.List.Count) : 0;

        /// <summary>pacing(): every .5 s — spawn groups the player nears; feed reserves to groups that are down.</summary>
        void Pacing(IHost h, double t)
        {
            paceT -= t; if (paceT > 0) return; paceT = .5;
            foreach (var s in Units)
            {
                if (!s.Spawned)
                {
                    double l = Math.Sqrt(Math.Pow(h.PlayerX - s.Cx, 2) + Math.Pow(h.PlayerZ - s.Cz, 2)) + (s.AnchorOnly ? 50 : 0);
                    var an = AllyAnchor(); double o = an != null ? Math.Sqrt(Math.Pow(an[0] - s.Cx, 2) + Math.Pow(an[1] - s.Cz, 2)) : 1e9;
                    if (Math.Min(o, l) < SpawnRange + s.R) SpawnUnit(h, s);
                    continue;
                }
                if (s.Reserve.Count == 0) continue;
                s.WaveCd -= .5;
                int r = s.Group != 0 ? h.AliveIn(s.Group) : 0;
                if (r == 0 || (h.Engaged(s.Group) && r <= 2 && s.WaveCd <= 0))
                {
                    int n = Math.Min(s.Reserve.Count, 3);
                    var take = s.Reserve.Take(n).ToList(); s.Reserve.RemoveRange(0, n);
                    h.Spawn(s, take, true, s.Cx, s.Cz);
                    s.WaveCd = 8;
                }
            }
        }

        public void Start(IHost h)
        {
            StageIdx = 0; Phase = "clear";
            BeginStage(h, true);
            Banner?.Invoke($"{MapName ?? (string)Map["mapId"] ?? ""} · MƏRHƏLƏ 1 / {Total}", (string)Stage["title"]);
        }

        void BeginStage(IHost h, bool first)
        {
            var e = Stage;
            int g = (int?)e["group"] ?? 0;
            if (g != 0) SpawnGroup(h, g);
            done = false; Timer = (double?)e["timer"]; timerWarn = false;
            if ((string)e["type"] == "endless")
            {
                EndlessWave = 0; EndlessT = 5; ewQueue = 0; ewCleared = true; ewDir = new List<int> { 0 }; ewSpawnN = 0; Phase = "endless";
                var z = (JArray)e["zone"]; double zx = (double)z[0], zz = (double)z[1];
                var f = h.EndlessFrom(zx, zz); eFrom = f != null && f.Length > 0 ? f.ToList() : new List<double[]> { new[] { zx + 40, zz }, new[] { zx - 40, zz } };
                Banner?.Invoke("HAZIRLAŞ", "ilk dalğa 5 saniyədən sonra");
            }
            Squad = (string)e["type"] == "overwatch" && e["squad"] is JObject sq ? new AllySquad(sq) : null; allyHold = null;
            if ((string)e["type"] == "escort" && e["convoy"] is JObject cv)
            {
                if (Convoy == null || !Convoy.Alive) Convoy = new Convoy(cv, FirstConvoyTypes());   // (a retried stage: the convoy anew from its start)
                else if (Convoy.Cfg != cv) Convoy.Extend(cv);
            }
            pendingHint = null; Alarm = false; Aided = false; holdT = 0; PromptText = null; if ((string)e["type"] == "stealth") Phase = "sneak"; else if ((string)e["type"] == "rescue") Phase = "reach";
            Mines =(string)e["type"] == "minefield" && e["zone"] is JObject ? new MineField(e, StageIdx, (int?)Map["seed"] ?? 1) : null;   // the old buildMinefield
            if ((string)e["type"] == "defend") { Wave = 0; waveT = 3; waveClock = 0; if (e["hint"] != null) Hint?.Invoke((string)e["hint"], 6); }
            else if (!first && e["hint"] != null)
            {
                // the old stage start: the radio call first (headquarters), the tip after it
                if (e["radio"] != null) { Hint?.Invoke((string)e["radio"], 6); pendingHint = (string)e["hint"]; pendingHintT = 6.5; }
                else Hint?.Invoke((string)e["hint"], 7);
            }
            else if (e["radio"] != null) Hint?.Invoke((string)e["radio"], 6);
            StageBegan?.Invoke(StageIdx);
        }

        void CompleteStage(IHost h)
        {
            var t = Stage;
            Toast?.Invoke("Mərhələ tamamlandı", "+500");
            if (t["flagAt"] != null) Hint?.Invoke($"{(string)t["title"]} azad edildi! Bayraq sancıldı.", 5);
            else if (t["done"] != null) Hint?.Invoke((string)t["done"], 6);
            if (t["cp"] is JArray cp) { CheckX = (double)cp[0]; CheckZ = (double)cp[1]; CheckYaw = cp.Count > 2 ? (double)cp[2] : 0; }
            StageDone?.Invoke(StageIdx);
            if (StageIdx >= Total - 1) { Victory = true; Won?.Invoke(); return; }
            StageIdx++; Phase = "clear";
            BeginStage(h, false);
            Banner?.Invoke($"MƏRHƏLƏ {StageIdx + 1} / {Total}", (string)Stage["title"]);
        }

        /// <summary>The player raised the stage's flag (raise stages, after the area is clear).</summary>
        public void FlagRaised(IHost h) { if (Phase == "raise") { Phase = "raised"; CompleteStage(h); } }

        public void Update(IHost h, double t)
        {
            if (Victory || Total == 0 || IsFailed) return;
            Pacing(h, t);
            if (RevealT > 0) RevealT -= t;
            if (pendingHint != null && (pendingHintT -= t) <= 0) { Hint?.Invoke(pendingHint, 7); pendingHint = null; }
            var r = Stage; string type = (string)r["type"] ?? "clear"; int g = (int?)r["group"] ?? 0;
            UpdateCharges(t);
            // the stage's clock (the old this.timer): a hint under 30 s, the failure at 0 (not while the flag goes up)
            if (Timer != null && Phase != "raising")
            {
                Timer -= t;
                if (Timer < 30 && !timerWarn) { timerWarn = true; Hint?.Invoke($"Vaxt azalır: {Math.Ceiling(Math.Max(0, (double)Timer))} saniyə!", 4); }
                if (Timer <= 0) { Timer = 0; Fail((string)r["failText"] ?? "Vaxt bitdi — tapşırıq yerinə yetirilmədi."); return; }
            }
            if (type == "destroy") { if (TargetsLeft(r) == 0) CompleteStage(h); return; }
            if (type == "stealth") { UpdateStealth(h, r, t); return; }
            if (type == "endless") { UpdateEndless(h, r, t); return; }
            if (type == "overwatch" && Squad != null) { UpdateAlly(h, r, t); return; }
            if (type == "escort" && Convoy != null) { UpdateEscort(h, r, t); return; }
            if (type == "rescue" && Phase == "reach")
            {
                // the wounded man lies at "at": [F] held 4 s within 2.4 m is the first aid (old aided()); then the counter-attack waves (the defend
                // logic, "waves" / "waveFrom") until they are beaten, or the stage is done at once without waves
                var at = (JObject)r["at"]; PromptText = null;
                bool near = at != null && Math.Sqrt(Math.Pow(h.PlayerX - (double)at["x"], 2) + Math.Pow(h.PlayerZ - (double)at["z"], 2)) < 2.4;
                if (near && h.Interact) holdT += t; else holdT = Math.Max(0, holdT - t * 2);
                if (near) { PromptText = (string)r["aidText"] ?? "İlk yardım göstər"; PromptProgress = holdT / 4; }
                if (holdT >= 4)
                {
                    holdT = 0; PromptText = null; Aided = true; Scored?.Invoke(300); Toast?.Invoke((string)r["aidToast"] ?? "İlk yardım göstərildi", "+300");
                    if (r["waves"] != null) { Phase = "defend"; Wave = 0; waveT = 2.5; waveClock = 0; Hint?.Invoke((string)r["waveHint"] ?? "Düşmən yaralını aparmağa imkan vermir — əks-hücum! Mövqe tut.", 6); }
                    else CompleteStage(h);
                }
                return;
            }
            if (type == "defend" || type == "rescue" && Phase == "defend")
            {
                var waves = (JArray)r["waves"] ?? new JArray(); int a = waves.Count;
                if (waveT > 0)
                {
                    waveT -= t;
                    if (waveT <= 0 && Wave < a)
                    {
                        var from = (JObject)r["waveFrom"]; int n = Wv((int)waves[Wave]); Wave++;
                        double fx = (double?)from?["x"] ?? h.PlayerX, fz = (double?)from?["z"] ?? h.PlayerZ, sp = (double?)from?["spread"] ?? 5, dp = (double?)from?["depth"] ?? 8;
                        for (int s = 0; s < n; s++) h.SpawnWave(g, fx + (h.Rand() * 2 - 1) * sp, fz - h.Rand() * dp);
                        Banner?.Invoke($"DALĞA {Wave} / {a}", "Düşmən yaxınlaşır");
                    }
                }
                else if (Wave > 0)
                {
                    int o = h.AliveWave(); waveClock += t;
                    if (Wave < a && (o <= 1 || waveClock > 40)) { waveClock = 0; waveT = 4; Hint?.Invoke($"Dalğa {Wave} dəf edildi. Növbəti dalğa gəlir!", 4); }
                    else if (Wave >= a && o == 0 && !done) { done = true; CompleteStage(h); }
                }
                return;
            }
            if (type == "recon")
            {
                // stand within 3.2 m of the spot and hold [F] 4 s for the binocular look (old reconDone): the reveal groups come and
                // are marked for `revealFor` seconds (RevealT / RevealGroups; the host draws the marks)
                var at = (JObject)r["at"]; PromptText = null;
                bool near = at != null && Math.Sqrt(Math.Pow(h.PlayerX - (double)at["x"], 2) + Math.Pow(h.PlayerZ - (double)at["z"], 2)) < 3.2;
                if (near && h.Interact) holdT += t; else holdT = Math.Max(0, holdT - t * 2);
                if (near) { PromptText = "Durbinlə müşahidə et"; PromptProgress = holdT / 4; }
                if (holdT >= 4)
                {
                    holdT = 0; PromptText = null;
                    RevealGroups.Clear(); RevealT = (double?)r["revealFor"] ?? 90;
                    foreach (var rg in ((JArray)r["reveal"] ?? new JArray())) { SpawnGroup(h, (int)rg); RevealGroups.Add((int)rg); }
                    Scored?.Invoke(300);
                    Toast?.Invoke("Kəşfiyyat", "düşmən mövqeləri aşkarlandı");
                    CompleteStage(h);
                }
                return;
            }
            if (type == "minefield")
            {
                // the old: the exit's radius (5 m unless the stage says) finishes it — the mines are the host's to run
                var ex = r["exit"] as JObject;
                if (ex != null && Math.Sqrt(Math.Pow(h.PlayerX - (double)ex["x"], 2) + Math.Pow(h.PlayerZ - (double)ex["z"], 2)) < ((double?)ex["r"] ?? 5)) CompleteStage(h);
                return;
            }
            if (type == "reach")
            {
                var at = (JObject)r["at"]; double rr = (double?)r["r"] ?? 6;
                if (at != null && Math.Sqrt(Math.Pow(h.PlayerX - (double)at["x"], 2) + Math.Pow(h.PlayerZ - (double)at["z"], 2)) < rr) CompleteStage(h);
                return;
            }
            if (type == "hold" && Phase == "hold") { UpdateHold(h, r, g, t); return; }
            if (Phase == "clear" && (g == 0 || (h.AliveIn(g) == 0 && ReserveOf(g) == 0)))
            {
                if (type == "hold")
                {
                    Phase = "hold"; HoldLeft = (double?)r["time"] ?? 90; holdWave = 0; holdWaveT = 5; OutZone = false;
                    Banner?.Invoke((string)r["holdBanner"] ?? "YÜKSƏKLİYİ SAXLA", $"{Math.Round(HoldLeft)} saniyə — əks-hücum gözlənilir");
                    Hint?.Invoke((string)r["holdHint"] ?? "Yüksəklik bizimdir! Düşmən geri almağa çalışacaq — mövqedə qal.", 6);
                    if (r["cp"] is JArray hc) { CheckX = (double)hc[0]; CheckZ = (double)hc[1]; CheckYaw = hc.Count > 2 ? (double)hc[2] : 0; }
                    return;
                }
                if (type == "raise") { Phase = "raise"; Toast?.Invoke("Ərazi təmizləndi", "+500"); Hint?.Invoke($"{(string)r["title"]} azaddır! Bayraq dirəyinə yaxınlaş və [F] ilə bayrağı qaldır.", 7); if (r["cp"] is JArray cp) { CheckX = (double)cp[0]; CheckZ = (double)cp[1]; } }
                else CompleteStage(h);
            }
        }

        /// <summary>The old updateAlly for the overwatch squad: the nearest enemy of the stage's groups within stopR (70 m) of the squad
        /// makes it lie down (hold); the enemies near it fire at it (rifle ~2.5 shots/s, machine gun 6, sniper one per 2.8 s; each the old
        /// tS chance and damage); its hit points gone is the failure, the path's end the stage.</summary>
        void UpdateAlly(IHost h, JObject r, double t)
        {
            var groups = ((JArray)r["groups"] ?? new JArray()).Select(g => (int)g).ToList(); double stopR = (double?)r["stopR"] ?? 70;
            double[] threat = null; double best = 1e9; double dmg = h.EnemyDmg;
            foreach (var en in h.EnemiesOf(groups))
            {
                double d = Squad.DistTo(en[0], en[1]); if (d >= stopR) continue;
                if (d < best) { best = d; threat = en; }
                double rate = en.Length > 2 && en[2] == 2 ? 1 / 2.8 : en.Length > 2 && en[2] == 1 ? 6 : 2.5;
                if (h.Rand() < rate * t) Squad.OnShot(en.Length > 2 && en[2] == 2, en.Length > 2 && en[2] == 1 ? "mg" : "rifle", dmg, h.Rand());
            }
            bool hold = threat != null;
            if (allyHold != null && hold != allyHold && !Squad.Done)
                Hint?.Invoke(hold ? "Dəstə atəş altındadır və yerə yatdı — təhlükəni aradan qaldır!" : "Dəstə irəliləyir.", hold ? 4 : 3);
            allyHold = hold; Squad.Threat = threat; Squad.Hold = hold; Squad.Update(t);
            if (!Squad.Alive) { Fail((string)r["failText"] ?? "Dəstə ağır itki verdi — tapşırıq uğursuz oldu."); return; }
            if (Squad.Done) CompleteStage(h);
        }

        /// <summary>The first escort stage's vehicle list (an export "$ref" in a later one points at it).</summary>
        JArray FirstConvoyTypes() { foreach (var s in Stages) if ((string)s["type"] == "escort" && s["convoy"]?["types"] is JArray a) return a; return null; }

        /// <summary>The old updateAlly for the escort: the nearest enemy of the stage's groups within stopR (55 m) of a vehicle stops the
        /// convoy (an ambush), so does the player more than waitR (85 m) from its head; the enemies' rounds chip its hit points; at 0 the
        /// mission fails, at the path's end the stage is done.</summary>
        void UpdateEscort(IHost h, JObject r, double t)
        {
            var groups = ((JArray)r["groups"] ?? new JArray()).Select(g => (int)g).ToList(); double stopR = (double?)r["stopR"] ?? 55, waitR = (double?)r["waitR"] ?? 85;
            double[] threat = null; double best = 1e9; double dmg = h.EnemyDmg;
            foreach (var en in h.EnemiesOf(groups))
            {
                double d = Convoy.DistTo(en[0], en[1]); if (d >= stopR) continue;
                if (d < best) { best = d; threat = en; }
                double rate = en.Length > 2 && en[2] == 2 ? 1 / 2.8 : en.Length > 2 && en[2] == 1 ? 6 : 2.5;
                if (h.Rand() < rate * t) Convoy.OnShot(en.Length > 2 && en[2] == 2, en.Length > 2 && en[2] == 1 ? "mg" : "rifle", dmg, h.Rand());
            }
            var a = Convoy.Anchor; bool behind = Math.Sqrt(Math.Pow(h.PlayerX - a.X, 2) + Math.Pow(h.PlayerZ - a.Z, 2)) > waitR, hold = threat != null || behind;
            if (allyHold != null && hold != allyHold && !Convoy.Done)
            {
                if (threat != null && allyHold == false) Hint?.Invoke("Kolon dayandı — pusqu! Yolu təmizlə.", 4);
                else if (hold) { if (behind && threat == null) Hint?.Invoke("Kolon səni gözləyir — ona yaxınlaş.", 3); }
                else Hint?.Invoke("Yol açıqdır — kolon hərəkətə başladı.", 3);
            }
            allyHold = hold; Convoy.Threat = threat; Convoy.Hold = hold; Convoy.Update(t, h.Rand);
            if (!Convoy.Alive) { Fail((string)r["failText"] ?? "Kolon ağır zədə aldı və dayandı — tapşırıq uğursuz oldu."); return; }
            if (Convoy.Done) CompleteStage(h);
        }

        /// <summary>The old updateEndless / startEndlessWave.</summary>
        void UpdateEndless(IHost h, JObject r, double t)
        {
            int alive = h.AliveWave(); AliveWaveHint = alive; var z = (JArray)r["zone"]; double zx = (double)z[0], zz = (double)z[1];
            const int cap = 13;
            if (ewQueue > 0 && alive < cap && (ewSpawnT -= t) <= 0)
            {
                int n = Math.Min(Math.Min(ewQueue, cap - alive), EndlessWave >= 6 ? 4 : 3);
                var a = eFrom[ewDir[ewSpawnN++ % ewDir.Count] % eFrom.Count];
                for (int o = 0; o < n; o++)
                {
                    string role = null;
                    if (EndlessWave >= 4 && !ewMG) { role = "mg"; ewMG = true; }
                    else if (EndlessWave >= 6 && !ewSn && o == 0) { role = "sniper"; ewSn = true; }
                    h.SpawnEndless(a[0] + (h.Rand() * 12 - 6), a[1] + (h.Rand() * 12 - 6), zx, zz, role);
                }
                ewQueue -= n; ewSpawnT = 1.4;
            }
            if (EndlessT > 0) { EndlessT -= t; if (EndlessT <= 0) StartEndlessWave(); return; }
            ewLone = ewQueue == 0 && alive <= 1 ? ewLone + t : 0;
            if ((alive == 0 || ewLone > 15) && ewQueue == 0 && !ewCleared)
            {
                ewLone = 0; ewCleared = true; EndlessT = 6;
                int pts = 250 * EndlessWave; Scored?.Invoke(pts);
                Banner?.Invoke($"DALĞA {EndlessWave} DƏF EDİLDİ", $"+{pts} · növbəti dalğa 6 saniyədən sonra");
                Hint?.Invoke("Sursat yeşiyi yeniləndi — ona yaxınlaş.", 4);
                EndlessCleared?.Invoke(EndlessWave);
            }
        }

        void StartEndlessWave()
        {
            EndlessWave++; ewCleared = false; ewMG = ewSn = false; ewSpawnN = 0; ewSpawnT = 0;
            ewQueue = Diff.HasValue ? Wv(3 + EndlessWave + EndlessWave * EndlessWave / 7) : Math.Max(1, (int)Math.Round((3 + EndlessWave + EndlessWave * EndlessWave / 7) * 1.15));
            int k = EndlessWave < 3 ? 1 : EndlessWave < 7 ? 2 : 3, e = eFrom.Count, i0 = (int)(Rand01() * e);
            ewDir = new List<int>(); for (int s = 0; s < Math.Min(k, e); s++) ewDir.Add((i0 + (int)Math.Round(s * (double)e / k)) % e);
            Banner?.Invoke($"DALĞA {EndlessWave}", $"{ewQueue} düşmən yaxınlaşır");
        }
        double Rand01() => rnd.NextDouble();
        readonly Random rnd = new Random(7);

        /// <summary>The player is down in an endless run: the run is over (the best wave is what counts).</summary>
        public void EndRun(string text) => Fail(text);

        void RaiseAlarm(IHost h, string text)
        {
            if (Alarm) return; Alarm = true;
            Banner?.Invoke("HƏYƏCAN!", text ?? "Düşmən səni aşkar etdi");
            if (Stage["alarm"] is JObject al) { h.AlertGroup((int?)al["group"] ?? 0); Hint?.Invoke((string)al["hint"] ?? "Həyəcan qalxdı — düşmənə əlavə qüvvə gəlir!", 5); }
        }

        /// <summary>The old updateStealth / sabotage / blowDepot.</summary>
        void UpdateStealth(IHost h, JObject r, double t)
        {
            var at = (JObject)r["at"];
            if ((Phase == "sneak" || Phase == "charge") && !Alarm && h.Detected) RaiseAlarm(h, (string)r["alarmText"]);
            PromptText = null;
            if (Phase == "sneak" && at != null)
            {
                bool near = Math.Sqrt(Math.Pow(h.PlayerX - (double)at["x"], 2) + Math.Pow(h.PlayerZ - (double)at["z"], 2)) < 3.6;
                if (near && h.Interact)
                {
                    holdT += t;
                    if (holdT >= 3.5) { holdT = 0; Phase = "charge"; ChargeT = (double?)r["fuse"] ?? 6; chargeBeep = 0; Toast?.Invoke("Partlayıcı quruldu", $"{Math.Round(ChargeT)} saniyə — uzaqlaş!"); }
                }
                else holdT = Math.Max(0, holdT - t * 2);
                if (near && Phase == "sneak") { PromptText = (string)r["act"] ?? "Partlayıcı yerləşdir"; PromptProgress = holdT / 3.5; }
            }
            else if (Phase == "charge" && at != null)
            {
                ChargeT -= t; chargeBeep -= t;
                if (chargeBeep <= 0) { chargeBeep = ChargeT > 2 ? 1 : .35; ChargeBeep?.Invoke((double)at["x"], (double)at["z"], ChargeT); }
                if (ChargeT <= 0)
                {
                    DepotBlown?.Invoke((double)at["x"], (double)at["z"]);
                    Scored?.Invoke(600);
                    if (!Alarm) { Scored?.Invoke(1000); Silent++; Toast?.Invoke("Aşkar olunmadan", "+1000"); }
                    RaiseAlarm(h, (string)r["boomText"] ?? "Partlayış! Düşmən ayağa qalxdı");
                    if (r["exit"] != null) { Phase = "exfil"; Hint?.Invoke((string)r["exitHint"] ?? "Hədəf məhv edildi. İndi çıxış nöqtəsinə çat!", 6); }
                    else CompleteStage(h);
                }
            }
            else if (Phase == "exfil" && r["exit"] is JObject ex)
            {
                if (Math.Sqrt(Math.Pow(h.PlayerX - (double)ex["x"], 2) + Math.Pow(h.PlayerZ - (double)ex["z"], 2)) < ((double?)ex["r"] ?? 6)) CompleteStage(h);
            }
        }

        /// <summary>updateHold(): the clock runs only inside the zone (r 18 m); counter-attack waves every `every` (25) s from the
        /// `from` points while more than 10 s are left; when it runs out the stage is held.</summary>
        void UpdateHold(IHost h, JObject t, int g, double e)
        {
            var s = t["waves"] as JObject; var r = (s?["from"] as JArray)?.OfType<JObject>().ToList() ?? new List<JObject>();
            var a = (s?["n"] as JArray)?.Select(x => (int)x).ToList() ?? new List<int> { 3, 4, 5 };
            var z = (JArray)t["zone"]; double zr = (double?)t["r"] ?? 18;
            OutZone = z != null && Math.Sqrt(Math.Pow(h.PlayerX - (double)z[0], 2) + Math.Pow(h.PlayerZ - (double)z[1], 2)) > zr;
            if (!OutZone) HoldLeft -= e;
            if (OutZone && !outHint) { outHint = true; Hint?.Invoke("Mövqedən uzaqlaşdın — vaxt dayandı. Geri qayıt!", 4); }
            if (!OutZone) outHint = false;
            holdWaveT -= e;
            if (holdWaveT <= 0 && HoldLeft > 10 && r.Count > 0)
            {
                var o = r[holdWave % r.Count]; int l = Wv(a[Math.Min(holdWave, a.Count - 1)]);
                holdWave++; holdWaveT = (double?)s?["every"] ?? 25;
                double sp = (double?)o["spread"] ?? 8;
                for (int c = 0; c < l; c++) h.SpawnWave(g, (double)o["x"] + (h.Rand() * 2 - 1) * sp, (double)o["z"] + (h.Rand() * 2 - 1) * sp);
                Banner?.Invoke($"ƏKS-HÜCUM {holdWave}", "Düşmən yüksəkliyi geri almağa çalışır");
            }
            if (HoldLeft <= 0)
            {
                Banner?.Invoke((string)t["heldBanner"] ?? "YÜKSƏKLİK SAXLANILDI", "Düşmən geri çəkilir");
                CompleteStage(h);
            }
        }

        /// <summary>The objective line (HUD): the stage's own text.</summary>
        public string Objective
        {
            get
            {
                if (Victory) return "";
                var s = Stage;
                if ((string)s["type"] == "escort" && Convoy != null) return $"{(string)s["obj"]} · kolon: {Math.Ceiling(Convoy.Hp / Convoy.MaxHp * 100)}%" + (Convoy.Hold ? " · KOLON DAYANIB" : "");
                if ((string)s["type"] == "overwatch" && Squad != null) return $"{(string)s["obj"]} · dəstə: {Math.Ceiling(Squad.Hp / Squad.MaxHp * 100)}%" + (Squad.Hold ? " · DƏSTƏ DAYANIB" : "");
                if ((string)s["type"] == "endless") return EndlessT > 0 ? $"{(EndlessWave == 0 ? "Hazırlaş" : "Dalğa " + EndlessWave + " dəf edildi")} · növbəti dalğa {Math.Ceiling(EndlessT)} san" : $"Dalğa {EndlessWave} · qalan düşmən: {ewQueue + AliveWaveHint}";
                if ((string)s["type"] == "stealth")
                {
                    if (Phase == "charge") return $"Uzaqlaş! Partlayışa {Math.Ceiling(Math.Max(0, ChargeT))} san";
                    if (Phase == "exfil") return (string)s["exitObj"] ?? "Çıxış nöqtəsinə çat";
                    return (string)s["obj"] + (Alarm ? " · HƏYƏCAN QALXIB" : " · aşkar olunma");
                }
                return (string)s["obj"] ?? (string)s["title"] ?? "";
            }
        }

        /// <summary>Where the stage points (stagePoint): defend target, reach spot, else the zone.</summary>
        public double[] StagePoint()
        {
            var e = Stage;
            if ((string)e["type"] == "overwatch" && Squad != null) return new[] { Squad.Anchor.X, Squad.Anchor.Z };
            if ((string)e["type"] == "escort" && Convoy != null) return new[] { Convoy.Anchor.X, Convoy.Anchor.Z };
            if ((string)e["type"] == "stealth" && Phase == "exfil" && e["exit"] is JObject sx) return new[] { (double)sx["x"], (double)sx["z"] };
            if ((string)e["type"] == "defend" && e["target"] is JObject tg) return new[] { (double)tg["x"], (double)tg["z"] };
            if ((string)e["type"] == "minefield" && e["exit"] is JObject mx) return new[] { (double)mx["x"], (double)mx["z"] };
            if (((string)e["type"] == "reach" || (string)e["type"] == "stealth" || (string)e["type"] == "rescue") && e["at"] is JObject at) return new[] { (double)at["x"], (double)at["z"] };
            if (e["zone"] is JArray z) return new[] { (double)z[0], (double)z[1] };
            return null;
        }
    }
}
