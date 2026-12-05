// T4.11 — the old game's sound player: every sound synthesised at start (BQ.Core.Audio.SoundSynth, on a worker thread like
// the old Web Worker; phone 32 kHz, desktop 44.1 kHz), then played by the old rules (rn): gain 1/(1 + d·roll) to maxD, pan
// from the listener's yaw, a minimum gap per sound and 6 m cell, a cap per sound, a voice limit (phone 20 / desktop 40)
// that steals the lowest priority / quietest, a random variant, ±jitter on the rate, the speed-of-sound delay for far shots.
// Events (oe): rifle (+ the open / city / hills tail), enemy rifle / mg / sniper by distance (Fv), pistol, explosion (+ far,
// debris, the tinnitus shock), whiz, impact (+ ricochet off stone / metal), bounce, hit, kill, hurt, step, casing, reload
// sounds, equip, knife, throw, smoke pop, alert, stage, ui.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BQ.Core.Audio;
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class SoundBank : MonoBehaviour
    {
        public static SoundBank Current { get; private set; }
        public bool Ready { get; private set; }
        public float master = 1f;
        public string env = "open";                 // Hi.env: open / city / hills (the shot tail)
        public bool indoor;
        public Func<(double x, double y, double z, double yaw)> listener;   // old coordinates

        readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, AudioClip[]> real = new Dictionary<string, AudioClip[]>();
        public int RealCount => real.Count;
        readonly Dictionary<string, double> lastAt = new Dictionary<string, double>();
        sealed class Voice { public AudioSource src; public string name; public double t0, end; public int prio; public float g; }
        readonly List<Voice> live = new List<Voice>();
        readonly Stack<AudioSource> pool = new Stack<AudioSource>();
        Task<Dictionary<string, (float[][] data, int sr)>> job;
        readonly System.Random rnd = new System.Random();
        int rate;
        double tinnitusUntil;

        int MaxVoices => Application.isMobilePlatform ? 20 : 40;

        void Awake()
        {
            Current = this;
            rate = Application.isMobilePlatform ? 32000 : 44100;
            int r = rate;
            // Q20: real recordings first (CC0 packs cut by tools/sounds into Resources/Sounds: <name>_<k>.ogg); the old
            // synthesis only fills what has no recording yet
            foreach (var g in Resources.LoadAll<AudioClip>("Sounds").GroupBy(c => c.name.Substring(0, Math.Max(0, c.name.LastIndexOf('_')))))
                if (g.Key.Length > 0) real[g.Key] = g.OrderBy(c => c.name).ToArray();
            var have = new HashSet<string>(real.Keys);
            job = Task.Run(() =>
            {
                var d = new Dictionary<string, (float[][], int)>();
                foreach (var def in SoundSynth.All())
                {
                    if (have.Contains(def.Name)) continue;
                    var v = new float[def.N][];
                    for (int k = 0; k < def.N; k++) v[k] = SoundSynth.Make(def.Name, k, r);
                    d[def.Name] = (v, SoundSynth.SampleRate(def.Name, r));
                }
                return d;
            });
        }

        void Update()
        {
            if (!Ready && job != null && job.IsCompleted)
            {
                if (job.IsFaulted) { Debug.LogError("[BQ] səslər yaranmadı: " + job.Exception); job = null; return; }
                foreach (var kv in job.Result)
                {
                    var arr = new AudioClip[kv.Value.data.Length];
                    for (int k = 0; k < arr.Length; k++)
                    {
                        var c = AudioClip.Create($"{kv.Key}_{k}", kv.Value.data[k].Length, 1, kv.Value.sr, false);
                        c.SetData(kv.Value.data[k], 0); arr[k] = c;
                    }
                    clips[kv.Key] = arr;
                }
                foreach (var kv in real) clips[kv.Key] = kv.Value;
                job = null; Ready = true;
                Debug.Log($"[BQ] səslər hazırdır: {clips.Count} səs ({real.Count} real yazı, {clips.Count - real.Count} köhnə sintez), {rate} Hz");
            }
            double now = AudioSettings.dspTime;
            for (int i = live.Count - 1; i >= 0; i--) if (live[i].end < now) { Free(live[i]); live.RemoveAt(i); }
        }

        void Free(Voice v) { if (v.src == null) return; v.src.Stop(); v.src.clip = null; pool.Push(v.src); }

        AudioSource Source()
        {
            if (pool.Count > 0) return pool.Pop();
            var go = new GameObject("Snd"); go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; return s;
        }

        public struct Opt
        {
            public double maxD, roll, minGap, jit, delay, rate; public int cap, prio; public bool hasPrio, hasJit, hasRoll, hasGap; public int? v;
        }

        static Opt O(double maxD = 0, double? roll = null, int? prio = null, double? jit = null, double? minGap = null, int cap = 0, double delay = 0, double rate = 0)
            => new Opt { maxD = maxD, roll = roll ?? 0, hasRoll = roll.HasValue, prio = prio ?? 0, hasPrio = prio.HasValue, jit = jit ?? 0, hasJit = jit.HasValue, minGap = minGap ?? 0, hasGap = minGap.HasValue, cap = cap, delay = delay, rate = rate };

        double Dist(Vector3? at)
        {
            if (at == null || listener == null) return 0;
            var l = listener(); MapRuntime.ToOld(at.Value, out double x, out double y, out double z);
            double a = x - l.x, b = y - l.y, c = z - l.z; return Math.Sqrt(a * a + b * b + c * c);
        }

        /// <summary>rn(name, at, vol, opts): one voice by the old rules. at = null: in the head (no distance, no pan).</summary>
        public AudioSource Play(string n, Vector3? at, double e, Opt i)
        {
            if (!Ready || !clips.TryGetValue(n, out var s) || s.Length == 0) return null;
            double gain = 1, pan = 0, d = 0;
            string cell = n;
            if (at != null && listener != null)
            {
                var L = listener(); MapRuntime.ToOld(at.Value, out double px, out double py, out double pz);
                double sx = px - L.x, rz = pz - L.z, ay = py - L.y; d = Math.Sqrt(sx * sx + ay * ay + rz * rz);
                double l = Math.Sqrt(sx * sx + rz * rz); if (l == 0) l = 1;
                double maxD = i.maxD > 0 ? i.maxD : 260, roll = i.hasRoll ? i.roll : .05;
                pan = Math.Max(-1, Math.Min(1, (sx * Math.Cos(L.yaw) - rz * Math.Sin(L.yaw)) / l * .85 * Math.Min(1, d / 2)));
                gain = d > maxD ? 0 : 1 / (1 + d * roll);
                cell = n + Math.Floor(px / 6 + .5) + "," + Math.Floor(pz / 6 + .5);
            }
            double a = e * gain;
            if (a < .008) return null;
            double o = AudioSettings.dspTime;
            if (lastAt.TryGetValue(cell, out var last) && o - last < (i.hasGap ? i.minGap : .03)) return null;
            lastAt[cell] = o;
            for (int p = live.Count - 1; p >= 0; p--) if (live[p].end < o) { Free(live[p]); live.RemoveAt(p); }
            if (i.cap > 0)
            {
                int cnt = 0, m = -1; double g = 1e9;
                for (int y = 0; y < live.Count; y++) if (live[y].name == n) { cnt++; if (live[y].t0 < g) { g = live[y].t0; m = y; } }
                if (cnt >= i.cap && m >= 0) { Free(live[m]); live.RemoveAt(m); }
            }
            int c = i.hasPrio ? i.prio : at != null ? (d < 40 ? 2 : 1) : 3;
            if (live.Count >= MaxVoices)
            {
                int p = -1, m = 99; float g = 99;
                for (int y = 0; y < live.Count; y++) { var b = live[y]; if (b.prio < m || (b.prio == m && b.g < g)) { m = b.prio; g = b.g; p = y; } }
                if (m > c || (m == c && g >= a)) return null;
                Free(live[p]); live.RemoveAt(p);
            }
            var clip = s[i.v.HasValue ? i.v.Value % s.Length : rnd.Next(s.Length)];
            var src = Source();
            src.clip = clip;
            src.pitch = (float)((i.rate > 0 ? i.rate : 1) * (1 + (rnd.NextDouble() - .5) * (i.hasJit ? i.jit : .06)));
            src.volume = Mathf.Clamp01((float)a * master);
            src.panStereo = (float)pan;
            double f = o + i.delay;
            if (i.delay > 0) src.PlayScheduled(f); else src.Play();
            live.Add(new Voice { src = src, name = n, t0 = f, end = f + clip.length / src.pitch, prio = c, g = (float)a });
            return src;
        }

        // ---------------------------------------------------------------- oe(): game events

        static readonly Dictionary<string, string> Impact = new Dictionary<string, string> { { "dirt", "impactDirt" }, { "stone", "impactStone" }, { "metal", "impactMetal" }, { "wood", "impactWood" }, { "flesh", "impactFlesh" } };
        static readonly Dictionary<string, string> Step = new Dictionary<string, string> { { "dirt", "stepDirt" }, { "grass", "stepGrass" }, { "wood", "stepWood" }, { "stone", "stepStone" }, { "gravel", "stepGravel" }, { "metal", "stepMetal" }, { "water", "stepWater" } };
        static readonly Dictionary<string, string> Casing = new Dictionary<string, string> { { "dirt", "casingDirt" }, { "grass", "casingDirt" }, { "wood", "casingWood" }, { "stone", "casingHard" }, { "gravel", "casingHard" }, { "metal", "casingHard" } };

        public void Oe(string n, Vector3? t = null, double vol = 0, string kind = null, bool near = false, bool head = false)
        {
            if (!Ready) return;
            switch (n)
            {
                case "rifle":
                    if (indoor) { Play("rifleIn", null, .9, O(prio: 3, minGap: .04, cap: 4)); break; }
                    Play("rifle", null, .92, O(prio: 3, minGap: .04, cap: 3));
                    if (!real.ContainsKey("rifle"))   // a real recording carries its own tail
                        Play(env == "city" ? "tailCity" : env == "hills" ? "tailHills" : "tailOpen", null, .8, O(prio: 3, minGap: .05, cap: 3, jit: .04));
                    break;
                case "rifleSup": Play("rifleSup", null, .85, O(prio: 3, minGap: .04, cap: 4)); break;
                case "enemyRifle": Fv("rifle", t); break;
                case "mg": Fv("mg", t); break;
                case "sniper": Fv("sniper", t); break;
                case "pistol": Play("pistol", null, .75, O(prio: 3)); break;
                case "explosion":
                {
                    double i = Dist(t), s = i > 30 ? i / 343 : 0;
                    if (i < 140) Play("explosion", t, 1.5, O(maxD: 900, roll: .022, prio: 3, minGap: .08, delay: s));
                    else Play("explosionFar", t, 1.6, O(maxD: 1400, roll: .012, prio: 2, minGap: .08, delay: Math.Min(2.5, i / 343)));
                    if (i < 26) Shock((26 - i) / 20);
                    if (i < 45) Play("debris", t, .9 * (1 - i / 60), O(maxD: 120, prio: 1, delay: .35 + i / 343, cap: 2));
                    break;
                }
                case "whiz": Play("whiz", t, .85, O(prio: 3, jit: .15, minGap: .05)); break;
                case "ricochet": Play("ricochet", t, .6, O(maxD: 80, prio: 2, jit: .15)); break;
                case "impact":
                {
                    string i = kind ?? "dirt";
                    Play(Impact.TryGetValue(i, out var nm) ? nm : "impactDirt", t, vol > 0 ? vol : .6, O(maxD: 70, prio: 1, jit: .2, cap: 5));
                    if ((i == "stone" || i == "metal") && rnd.NextDouble() < (near ? .35 : .12)) Play("ricochet", t, .45, O(maxD: 80, prio: 1, jit: .2, delay: .01));
                    break;
                }
                case "bounce": Play("bounce", t, .55, O(maxD: 50, jit: .2)); break;
                case "hit": Play(head ? "hitHead" : "hit", null, 1, O(prio: 3, jit: 0)); break;
                case "kill": Play("kill", null, 1, O(prio: 3, jit: 0)); break;
                case "hurt": Play("hurt", null, 1.1, O(prio: 3)); break;
                case "step": Play(Step.TryGetValue(kind ?? "dirt", out var st) ? st : "stepDirt", t, (vol > 0 ? vol : .12) * 4.2, O(prio: 3, maxD: 40, jit: .1, cap: 2)); break;
                case "casing":
                    if (Casing.TryGetValue(kind ?? "dirt", out var cs)) Play(cs, t, (vol > 0 ? vol : 1) * .9, O(prio: 1, maxD: 30, roll: .15, jit: .12, cap: 3, minGap: .06));
                    break;
                case "click": case "magOut": case "magIn": case "bolt": case "equip": case "knife": case "throw":
                    Play(n, null, 1, O(prio: 3)); break;
                case "smokePop": Play("smokePop", t, 1, O(maxD: 80)); break;
                case "pickup": case "stage": Play(n, null, 1, O(prio: 3, jit: 0)); break;
                case "alert": Play("alert", null, 1, O(prio: 3, jit: 0, minGap: .5)); break;
                case "ui": Play("ui", null, 1, O(prio: 3, jit: 0, minGap: .02)); break;
                case "heart": Play("heart", null, vol > 0 ? vol : 1, O(prio: 3, jit: 0)); break;
            }
        }

        /// <summary>Fv(): an enemy shot by distance — near / mid / far sample, its own delay (343 m/s), priority by distance.</summary>
        void Fv(string n, Vector3? t, double e = 1)
        {
            double i = Dist(t), s = i > 25 ? i / 343 : 0;
            string r = i < 35 ? (n == "rifle" ? "rifleNear" : "mg") : i < 140 ? (n == "mg" ? "mgMid" : n == "sniper" ? "sniper" : "rifleMid") : (n == "sniper" ? "sniper" : "rifleFar");
            double a = (n == "sniper" ? 1.15 : n == "mg" ? 1 : .9) * e * (r == "rifleFar" ? 1.25 : 1);
            Play(r, t, a, O(maxD: 1100, roll: .017, delay: s, cap: Application.isMobilePlatform ? 4 : 6, minGap: .045, rate: n == "sniper" && i < 35 ? .88 : 1, prio: i < 60 ? 2 : 1));
        }

        // ---------------------------------------------------------------- RT(): the ambience

        sealed class Loop { public AudioSource src; public double v = -1, g; }
        readonly Dictionary<string, Loop> loops = new Dictionary<string, Loop>();
        double creakT = 12, chatT = 25, rattleT = 18, ambT;

        Loop Gd(string n, double g)
        {
            if (loops.TryGetValue(n, out var l)) return l;
            if (!clips.TryGetValue(n, out var c)) return null;
            var src = Source(); src.clip = c[0]; src.loop = true; src.pitch = 1; src.panStereo = 0;
            src.time = (float)(rnd.NextDouble() * c[0].length); src.volume = (float)g * master; src.Play();
            return loops[n] = new Loop { src = src, g = g };
        }

        /// <summary>$f(): glide a loop's gain toward v with time constant tau (setTargetAtTime), ignoring tiny changes.</summary>
        void Glide(Loop l, double v, double tau, double dt)
        {
            if (l == null) return;
            if (!(Math.Abs(v - l.v) <= 5e-4 + .004 * l.v)) l.v = v;
            l.g += (l.v - l.g) * (1 - Math.Exp(-dt / tau));
            l.src.volume = Mathf.Clamp01((float)l.g * master);
        }

        /// <summary>Every frame (the old RT): rain by its amount, wind gusting, the low dread pad (softer in combat), the deep
        /// drone; now and then a creak, a far rattle or radio chatter around the listener when it is quiet.</summary>
        public void Ambient(double rain, bool combat, bool indoorNow, double dt)
        {
            if (!Ready) return;
            ambT += dt; double t = ambT, i = indoorNow ? .45 : 1;
            Glide(Gd("rain", 0), .12 * rain * i, .4, dt);
            double r = .075 + .04 * Math.Sin(t * .21) * Math.Sin(t * .07 + 1);
            Glide(Gd("wind", .1), r * i, 1.2, dt);
            Glide(Gd("dread", .1), (combat ? .07 : .15) * (.8 + .2 * Math.Sin(t * .13)), 2.5, dt);
            Glide(Gd("dreadDeep", 0), combat ? .025 : .11 * (.55 + .45 * Math.Sin(t * .045) * Math.Sin(t * .017 + .7)), 3.5, dt);
            if (listener == null) return;
            var L = listener();
            Vector3 Around(double rmin, double rspan, double up)
            {
                double c = rnd.NextDouble() * 6.283, h = rmin + rnd.NextDouble() * rspan;
                return MapRuntime.ToUnity(L.x + Math.Cos(c) * h, L.y + up, L.z + Math.Sin(c) * h);
            }
            creakT -= dt;
            if (creakT <= 0) { creakT = 14 + rnd.NextDouble() * 26; if (!combat) Play("creak", Around(14, 22, 1), .35 + rnd.NextDouble() * .3, O(maxD: 60, prio: 0, jit: .1)); }
            rattleT -= dt;
            if (rattleT <= 0) { rattleT = 22 + rnd.NextDouble() * 30; if (!combat && !indoorNow) Play("rattle", Around(16, 26, 2), .3 + rnd.NextDouble() * .25, O(maxD: 70, prio: 0, jit: .1)); }
            chatT -= dt;
            if (chatT <= 0) { chatT = 35 + rnd.NextDouble() * 45; if (!combat) Play("radioChatter", null, .26 + rnd.NextDouble() * .12, O(prio: 1, jit: .05)); }
        }

        /// <summary>Zf(): the blast shock — a ringing tinnitus (the old also closed a low-pass on the mix).</summary>
        void Shock(double n)
        {
            if (n <= .05) return;
            n = Math.Min(1, n);
            double t = AudioSettings.dspTime;
            if (t > tinnitusUntil - 1) Play("tinnitus", null, .25 + .6 * n, O(prio: 3, jit: .04));
            tinnitusUntil = t + 2 + n * 2;
        }
    }
}
