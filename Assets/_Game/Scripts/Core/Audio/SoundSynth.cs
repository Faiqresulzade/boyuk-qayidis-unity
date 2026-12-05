// T4.11 — the old game's sounds. The old game had no sound files: a Web Worker synthesised every sound at start-up from
// seeded noise, filters, decaying sines and a small reverb (worker in the old main.js, `j` table). This is that worker
// line for line: the same seed per sound / variant (e0), the same float32 storage between steps, the same JS rounding,
// so a sound here is the old sound (SoundParityTests compare against the worker run in node).
// Make(name, variant, rate) → mono samples at SampleRate(name, rate), already levelled like the old o0().
using System;
using System.Collections.Generic;

namespace BQ.Core.Audio
{
    public sealed class SoundSynth
    {
        public struct Def { public string Name; public int N, Sr; public bool Loop; public double Level; }

        int b = 44100;                       // the worker's current rate (b)

        // ---------------------------------------------------------------- the table (j, U0)

        static readonly Dictionary<string, double> Levels = new Dictionary<string, double>
        {
            {"rifleSup",.7},{"barrage",.85},{"debris",.55},{"radioChatter",.3},{"rattle",.4},{"dreadDeep",.8},{"rifle",.95},{"tailOpen",.6},
            {"tailCity",.6},{"tailHills",.6},{"rifleIn",.95},{"rifleNear",.95},{"rifleMid",.9},{"rifleFar",.8},{"mg",.95},{"mgMid",.9},{"sniper",.95},
            {"pistol",.62},{"rocket",.9},{"explosion",.98},{"explosionFar",.9},{"artillery",.9},{"cannon",.98},{"tinnitus",.3},{"whiz",.75},
            {"ricochet",.45},{"impactDirt",.5},{"impactStone",.5},{"impactMetal",.45},{"impactWood",.45},{"impactFlesh",.55},{"stepDirt",.3},
            {"stepGrass",.28},{"stepWood",.32},{"stepStone",.3},{"stepGravel",.32},{"stepMetal",.34},{"stepWater",.32},{"casingHard",.26},
            {"casingDirt",.3},{"casingWood",.24},{"leaves",.6},{"radioStatic",.5},{"breath",.4},{"heart",.55},{"hurt",.65},{"magOut",.42},
            {"magIn",.5},{"bolt",.5},{"click",.35},{"equip",.34},{"knife",.4},{"throw",.3},{"bounce",.45},{"smokePop",.5},{"hit",.32},
            {"hitHead",.38},{"kill",.3},{"ui",.22},{"seek",.2},{"lockTone",.26},{"pickup",.3},{"alert",.26},{"stage",.3},{"beep",.25},
            {"click2",.38},{"radio",.32},{"whistle",.55},{"farBurst",.8},{"creak",.4},{"wind",.6},{"rain",.9},{"dread",.75},{"fire",.6},
            {"engine",.8},{"heli",.85},{"droneBuzz",.7},
        };

        // name, variants, own rate cap (0 = the device rate), loop
        static readonly (string, int, int, bool)[] Rows =
        {
            ("rifle",4,0,false),("tailOpen",2,32000,false),("tailCity",2,32000,false),("tailHills",2,22050,false),("rifleNear",3,0,false),
            ("rifleMid",3,0,false),("rifleFar",3,22050,false),("mg",3,0,false),("rifleIn",2,0,false),("creak",3,0,false),("mgMid",2,0,false),
            ("sniper",2,0,false),("pistol",3,0,false),("rifleSup",3,0,false),("barrage",2,22050,false),("debris",3,0,false),
            ("radioChatter",3,22050,false),("rattle",3,0,false),("rocket",1,0,false),("explosion",3,0,false),("explosionFar",2,22050,false),
            ("artillery",2,22050,false),("cannon",1,0,false),("tinnitus",1,0,false),("whiz",4,0,false),("ricochet",3,0,false),
            ("impactDirt",3,0,false),("impactStone",3,0,false),("impactMetal",3,0,false),("impactWood",2,0,false),("impactFlesh",3,0,false),
            ("stepDirt",4,0,false),("stepGrass",4,0,false),("stepWood",4,0,false),("stepStone",3,0,false),("stepGravel",4,0,false),
            ("stepMetal",3,0,false),("stepWater",3,0,false),("casingHard",3,0,false),("casingDirt",3,0,false),("casingWood",2,0,false),
            ("breath",1,0,false),("heart",1,0,false),("hurt",3,0,false),("magOut",1,0,false),("magIn",1,0,false),("bolt",1,0,false),
            ("click",1,0,false),("equip",1,0,false),("knife",1,0,false),("throw",1,0,false),("bounce",2,0,false),("smokePop",1,0,false),
            ("hit",1,0,false),("hitHead",1,0,false),("kill",1,0,false),("ui",1,0,false),("pickup",1,0,false),("alert",1,0,false),
            ("stage",1,0,false),("beep",1,0,false),("seek",1,0,false),("lockTone",1,0,false),("click2",1,0,false),("radio",1,0,false),
            ("whistle",1,0,false),("farBurst",3,22050,false),("wind",1,22050,true),("rain",1,32000,true),("dread",1,22050,true),
            ("dreadDeep",1,22050,true),("fire",1,32000,true),("engine",1,22050,true),("heli",1,32000,true),("droneBuzz",1,32000,true),
            ("leaves",1,32000,true),("radioStatic",1,22050,true),
        };

        public static IEnumerable<Def> All()
        {
            foreach (var (n, c, sr, loop) in Rows) yield return new Def { Name = n, N = c, Sr = sr, Loop = loop, Level = Levels.TryGetValue(n, out var v) ? v : .8 };
        }

        static Def Find(string name) { foreach (var d in All()) if (d.Name == name) return d; throw new ArgumentException("no sound " + name); }

        /// <summary>Q(): the rate a sound is made at (its cap, if lower than the device rate).</summary>
        public static int SampleRate(string name, int rate) { var d = Find(name); return d.Sr != 0 && d.Sr < rate ? d.Sr : rate; }

        /// <summary>o0(name, variant): the samples, peak-normalised to the sound's level, one-shots with a 10 ms fade-out.</summary>
        public static float[] Make(string name, int variant, int rate)
        {
            var s = new SoundSynth { b = rate };
            var def = Find(name);
            var e = s.Gen(name, variant, 1);
            double a = 0;
            for (int i = 0; i < e.Length; i++) { double c = e[i] < 0 ? -e[i] : e[i]; if (c > a) a = c; }
            double k = a > 1e-5 ? def.Level / a : 0;
            for (int i = 0; i < e.Length; i++) e[i] = (float)(e[i] * k);
            if (!def.Loop) s.P(e, SampleRate(name, rate), .01);
            return e;
        }

        /// <summary>Y0(): seed from the name length and variant; the worker's rate set to the sound's own.</summary>
        float[] Gen(string name, int n, int o)
        {
            var r = E0(unchecked(o * 7919 + n * 104729 + name.Length * 31));
            int a = SampleRate(name, b), keep = b; b = a;
            try { return Pick(name, r, n, a); } finally { b = keep; }
        }

        float[] Pick(string name, Func<double> t, int n, int o)
        {
            switch (name)
            {
                case "rifle": return V(t, new Opt { cal = 1, mech = true, dry = true });
                case "tailOpen": return Zt(t, "open");
                case "tailCity": return Zt(t, "city");
                case "tailHills": return Zt(t, "hills");
                case "rifleNear": return V(t, new Opt { cal = 1, rt = 1.8 });
                case "rifleMid": return V(t, new Opt { dist = 1, cal = 1, rt = 2 });
                case "rifleFar": return V(t, new Opt { dist = 2, cal = 1, rt = 2.4, dur = 2.6 });
                case "mg": return V(t, new Opt { cal = 1.25, rt = 1.9 });
                case "rifleIn": return V(t, new Opt { cal = 1, mech = true, room = true });
                case "creak": return Q0(t);
                case "mgMid": return V(t, new Opt { dist = 1, cal = 1.25, rt = 2.2 });
                case "sniper": return V(t, new Opt { dist = 1, cal = 1.4, rt = 2.6, dur = 2.8 });
                case "pistol": return S0(t);
                case "rifleSup": return I0(t);
                case "barrage": return G0(t);
                case "debris": return B0(t);
                case "radioChatter": return N0(t);
                case "rattle": return T0(t);
                case "rocket": return C0(t);
                case "explosion": return J(t, new Opt());
                case "explosionFar": return J(t, new Opt { far = true });
                case "artillery": return J(t, new Opt { far = true, dur = 5 });
                case "cannon": return J(t, new Opt { dur = 3.5 });
                case "tinnitus": return L0(t);
                case "whiz": return H0w(t);
                case "ricochet": return F0r(t);
                case "impactDirt": return Y(t, "dirt");
                case "impactStone": return Y(t, "stone");
                case "impactMetal": return Y(t, "metal");
                case "impactWood": return Y(t, "wood");
                case "impactFlesh": return Y(t, "flesh");
                case "stepDirt": return K(t, "dirt");
                case "stepGrass": return K(t, "grass");
                case "stepWood": return K(t, "wood");
                case "stepStone": return K(t, "stone");
                case "stepGravel": return K(t, "gravel");
                case "stepMetal": return K(t, "metal");
                case "stepWater": return K(t, "water");
                case "casingHard": return Cs(t, "hard");
                case "casingDirt": return Cs(t, "dirt");
                case "casingWood": return Cs(t, "wood");
                case "breath": return P0b(t);
                case "heart": return M0(t);
                case "hurt": return U0h(t);
                case "magOut": return Gmo(t);
                case "magIn": return D0m(t);
                case "bolt": return M0b(t);
                case "click": return Wn(N(t, 3300, 1, .1, .006), .6);
                case "equip": return W0e(t);
                case "knife": return F0k(t);
                case "throw": return A0(t);
                case "bounce": return X0(t);
                case "smokePop": return B0s(t);
                case "hit": return P0h(t);
                case "hitHead": return Gt(new[] { new[] { 2100, 0, .25, 1 }, new[] { 3150, .005, .2, .4 } }, .3, false, .45);
                case "kill": return Gt(new[] { new[] { 880, 0, .2, .7 }, new[] { 1320, .06, .25, .6 } }, .35, false, .35);
                case "ui": return Gt(new[] { new double[] { 760, 0, .08, 1 } }, .12, true, .3);
                case "pickup": return Gt(new[] { new double[] { 660, 0, .25, 1 }, new double[] { 990, .08, .3, 1 } }, .45, false, .35);
                case "alert": return Gt(new[] { new double[] { 440, 0, .2, 1 }, new double[] { 330, .12, .25, 1 } }, .4, true, .3);
                case "stage": return Gt(new[] { new[] { 293.66, 0, 1, 1 }, new[] { 369.99, .11, 1, .9 }, new[] { 440, .22, 1, .8 }, new[] { 587.33, .33, 1.1, .8 } }, 1.6, true, .35);
                case "beep": return Gt(new[] { new double[] { 1320, 0, .1, 1 } }, .15, false, .3);
                case "seek": return Gt(new[] { new double[] { 880, 0, .06, 1 } }, .08, true, .3);
                case "lockTone": return Gt(new[] { new double[] { 1760, 0, .11, 1 }, new double[] { 1760, .13, .11, 1 } }, .26, false, .3);
                case "click2": return Wn(N(t, 2800, 1, .08, .005), .5);
                case "radio": return Z0(t);
                case "whistle": return E0w(t);
                case "farBurst": return H0(t, n);
                case "wind": return V0w(t, o);
                case "rain": return S0r(t, o);
                case "dread": return L0d(t, o);
                case "dreadDeep": return V0d(t, o);
                case "fire": return D0f(t, o);
                case "engine": return C0e(t, o);
                case "heli": return O0(t, o);
                case "droneBuzz": return W0d(t, o);
                case "leaves": return K0(t, o);
                case "radioStatic": return I0s(t, o);
            }
            throw new ArgumentException(name);
        }

        // ---------------------------------------------------------------- primitives

        /// <summary>e0: the old seeded generator (mulberry32-like), uniform [0, 1).</summary>
        static Func<double> E0(int t)
        {
            return () =>
            {
                unchecked
                {
                    t |= 0; t = t + 1831565813;
                    int n = (t ^ (int)((uint)t >> 15)) * (1 | t);
                    n = (n + (n ^ (int)((uint)n >> 7)) * (61 | n)) ^ n;
                    return (uint)(n ^ (int)((uint)n >> 14)) / 4294967296.0;
                }
            };
        }

        static double JsRound(double x) => Math.Floor(x + .5);
        static int Ln(double t, double n) => (int)Math.Max(1, JsRound(t * n));                    // l()
        static double R0(double t, double n, double o) => t < n ? n : t > o ? o : t;
        static float[] Copy(float[] a) => (float[])a.Clone();

        static float[] Dn(int t, Func<double> n) { var o = new float[t]; for (int e = 0; e < t; e++) o[e] = (float)(n() * 2 - 1); return o; }   // d()

        static float[] Bp(int t, Func<double> n)                                                // B(): pink noise
        {
            var o = new float[t]; double e = 0, r = 0, a = 0, s = 0, i = 0, c = 0, p = 0;
            for (int f = 0; f < t; f++)
            {
                double M = n() * 2 - 1;
                e = .99886 * e + M * .0555179; r = .99332 * r + M * .0750759; a = .969 * a + M * .153852; s = .8665 * s + M * .3104856;
                i = .55 * i + M * .5329522; c = -.7616 * c - M * .016898;
                o[f] = (float)((e + r + a + s + i + c + p + M * .5362) * .11); p = M * .115926;
            }
            return o;
        }

        /// <summary>C(): a state-variable filter; cutoff fixed or a function of time re-read every 32 samples.</summary>
        static float[] Cf(float[] t, string n, Func<double, double> fo, double fixedF, double e, double r)
        {
            double i = 0, c = 0, p, f = 1 / e, M = 0, g = 0, F = 0; bool A = fo != null;
            void m(double x) { p = Math.Tan(Math.PI * R0(x, 10, r * .45) / r); M = 1 / (1 + p * (p + f)); g = p * M; F = p * g; }
            if (!A) m(fixedF);
            for (int x = 0; x < t.Length; x++)
            {
                if (A && (x & 31) == 0) m(fo(x / r));
                double I = t[x], S = I - c, O = M * i + g * S, q = c + g * i + F * S;
                i = 2 * O - i; c = 2 * q - c;
                t[x] = (float)(n == "lp" ? q : n == "bp" ? O * f : n == "hp" ? I - f * O - q : I - f * O);
            }
            return t;
        }
        static float[] Lp(float[] t, double n, double o, double e = .707) => Cf(t, "lp", null, n, e, o);   // y
        static float[] Hp(float[] t, double n, double o, double e = .707) => Cf(t, "hp", null, n, e, o);   // v
        static float[] Bpf(float[] t, double n, double o, double e = 1) => Cf(t, "bp", null, n, e, o);     // k

        static float[] U(float[] t, double n, Func<double, double> o, int e = 0)                 // u(): envelope by time
        {
            for (int r = e; r < t.Length; r++) t[r] = (float)(t[r] * o((r - e) / n));
            return t;
        }

        static Func<double, double> W(double t, double n, double o = 0, double e = 0) =>
            r => r < t ? r / t : (1 - e) * Math.Exp(-(r - t) / n) + (o != 0 ? e * Math.Exp(-(r - t) / o) : 0);

        static float[] Hm(float[] t, float[] n, double o = 1, int e = 0)                         // h(): mix in at offset
        {
            for (int r = 0; r < n.Length && r + e < t.Length; r++) if (r + e >= 0) t[r + e] = (float)(t[r + e] + n[r] * o);
            return t;
        }

        static float[] Dt(float[] t, double n = 2, double o = 0)                                // D(): tanh saturation
        {
            double e = Math.Tanh(n);
            for (int r = 0; r < t.Length; r++) t[r] = (float)(Math.Tanh((t[r] + o) * n) / e - (o != 0 ? Math.Tanh(o * n) / e : 0));
            return t;
        }

        static float[] Wn(float[] t, double n = .95)                                            // w(): normalise peak
        {
            double o = 0;
            for (int e = 0; e < t.Length; e++) { double r = t[e] < 0 ? -t[e] : t[e]; if (r > o) o = r; }
            if (o > 1e-6) { double e = n / o; for (int r = 0; r < t.Length; r++) t[r] = (float)(t[r] * e); }
            return t;
        }

        float[] P(float[] t, double n, double o = .03)                                          // P(): fade out
        {
            int e = Math.Min(t.Length, Ln(o, n));
            for (int r = 0; r < e; r++) t[t.Length - 1 - r] = (float)(t[t.Length - 1 - r] * ((double)r / e));
            return t;
        }

        static float[] T0(float[] t, double n, double o = .002)                                 // t0(): fade in
        {
            int e = Math.Min(t.Length, Ln(o, n));
            for (int r = 0; r < e; r++) t[r] = (float)(t[r] * ((double)r / e));
            return t;
        }

        static float[] L(float[] t, double n, double o, double e, double r, int a = 0, double s = 0)   // L(): decaying sine
        {
            double i = 0;
            for (int c = 0; c + a < t.Length; c++)
            {
                double p = c / n, f = Math.Exp(-p / r);
                if (f < 1e-4) break;
                double M = s != 0 ? o + (s - o) * Math.Min(1, p / (r * 3)) : o;
                i += 2 * Math.PI * M / n; t[c + a] = (float)(t[c + a] + Math.Sin(i) * e * f);
            }
            return t;
        }

        static float[] E(float[] t, double n, double o, double e, int r = 0)                    // E(): click ramp
        {
            int a = Math.Max(2, Ln(e / 1e3, n));
            for (int s = 0; s < a && s + r < t.Length; s++) t[s + r] = (float)(t[s + r] + o * (1 - 2.0 * s / a));
            return t;
        }

        struct HOpt { public double rt, damp, pre, size; public int len; }

        static float[] H(float[] t, double n, HOpt o)                                           // H(): 8-line feedback reverb
        {
            double e = o.rt != 0 ? o.rt : 1.6, r = o.damp != 0 ? o.damp : .35, p = o.size != 0 ? o.size : 1;
            int a = Ln(o.pre != 0 ? o.pre : .012, n), s = o.len != 0 ? o.len : t.Length, i = t.Length;
            var c = new float[s];
            int[] baseLen = { 1031, 1327, 1523, 1871, 2153, 2473, 2797, 3229 };
            var f = new int[8]; var M = new float[8][]; var g = new int[8]; var F = new float[8]; var A = new double[8]; var m = new float[8];
            for (int z = 0; z < 8; z++) { f[z] = (int)JsRound(baseLen[z] * p * (n / 44100)); M[z] = new float[f[z]]; A[z] = Math.Pow(10, -3.0 * f[z] / (e * n)); }
            for (int x = 0; x < s; x++)
            {
                double I = x >= a && x - a < i ? t[x - a] : 0, S = 0;
                for (int z = 0; z < 8; z++)
                {
                    double X = M[z][g[z]];
                    F[z] = (float)(F[z] + (X - F[z]) * (1 - r)); m[z] = (float)(F[z] * A[z]); S += m[z];
                }
                double O = 2.0 / 8 * S, q = 0;
                for (int z = 0; z < 8; z++)
                {
                    double X = m[z] - O + I * ((z & 1) != 0 ? -.35 : .35);
                    M[z][g[z]] = (float)X; if (++g[z] >= f[z]) g[z] = 0;
                    q += m[z] * ((z & 2) != 0 ? -1 : 1);
                }
                c[x] = (float)(q * .3);
            }
            return c;
        }

        static float[] Ue(float[] t, double n, double[][] o, int e)                             // U(): echo taps
        {
            var r = new float[e];
            double[][] taps = { new[] { -.5, .35 }, new[] { -.15, .6 }, new[] { .2, .5 }, new[] { .55, .3 }, new[] { 1, .18 } };
            foreach (var q in o)
            {
                double a = q[0], s = q[1], i = q[2];
                var c = Lp(Copy(t), i, n);
                if (a < .05) { Hm(r, c, s, Ln(a, n)); continue; }
                double p = a * .06;
                foreach (var fm in taps) Hm(r, c, s * fm[1] * .75, Ln(a + fm[0] * p, n));
            }
            return r;
        }

        static float[] Th(float[] t, double n, double o, double e, int r = 0, double a = 1.6)   // _(): thump
        {
            double s = e / 1e3; int i = Ln(s * 8, n);
            for (int c = 0; c < i && c + r < t.Length; c++) { double p = c / n / s; t[c + r] = (float)(t[c + r] + o * (1 - p) * Math.Exp(-a * p)); }
            return t;
        }

        static float[] Tx(float[] t, double n, double o = .5)                                   // T(): loop crossfade
        {
            int e = Ln(o, n), r = t.Length - e; var a = new float[r];
            for (int s = 0; s < r; s++) a[s] = t[s];
            for (int s = 0; s < e; s++) { double i = (double)s / e; a[s] = (float)(t[s] * i + t[r + s] * (1 - i)); }
            return a;
        }

        // ---------------------------------------------------------------- guns

        struct Opt { public double dist, cal, rt, dur; public bool mech, dry, room, far; }

        float[] N0g(Func<double> t, Opt n, double o)                                            // n0(): the shot body
        {
            int e = b; double r = n.dist, a = n.cal != 0 ? n.cal : 1;
            const double crack = .8, blast = 1.4, body = 4, punch = .7, sub = 1.6, mech = 1;
            int i = Ln(.4, e); var c = new float[i]; var p = Dn(i, t); var f = new float[i];
            Th(f, e, 1, (.32 + .22 * a) * o, 0, 1.4);
            Th(f, e, .55, (.45 + .3 * a) * o, Ln(.0012 + t() * .0014, e), 1.4);
            if (r == 0) E(f, e, .5 * a, .28 + t() * .12, Ln(2e-4, e));
            Hp(f, 120, e); Hm(c, f, 2.2 * blast);
            var M = Hp(Copy(p), 2500 * o, e);
            U(M, e, W(2e-4, .0035 * a, .018, .12)); Hm(c, M, (r == 0 ? 1 : .3) * crack);
            var g = Bpf(Copy(p), 1100 * o, e, .7);
            U(g, e, W(3e-4, .01 * a, .045, .2));
            var F = Bpf(Copy(p), 420 * o, e, .9);
            U(F, e, W(5e-4, .018 * a, .06, .25)); Hm(c, g, .9 * body); Hm(c, F, 1.25 * body);
            {
                int m = Ln(.08, e); var x = new float[m]; double I = 0;
                for (int S = 0; S < m; S++)
                {
                    double O = (double)S / e, q = (140 + 70 * Math.Exp(-O / .01)) * o / Math.Sqrt(a);
                    I += 2 * Math.PI * q / e; x[S] = (float)(Math.Sin(I) * Math.Exp(-O / (.016 * a)) * Math.Min(1, O / .001));
                }
                Dt(x, 2.6); Hm(c, x, punch);
            }
            var A = Lp(Copy(p), 260, e, .8);
            U(A, e, W(8e-4, .02 * a, .07, .15)); Hm(c, A, .9 * sub * a);
            {
                int m = Ln(.07, e); double x = 0;
                for (int I = 0; I < m; I++)
                {
                    double S = (double)I / e;
                    x += 2 * Math.PI * (48 + 12 * Math.Exp(-S / .01)) * o / e;
                    c[I] = (float)(c[I] + Math.Sin(x) * Math.Exp(-S / .014) * Math.Min(1, S / .002) * sub * a);
                }
            }
            Dt(c, 1.9); Hp(c, 32, e);
            if (r == 1) { Lp(c, 3600, e); Lp(c, 5e3, e); }
            if (r == 2) { Lp(c, 900, e); Lp(c, 1300, e); }
            if (n.mech)
            {
                var m = N(t, 3600 * o, .09, .03, .004);
                Hm(c, m, mech, 0);
                int x = Ln(.026 + t() * .005, e), I = Ln(.072 + t() * .008, e);
                foreach (var q in new[] { new[] { 2950, .06, .012 }, new[] { 4370, .04, .009 }, new[] { 6610, .028, .006 }, new[] { 1720, .05, .02 } }) L(c, e, q[0] * o, q[1] * mech, q[2], x);
                foreach (var q in new[] { new[] { 2380, .05, .014 }, new[] { 3720, .035, .01 }, new[] { 1260, .04, .02 } }) L(c, e, q[0] * o, q[1] * mech, q[2], I);
                var S = Hp(Dn(Ln(.01, e), t), 3e3, e);
                U(S, e, O => Math.Exp(-O / .002)); Hm(c, S, .12 * mech, x); Hm(c, S, .09 * mech, I);
            }
            return P(c, e, .05);
        }

        float[] V(Func<double> t, Opt o)
        {
            int e = b; double r = o.dist; bool a = o.room; double s = .93 + t() * .14;
            var i = N0g(t, o, s);
            if (o.dry)
            {
                var A = Copy(i);
                Hm(A, Ue(i, e, new[] { new[] { .004 + t() * .002, .18, 3e3 }, new[] { .011 + t() * .004, .12, 2200 } }, A.Length), 1);
                Wn(A, 1); Dt(A, 2.2); return Wn(P(A, e, .06), .97);
            }
            double c = o.dur != 0 ? o.dur : a ? 1 : r != 0 ? 2.2 : 1.7; int p = Ln(c, e); var f = new float[p];
            Hm(f, i, r == 2 ? .5 : 1);
            var M = Copy(i);
            if (a)
            {
                Lp(M, 4500, e);
                Hm(f, Ue(i, e, new[] { new[] { .004 + t() * .002, .7, 5e3 }, new[] { .009 + t() * .003, .55, 3500 }, new[] { .015, .4, 2500 }, new[] { .022, .3, 2e3 } }, p), 1);
                Hm(f, H(M, e, new HOpt { rt = .55, damp = .25, pre = .003, size = .32, len = p }), 1.6);
                Dt(f, 1.4); return Wn(P(f, e, .2), .97);
            }
            Lp(M, r == 2 ? 1100 : 2600, e);
            var g = H(M, e, new HOpt { rt = (o.rt != 0 ? o.rt : 1.7) * (r != 0 ? 1.25 : 1), damp = .45 + r * .12, pre = .02 + r * .03, size = 1.15, len = p });
            Hm(f, g, r == 0 ? .7 : r == 1 ? 1.2 : 1.6);
            var F = new[] { new[] { .06 + t() * .04, .3, 2400 }, new[] { .14 + t() * .08, .22, 1600 }, new[] { .3 + t() * .15, .16, 1e3 }, new[] { .55 + t() * .3, .12, 650 }, new[] { .9 + t() * .4, .08, 450 } };
            Hm(f, Ue(i, e, F, p), r != 0 ? 1.3 : 1);
            Wn(f, 1); Dt(f, r == 2 ? 1.6 : 2.4); return Wn(P(f, e, .25), .97);
        }

        float[] Zt(Func<double> t, string n)                                                     // Z(): the tail of a shot
        {
            int o = b; double e = .95 + t() * .1; var r = N0g(t, new Opt { cal = 1 }, e);
            double a = n == "hills" ? 2.6 : n == "city" ? 1.3 : 1.8; int s = Ln(a, o); var i = new float[s];
            var c = Lp(Copy(r), n == "city" ? 3400 : 2400, o);
            if (n == "city")
            {
                var p = new List<double[]>();
                for (int f = 0; f < 7; f++) p.Add(new[] { .008 + f * .006 + t() * .005, .32 * Math.Pow(.82, f), 3800 - f * 300 });
                p.Add(new[] { .09 + t() * .04, .2, 2e3 }); p.Add(new[] { .17 + t() * .06, .14, 1400 });
                Hm(i, Ue(r, o, p.ToArray(), s), 1);
                Hm(i, H(c, o, new HOpt { rt = 1.1, damp = .35, pre = .01, size = .7, len = s }), 1);
            }
            else if (n == "hills")
            {
                Hm(i, H(c, o, new HOpt { rt = 2.6, damp = .55, pre = .035, size = 1.5, len = s }), 1.1);
                Hm(i, Ue(r, o, new[] { new[] { .32 + t() * .12, .34, 1100 }, new[] { .7 + t() * .25, .28, 800 }, new[] { 1.15 + t() * .3, .2, 600 }, new[] { 1.6 + t() * .3, .13, 450 } }, s), 1.3);
            }
            else
            {
                Hm(i, H(c, o, new HOpt { rt = 1.6, damp = .45, pre = .02, size = 1.15, len = s }), .9);
                Hm(i, Ue(r, o, new[] { new[] { .06 + t() * .04, .26, 2400 }, new[] { .16 + t() * .08, .2, 1600 }, new[] { .34 + t() * .15, .15, 1e3 }, new[] { .6 + t() * .3, .1, 650 } }, s), 1);
            }
            T0(i, o, .004); return Wn(P(i, o, .3), .95);
        }

        float[] S0(Func<double> t)                                                               // s0(): pistol
        {
            int n = b; var o = new float[Ln(.5, n)]; var e = Dn(Ln(.1, n), t);
            var r = Bpf(Copy(e), 1100 + t() * 200, n, .7);
            U(r, n, W(8e-4, .018, .05, .2)); Hm(o, r, 1.5);
            var a = Bpf(e, 520 + t() * 80, n, .9);
            U(a, n, W(8e-4, .02, .05, .2)); Hm(o, a, 1.6);
            var s = new float[Ln(.06, n)];
            { double c = 0; for (int p = 0; p < s.Length; p++) { double f = (double)p / n; c += 2 * Math.PI * (140 - 60 * f / .06) / n; s[p] = (float)(Math.Sin(c) * Math.Exp(-f / .015)); } }
            Hm(o, s, .6);
            foreach (var q in new[] { new[] { .012, 3800 }, new[] { .05, 2900 } })
            {
                double c = q[0], p = q[1];
                L(o, n, p, .12, .008, Ln(c, n));
                var f = Hp(Dn(Ln(.008, n), t), 2500, n);
                U(f, n, M => Math.Exp(-M / .0015)); Hm(o, f, .25, Ln(c, n));
            }
            Dt(o, 1.6);
            var i = H(Lp(Copy(o), 2500, n), n, new HOpt { rt = .6, damp = .5, size = .6 });
            Hm(o, i, .25); return Wn(P(o, n, .08), .9);
        }

        float[] I0(Func<double> t)                                                               // i0(): suppressed rifle
        {
            int n = b; var o = new float[Ln(1.2, n)]; var e = new float[Ln(.35, n)]; double r = .94 + t() * .12;
            Th(e, n, .42, 1.7 * r);
            var a = Dn(e.Length, t); var s = Bpf(Copy(a), 720 * r, n, .7);
            U(s, n, W(6e-4, .012, .05, .15)); Hm(e, s, .9);
            var i = Lp(Copy(a), 260, n);
            U(i, n, W(.001, .02, .06, .2)); Hm(e, i, 1.25); E(e, n, .33, .28, Ln(4e-4, n));
            int c = Ln(.028 + t() * .006, n);
            foreach (var q in new[] { new[] { 2950, .07, .012 }, new[] { 4370, .05, .009 }, new[] { 6610, .035, .006 }, new[] { 1720, .06, .02 } }) L(e, n, q[0] * r, q[1], q[2], c);
            var p = Hp(Dn(Ln(.012, n), t), 2800, n);
            U(p, n, f => Math.Exp(-f / .0025)); Hm(e, p, .16, c); Dt(e, 1.5); Hp(e, 40, n); P(e, n, .04); Hm(o, e, 1);
            Hm(o, H(Lp(Copy(e), 1800, n), n, new HOpt { rt = 1.2, damp = .5, pre = .02, size = 1.1, len = o.Length }), .45);
            return Wn(P(o, n, .15), .9);
        }

        float[] C0(Func<double> t)                                                               // c0(): rocket
        {
            int n = b; var o = new float[Ln(2.2, n)];
            E(o, n, .8, 1.2);
            var e = Dn(Ln(.3, n), t);
            Lp(e, 1800, n); U(e, n, W(.001, .04, .15, .3)); Hm(o, e, 1.6);
            var r = new float[Ln(.3, n)];
            { double s = 0; for (int i = 0; i < r.Length; i++) { double c = (double)i / n; s += 2 * Math.PI * (60 - 25 * Math.Min(1, c / .2)) / n; r[i] = (float)(Math.Sin(s) * Math.Exp(-c / .08)); } }
            Hm(o, r, 1.3);
            var a = Dn(Ln(1.6, n), t);
            Cf(a, "bp", s => 1800 - 1100 * Math.Min(1, s / 1.4), 0, .9, n);
            U(a, n, s => Math.Min(1, s / .03) * Math.Exp(-s / .55)); Hm(o, a, .9, Ln(.02, n)); Dt(o, 2.4);
            Hm(o, H(Lp(Copy(o), 1800, n), n, new HOpt { rt = 2, damp = .5, size = 1.2 }), .7);
            return Wn(P(o, n, .3), .97);
        }

        float[] J(Func<double> t, Opt o)                                                         // J(): explosion
        {
            int e = b; bool r = o.far; double a = o.dur != 0 ? o.dur : r ? 4.5 : 3.8; int s = Ln(a, e);
            var i = new float[s]; var c = new float[Ln(2.3, e)]; var p = Dn(Ln(2, e), t);
            Cf(p, "lp", g => (r ? 650 : 3e3) * Math.Exp(-g / .3) + 140, 0, .8, e);
            U(p, e, W(.003, .11, .55, .35)); Dt(p, 2.2); Hm(c, p, 1);
            var f = new float[c.Length];
            Th(f, e, 1, (r ? 9 : 5.5) + t() * 2.5, 0, 1.3);
            Th(f, e, .5, (r ? 11 : 7) + t() * 2, Ln(.006 + t() * .006, e), 1.3);
            if (r) { Lp(f, 300, e); Lp(f, 420, e); }
            Hm(c, f, r ? 1.6 : 1.1);
            {
                double g = 0;
                for (int F = 0; F < Ln(.5, e); F++)
                {
                    double A = (double)F / e, m = 28 + 22 * Math.Exp(-A / .06);
                    g += 2 * Math.PI * m / e; c[F] = (float)(c[F] + Math.Sin(g) * Math.Exp(-A / .07) * .7 * Math.Min(1, A / .004));
                }
            }
            if (!r)
            {
                var g = new float[c.Length];
                for (int A = 0; A < 80; A++)
                {
                    double m = .15 + Math.Pow(t(), 1.7) * 1.9; int x = Ln(m, e), I = Ln(.004 + t() * .01, e); var S = Dn(I, t);
                    Bpf(S, 900 + t() * 3500, e, 1.5); U(S, e, O => Math.Exp(-O / .003)); Hm(g, S, (.05 + t() * .12) * Math.Exp(-m / 1.2), x);
                }
                var F = Dn(Ln(2, e), t);
                Hp(F, 1500, e); U(F, e, A => (A < .2 ? A / .2 : Math.Exp(-(A - .2) / .6)) * .08); Hm(g, F, 1, Ln(.15, e)); Hm(c, g, 1);
            }
            Hp(c, 22, e); P(c, e, .3); Hm(i, c, r ? .7 : 1);
            var M = Lp(Copy(c), r ? 500 : 900, e);
            Hm(i, H(M, e, new HOpt { rt = r ? 3.6 : 3, damp = .6, pre = .04, size = 1.6, len = s }), r ? 2.2 : 1.4);
            Hm(i, Ue(Lp(Copy(c), 400, e), e, new[] { new[] { .35 + t() * .2, .35, 380 }, new[] { .8 + t() * .4, .28, 300 }, new[] { 1.5 + t() * .5, .2, 240 } }, s), 1);
            Wn(i, 1); Dt(i, r ? 1.5 : 2); return Wn(P(i, e, .5), .98);
        }

        float[] L0(Func<double> t)                                                               // l0(): tinnitus
        {
            int n = b; var o = new float[Ln(4.5, n)];
            L(o, n, 3720, .5, 1.6); L(o, n, 3790, .35, 1.3);
            var e = Bp(o.Length, t);
            Hp(e, 2500, n); U(e, n, r => .05 * Math.Exp(-r / 1.2)); Hm(o, e, 1); T0(o, n, .15);
            return Wn(P(o, n, .6), .6);
        }

        float[] H0w(Func<double> t)                                                              // h0(): whiz
        {
            int o = b; var e = new float[Ln(.45, o)];
            E(e, o, 1, .5 + t() * .3);
            var r = Dn(Ln(.25, o), t);
            Cf(r, "bp", a => 5200 - 3800 * Math.Min(1, a / .15), 0, 4, o);
            U(r, o, a => Math.Min(1, a / .004) * Math.Exp(-a / .06)); Hm(e, r, .6, Ln(.002, o)); Hp(e, 600, o);
            Hm(e, H(Lp(Copy(e), 4e3, o), o, new HOpt { rt = .5, damp = .4, size = .5 }), .25);
            return Wn(P(e, o, .05), .9);
        }

        float[] F0r(Func<double> t)                                                              // f0(): ricochet
        {
            int n = b, o = Ln(.55, n); var e = new float[o];
            var r = Hp(Dn(Ln(.012, n), t), 1800, n);
            U(r, n, F => Math.Exp(-F / .0025)); Hm(e, r, .7);
            double a = 2300 + t() * 1500, s = 700 + t() * 500; int i = Ln(.45, n); double c = 35 + t() * 50;
            Func<double, double> p = F => a + (s - a) * Math.Min(1, F / .42);
            var f = Dn(i, t);
            Cf(f, "bp", p, 0, 14, n);
            double M = 0; int g = Ln(.003, n);
            for (int F = 0; F < i; F++)
            {
                double A = (double)F / n, m = Math.Exp(-A / .13) * Math.Min(1, A / .006) * (1 - A / .45), x = .55 + .45 * Math.Sin(2 * Math.PI * c * A + Math.Sin(A * 31) * 2);
                M += 2 * Math.PI * p(A) / n;
                if (F + g < e.Length) e[F + g] = (float)(e[F + g] + (f[F] * 2.2 + Math.Sin(M) * .25) * m * x);
            }
            Hm(e, H(Lp(Copy(e), 4e3, n), n, new HOpt { rt = .6, damp = .4, size = .6 }), .2);
            return Wn(P(e, n, .05), .75);
        }

        // ---------------------------------------------------------------- impacts, steps, casings

        float[] Y(Func<double> t, string n)
        {
            int o = b; var e = new float[Ln(.35, o)]; var r = Dn(Ln(.25, o), t);
            if (n == "dirt")
            {
                var a = Lp(Copy(r), 600, o); U(a, o, W(5e-4, .012, .05, .3)); Hm(e, a, 1.6);
                var s = Bpf(Copy(r), 2400, o, .8); U(s, o, i => Math.Exp(-i / .03)); Hm(e, s, .5, Ln(.004, o));
            }
            else if (n == "stone")
            {
                E(e, o, .7, .25);
                var a = Bpf(Copy(r), 1800, o, 1.2); U(a, o, W(3e-4, .006, .03, .2)); Hm(e, a, 1.2);
                for (int s = 0; s < 6; s++)
                {
                    int i = Ln(.01 + t() * .12, o); var c = Bpf(Dn(Ln(.006, o), t), 2500 + t() * 3e3, o, 2);
                    U(c, o, p => Math.Exp(-p / .002)); Hm(e, c, .15 * t(), i);
                }
            }
            else if (n == "metal")
            {
                E(e, o, .6, .2);
                foreach (var q in new[] { new[] { 1830, .4, .05 }, new[] { 2710, .3, .04 }, new[] { 4120, .2, .03 }, new[] { 920, .25, .07 } }) L(e, o, q[0] * (.9 + t() * .2), q[1], q[2]);
            }
            else if (n == "wood")
            {
                foreach (var q in new[] { new[] { 420, .6, .02 }, new[] { 860, .35, .015 }, new[] { 1600, .2, .01 } }) L(e, o, q[0] * (.9 + t() * .2), q[1], q[2]);
                var a = Bpf(Copy(r), 1500, o, 1); U(a, o, s => Math.Exp(-s / .01)); Hm(e, a, .6);
            }
            else
            {
                var a = Lp(Copy(r), 450, o); U(a, o, W(.001, .02, .06, .2)); Hm(e, a, 1.8); L(e, o, 95, .5, .03);
            }
            Dt(e, 1.5); return Wn(P(e, o, .04), .85);
        }

        float[] K(Func<double> t, string n)
        {
            int o = b; var e = new float[Ln(.28, o)]; var r = Dn(Ln(.06, o), t);
            if (n == "wood")
            {
                Lp(r, 900, o); U(r, o, a => Math.Exp(-a / .012)); Hm(e, r, .8);
                L(e, o, 160 + t() * 40, .5, .03); L(e, o, 330 + t() * 60, .2, .02);
                if (t() < .4) L(e, o, 700 + t() * 300, .06, .08, Ln(.02, o));
            }
            else if (n == "stone")
            {
                Lp(r, 2500, o); U(r, o, s => Math.Exp(-s / .008)); Hm(e, r, 1);
                var a = Hp(Dn(Ln(.08, o), t), 2500, o); U(a, o, s => Math.Exp(-s / .02)); Hm(e, a, .25, Ln(.01, o));
            }
            else if (n == "metal")
            {
                Lp(r, 1200, o); U(r, o, a => Math.Exp(-a / .01)); Hm(e, r, .9);
                foreach (var q in new[] { new[] { 310, .35, .05 }, new[] { 742, .2, .04 }, new[] { 1390, .12, .03 }, new[] { 2210, .06, .02 } }) L(e, o, q[0] * (.92 + t() * .16), q[1], q[2]);
            }
            else if (n == "water")
            {
                var a = Dn(Ln(.22, o), t);
                Cf(a, "bp", s => 900 + 2200 * Math.Min(1, s / .08), 0, .9, o);
                U(a, o, s => Math.Min(1, s / .012) * Math.Exp(-s / .07)); Hm(e, a, 1);
                for (int s = 0; s < 6; s++) { int i = Ln(.04 + t() * .16, o); double f0 = 900 + t() * 1400, amp = .08 * t(); L(e, o, f0, amp, .012, i, 1600 + t() * 1800); }
                Lp(r, 300, o); U(r, o, s => Math.Exp(-s / .02)); Hm(e, r, .6);
            }
            else if (n == "gravel")
            {
                Lp(r, 900, o); U(r, o, a => Math.Exp(-a / .012)); Hm(e, r, .9);
                for (int a = 0; a < 34; a++)
                {
                    int s = Ln(.004 + Math.Pow(t(), 1.6) * .14, o); var i = Dn(Ln(.003 + t() * .004, o), t);
                    Bpf(i, 1800 + t() * 4200, o, 2); U(i, o, c => Math.Exp(-c / .0015)); Hm(e, i, .26 * (.3 + t()), s);
                }
            }
            else
            {
                Lp(r, 500, o); U(r, o, a => Math.Exp(-a / .018)); Hm(e, r, 1.1);
                for (int a = 0; a < (n == "grass" ? 10 : 22); a++)
                {
                    int s = Ln(.005 + t() * .11, o); var i = Dn(Ln(.004 + t() * .006, o), t);
                    Bpf(i, n == "grass" ? 2500 + t() * 2500 : 1500 + t() * 3500, o, 1.5); U(i, o, c => Math.Exp(-c / .002)); Hm(e, i, (n == "grass" ? .12 : .2) * (.4 + t()), s);
                }
                if (n == "grass") { var a = Bpf(Dn(Ln(.15, o), t), 3500, o, .7); U(a, o, s => Math.Sin(Math.PI * Math.Min(1, s / .15)) * .15); Hm(e, a, 1, Ln(.01, o)); }
            }
            if (t() < .5) { var a = Bpf(Dn(Ln(.04, o), t), 3200, o, 3); U(a, o, s => Math.Exp(-s / .008)); Hm(e, a, .06, Ln(.03 + t() * .05, o)); }
            return Wn(P(e, o, .03), .8);
        }

        float[] Cs(Func<double> t, string n)                                                     // $(): casing
        {
            int o = b; var e = new float[Ln(.5, o)]; bool r = n == "hard", a = n == "wood";
            double[][] s = { new[] { 3150, 1, .05 }, new[] { 5480, .6, .035 }, new[] { 8120, .35, .022 }, new[] { 10900, .15, .015 } };
            double[][] i = r ? new[] { new double[] { 0, 1 }, new[] { .085 + t() * .03, .55 }, new[] { .15 + t() * .03, .33 }, new[] { .19 + t() * .03, .2 }, new[] { .215 + t() * .02, .12 } }
                : a ? new[] { new double[] { 0, 1 }, new[] { .07 + t() * .03, .4 }, new[] { .12 + t() * .02, .18 } }
                : new[] { new double[] { 0, 1 }, new[] { .06 + t() * .03, .3 } };
            double c = .94 + t() * .12, p = r ? 1 : a ? .45 : .16, f = r ? 1 : a ? .5 : .25;
            foreach (var q in i)
            {
                double M = q[0], g = q[1]; int F = Ln(M, o); var A = Dn(Ln(.004, o), t);
                Hp(A, r ? 2500 : 900, o); U(A, o, m => Math.Exp(-m / 8e-4)); Hm(e, A, g * (r ? .5 : .9), F);
                foreach (var z in s)
                    if (z[0] * c < o * .45) { double fr = z[0] * c * (.98 + t() * .04), am = z[1] * g * p * (.6 + t() * .5); L(e, o, fr, am, z[2] * f, F); }
                if (a) L(e, o, 620 * (.9 + t() * .2), .35 * g, .012, F);
                if (!r && !a) { var m = Lp(Dn(Ln(.02, o), t), 700, o); U(m, o, x => Math.Exp(-x / .005)); Hm(e, m, .8 * g, F); }
            }
            if (r)
            {
                int M = Ln(.24, o); var g = Dn(Ln(.18, o), t);
                Bpf(g, 6200, o, 3); U(g, o, F => Math.Min(1, F / .01) * Math.Exp(-F / .06) * (.6 + .4 * Math.Sin(F * 190))); Hm(e, g, .12, M);
            }
            return Wn(P(e, o, .04), .8);
        }

        // ---------------------------------------------------------------- body, gear

        float[] P0b(Func<double> t)                                                              // p0(): breath
        {
            int n = b; double o = 1.5; var e = new float[Ln(o, n)];
            void r(double a, double s, double i, double c, double p)
            {
                var f = Dn(Ln(s, n), t); var M = Copy(f);
                Bpf(f, i, n, 3); Bpf(M, c, n, 4);
                for (int g = 0; g < f.Length; g++) f[g] = (float)(f[g] * .7 + M[g] * .5);
                U(f, n, g => Math.Pow(Math.Sin(Math.PI * Math.Min(1, g / s)), 1.5) * p); Hm(e, f, 1, Ln(a, n));
            }
            r(.02, .5, 900, 2600, .6); r(.62, .62, 650, 1700, .85);
            Lp(e, 4e3, n); return Wn(e, .7);
        }

        float[] M0(Func<double> t)                                                               // heart
        {
            int n = b; var o = new float[Ln(.9, n)];
            foreach (var q in new[] { new double[] { 0, 1 }, new[] { .24, .7 } })
            {
                double e = q[0], r = q[1], a = 0;
                for (int s = 0; s < Ln(.16, n); s++)
                {
                    double i = (double)s / n; a += 2 * Math.PI * (58 - 18 * i / .16) / n;
                    int k = s + Ln(e, n); o[k] = (float)(o[k] + Math.Sin(a) * Math.Exp(-i / .045) * Math.Min(1, i / .006) * r);
                }
            }
            Lp(o, 160, n); Dt(o, 1.4); return Wn(o, .85);
        }

        float[] U0h(Func<double> t)                                                              // u0(): hurt
        {
            int n = b; var o = Y(t, "flesh"); var e = new float[Ln(.3, n)];
            Hm(e, o, 1);
            var r = Bpf(Dn(Ln(.15, n), t), 2200, n, .8);
            U(r, n, a => Math.Exp(-a / .04) * .2); Hm(e, r, 1, Ln(.01, n)); return Wn(e, .9);
        }

        float[] N(Func<double> t, double n, double o = 1, double e = .15, double r = .012)       // N(): mechanical click
        {
            int a = b; var s = new float[Ln(e, a)]; var i = Hp(Dn(Ln(.012, a), t), 2e3, a);
            U(i, a, c => Math.Exp(-c / .0018)); Hm(s, i, .6 * o);
            L(s, a, n, .3 * o, r); L(s, a, n * 1.53, .18 * o, r * .7); L(s, a, n * 2.31, .1 * o, r * .5);
            return s;
        }

        float[] Gmo(Func<double> t)                                                              // g0(): mag out
        {
            int n = b; var o = new float[Ln(.45, n)];
            Hm(o, N(t, 2100, 1, .1), 1);
            var e = Bpf(Dn(Ln(.25, n), t), 1400, n, 1.2);
            U(e, n, r => Math.Sin(Math.PI * Math.Min(1, r / .25)) * .25); Hm(o, e, 1, Ln(.04, n));
            Hm(o, N(t, 1300, .5, .1, .02), 1, Ln(.28, n)); return Wn(o, .75);
        }

        float[] D0m(Func<double> t)                                                              // d0(): mag in
        {
            int n = b; var o = new float[Ln(.35, n)]; var e = Bpf(Dn(Ln(.08, n), t), 1800, n, 1);
            U(e, n, r => Math.Min(1, r / .06) * .2); Hm(o, e, 1);
            Hm(o, N(t, 1750, 1.3, .2, .018), 1, Ln(.08, n));
            Hm(o, N(t, 3100, .6, .1), 1, Ln(.1, n)); return Wn(o, .85);
        }

        float[] M0b(Func<double> t)                                                              // m0(): bolt
        {
            int n = b; var o = new float[Ln(.5, n)];
            Hm(o, N(t, 1500, .8, .12, .02), 1);
            var e = Bpf(Dn(Ln(.12, n), t), 2600, n, 1);
            U(e, n, r => .15 * Math.Exp(-r / .05)); Hm(o, e, 1, Ln(.01, n));
            Hm(o, N(t, 2400, 1.4, .25, .025), 1, Ln(.16, n)); Dt(o, 1.3); return Wn(o, .85);
        }

        float[] W0e(Func<double> t)                                                              // w0(): equip
        {
            int n = b; var o = new float[Ln(.5, n)]; var e = Bpf(Dn(Ln(.3, n), t), 900, n, .8);
            U(e, n, r => Math.Sin(Math.PI * Math.Min(1, r / .3)) * .3); Hm(o, e, 1);
            Hm(o, N(t, 1900, .7, .15, .015), 1, Ln(.27, n)); return Wn(o, .6);
        }

        float[] F0k(Func<double> t)                                                              // F0(): knife
        {
            int n = b; var o = Dn(Ln(.35, n), t);
            Cf(o, "bp", e => 1200 + 4e3 * Math.Sin(Math.PI * Math.Min(1, e / .2)), 0, 2, n);
            U(o, n, e => Math.Sin(Math.PI * Math.Min(1, e / .22)) * Math.Exp(-e / .2)); return Wn(P(o, n, .05), .6);
        }

        float[] A0(Func<double> t)                                                               // throw
        {
            int n = b; var o = Dn(Ln(.35, n), t);
            Cf(o, "bp", e => 500 + 1600 * Math.Sin(Math.PI * Math.Min(1, e / .25)), 0, 1.5, n);
            U(o, n, e => Math.Sin(Math.PI * Math.Min(1, e / .28)) * .8); return Wn(P(o, n, .05), .5);
        }

        float[] X0(Func<double> t)                                                               // x0(): grenade bounce
        {
            int n = b; var o = new float[Ln(.35, n)];
            E(o, n, .3, .3);
            foreach (var q in new[] { new[] { 1650, .35, .04 }, new[] { 2580, .22, .03 }, new[] { 3900, .12, .02 } }) L(o, n, q[0] * (.9 + t() * .2), q[1], q[2]);
            var e = Lp(Dn(Ln(.04, n), t), 500, n);
            U(e, n, r => Math.Exp(-r / .01)); Hm(o, e, .6); return Wn(o, .7);
        }

        float[] B0s(Func<double> t)                                                              // b0(): smoke pop
        {
            int n = b; var o = new float[Ln(2.8, n)];
            E(o, n, .4, .8);
            var e = Lp(Dn(Ln(.1, n), t), 900, n);
            U(e, n, a => Math.Exp(-a / .02)); Hm(o, e, .8);
            var r = Dn(Ln(2.6, n), t);
            Cf(r, "hp", a => 2400 - 900 * Math.Min(1, a / 2), 0, .7, n);
            U(r, n, a => Math.Min(1, a / .12) * Math.Exp(-a / 1.2) * .5); Hm(o, r, 1, Ln(.04, n));
            return Wn(P(o, n, .2), .75);
        }

        // ---------------------------------------------------------------- loops (rate given)

        float[] K0(Func<double> t, int n)                                                        // k0(): leaves
        {
            int e = Ln(7, n); var r = new float[e]; var a = Bp(e, t);
            Hp(a, 1500, n); Lp(a, 7e3, n);
            for (int s = 0; s < e; s++) { double i = (double)s / n, c = .35 + .65 * Math.Pow(.5 + .5 * Math.Sin(i * .9) * Math.Sin(i * .37 + 1.3), 2); r[s] = (float)(a[s] * .35 * c); }
            for (int s = 0; s < 1400; s++)
            {
                int i = (int)Math.Floor(t() * (e - 300)); double c = (double)i / n, p = .35 + .65 * Math.Pow(.5 + .5 * Math.Sin(c * .9) * Math.Sin(c * .37 + 1.3), 2);
                var f = Dn(Ln(.002 + t() * .004, n), t);
                Bpf(f, 2500 + t() * 4500, n, 1.6); U(f, n, M => Math.Exp(-M / .0012)); Hm(r, f, .22 * t() * p, i);
            }
            return Wn(Tx(r, n, .8), .6);
        }

        float[] I0s(Func<double> t, int n)                                                       // I0(): radio static
        {
            int e = Ln(3, n); var r = Dn(e, t);
            Bpf(r, 1600, n, .8); Hp(r, 350, n);
            for (int a = 0; a < e; a++) { double s = (double)a / n; r[a] = (float)(r[a] * (.25 + .2 * Math.Abs(Math.Sin(s * 11 + Math.Sin(s * 3.1) * 2)))); }
            for (int a = 0; a < 60; a++) { int s = (int)Math.Floor(t() * (e - 200)); var i = Dn(Ln(.0015, n), t); Hp(i, 1200, n); Hm(r, i, .6 * t(), s); }
            Dt(r, 2.2); return Wn(Tx(r, n, .3), .5);
        }

        float[] Gt(double[][] n, double o, bool tri, double r)                                   // G(): tones
        {
            int a = b; var s = new float[Ln(o, a)];
            foreach (var q in n)
            {
                double i = q[0], c = q[1], p = q[2], f = q[3], M = 0;
                for (int g = 0; g < Ln(p, a) && g + Ln(c, a) < s.Length; g++)
                {
                    double F = (double)g / a; M += 2 * Math.PI * i / a;
                    double A = tri ? 2 / Math.PI * Math.Asin(Math.Sin(M)) : Math.Sin(M);
                    int k = g + Ln(c, a); s[k] = (float)(s[k] + A * f * Math.Min(1, F / .004) * Math.Exp(-F / (p * .35)));
                }
            }
            return Wn(s, r);
        }

        float[] P0h(Func<double> t)                                                              // P0(): hit marker
        {
            int n = b; var o = new float[Ln(.12, n)]; var e = Bpf(Dn(Ln(.02, n), t), 3200, n, 4);
            U(e, n, r => Math.Exp(-r / .006)); Hm(o, e, 1); L(o, n, 1450, .15, .02); return Wn(o, .5);
        }

        float[] Z0(Func<double> t)                                                               // z0(): radio squelch
        {
            int n = b; var o = new float[Ln(.6, n)]; var e = Dn(Ln(.35, n), t);
            Bpf(e, 1800, n, 1.2); Dt(e, 3);
            U(e, n, r => (r < .02 ? r / .02 : 1) * (r > .28 ? Math.Max(0, 1 - (r - .28) / .07) : 1) * .5); Hm(o, e, 1);
            Hm(o, Gt(new[] { new double[] { 1250, .33, .09, 1 } }, .2, false, 1), .25, Ln(.33, n)); return Wn(o, .5);
        }

        float[] V0w(Func<double> t, int n)                                                       // v0(): wind
        {
            int e = Ln(9, n); var r = Bp(e, t); var a = Lp(Copy(r), 420, n); var s = Copy(r);
            Cf(s, "bp", c => 520 + 260 * Math.Sin(c * .7) + 120 * Math.Sin(c * 1.9), 0, 9, n);
            var i = Copy(r);
            Cf(i, "bp", c => 900 + 300 * Math.Sin(c * .43 + 1), 0, 12, n);
            for (int c = 0; c < e; c++) { double p = (double)c / n, f = .55 + .45 * Math.Sin(p * .55) * Math.Sin(p * .23 + 2); a[c] = (float)(a[c] * (.55 + .4 * f) + s[c] * 2.6 * f * f + i[c] * 1.2 * f); }
            Hp(a, 30, n); return Wn(Tx(a, n, 1.5), .7);
        }

        float[] S0r(Func<double> t, int n)                                                       // S0(): rain
        {
            int o = Ln(4.5, n); var e = Bp(o, t);
            Hp(e, 600, n); Lp(e, 7e3, n);
            for (int r = 0; r < 900; r++) { int a = (int)Math.Floor(t() * (o - 400)); var s = Dn(Ln(.003, n), t); Bpf(s, 2e3 + t() * 5e3, n, 2); U(s, n, i => Math.Exp(-i / .0015)); Hm(e, s, .25 * t(), a); }
            return Wn(Tx(e, n, .6), .6);
        }

        float[] L0d(Func<double> t, int n)                                                       // L0(): dread
        {
            int o = Ln(12, n); var e = Bp(o, t);
            Lp(e, 90, n); Lp(e, 120, n);
            var r = Bp(o, t);
            Cf(r, "bp", a => 180 + 40 * Math.Sin(a * .5), 0, 6, n);
            for (int a = 0; a < o; a++) { double s = (double)a / n; e[a] = (float)(e[a] * (.7 + .3 * Math.Sin(s * .52)) + r[a] * .25 * (.5 + .5 * Math.Sin(s * .31 + 1))); }
            return Wn(Tx(e, n, 2), .7);
        }

        float[] D0f(Func<double> t, int n)                                                       // D0(): fire
        {
            int o = Ln(3, n); var e = Bp(o, t);
            Lp(e, 600, n);
            for (int r = 0; r < o; r++) e[r] = (float)(e[r] * .25);
            for (int r = 0; r < 140; r++) { int a = (int)Math.Floor(t() * (o - 800)); var s = Dn(Ln(.002 + t() * .008, n), t); Bpf(s, 800 + t() * 4e3, n, 1.2); U(s, n, i => Math.Exp(-i / .002)); Hm(e, s, Math.Pow(t(), 2) * 1.2, a); }
            return Wn(Tx(e, n, .3), .6);
        }

        float[] C0e(Func<double> t, int n)                                                       // C0(): engine
        {
            int o = Ln(2.4, n); var e = new float[o]; var r = Bp(o, t);
            Lp(r, 220, n);
            double a = 0;
            for (int i = 0; i < o; i++) { a += 2 * Math.PI * 23 / n; double p = Math.Pow(.5 + .5 * Math.Sin(a), 6); e[i] = (float)(p * (.8 + .4 * r[i]) + r[i] * .5); }
            Lp(e, 380, n); Hp(e, 28, n); Dt(e, 1.8);
            var s = Dn(o, t);
            Bpf(s, 1300, n, 3);
            for (int i = 0; i < o; i++) e[i] = (float)(e[i] + s[i] * .04 * (.5 + .5 * Math.Sin((double)i / n * 2 * Math.PI * 7)));
            return Wn(Tx(e, n, .25), .8);
        }

        float[] O0(Func<double> t, int n)                                                        // O0(): helicopter
        {
            int r = Ln(2.5, n); var a = new float[r]; var s = Dn(r, t); var i = Copy(s);
            Lp(i, 900, n); Lp(i, 1400, n);
            for (int f = 0; f < r; f++)
            {
                double M = (double)f / n, g = M * 4 * 5 % 1; double F = Math.Floor(M * 4 * 5) % 5;
                double A = Math.Exp(-g * 7) * (g < .03 ? g / .03 : 1) * (F == 0 ? 1 : .62 + .06 * F);
                a[f] = (float)(i[f] * A * 1.5 + Math.Sin(2 * Math.PI * 20 * M) * .35 * A);
            }
            var c = Copy(s);
            Bpf(c, 340, n, 5);
            for (int f = 0; f < r; f++) { double M = (double)f / n; a[f] = (float)(a[f] + c[f] * .5 * (.55 + .45 * Math.Sin(2 * Math.PI * 22 * M))); }
            double p = 0;
            for (int f = 0; f < r; f++) { p += 2 * Math.PI * 1720 / n; a[f] = (float)(a[f] + Math.Sin(p) * .02 + Math.Sin(p * 1.51) * .01); }
            Dt(a, 1.6); Hp(a, 30, n); return Wn(Tx(a, n, .5), .85);
        }

        float[] W0d(Func<double> t, int n)                                                       // W0(): drone buzz
        {
            int o = Ln(2, n); var e = new float[o];
            foreach (int s in new[] { 196, 203, 211, 189 })
            {
                double i = t() * 6;
                for (int c = 0; c < o; c++)
                {
                    i += 2 * Math.PI * s / n; double p = Math.Sin(i);
                    e[c] = (float)(e[c] + (p + .5 * Math.Sin(2 * i) + .33 * Math.Sin(3 * i) + .2 * Math.Sin(5 * i)) * .22);
                }
            }
            var a = Dn(o, t);
            Bpf(a, 3e3, n, .8);
            for (int s = 0; s < o; s++) e[s] = (float)(e[s] + a[s] * .06);
            Dt(e, 1.5); return Wn(Tx(e, n, .2), .8);
        }

        float[] H0(Func<double> t, int n)                                                        // H0(): far bursts
        {
            int o = b, e = Ln(3.2, o); var r = new float[e];
            int a = n == 0 ? 2 + (int)Math.Floor(t() * 2) : 6 + (int)Math.Floor(t() * 7); double s = .05;
            for (int c = 0; c < a; c++)
            {
                int p = Ln(s, o); var f = Dn(Ln(.12, o), t);
                Lp(f, 900 + t() * 400, o); U(f, o, W(.001, .018, .06, .3)); Hm(r, f, 1, p);
                double M = 0;
                for (int g = 0; g < Ln(.08, o) && p + g < e; g++) { M += 2 * Math.PI * 70 / o; r[p + g] = (float)(r[p + g] + Math.Sin(M) * Math.Exp(-(double)g / o / .02) * .5); }
                s += n == 0 ? .25 + t() * .6 : .085 + t() * .03;
            }
            Dt(r, 1.6);
            var i = H(Lp(Copy(r), 700, o), o, new HOpt { rt = 2.5, damp = .6, size = 1.5 });
            Hm(r, i, 1.8); return Wn(P(r, o, .3), .9);
        }

        float[] Q0(Func<double> t)                                                               // q0(): creak
        {
            int n = b; double o = 1.3 + t() * .9; var e = new float[Ln(o, n)]; double r = 0, a = 35 + t() * 40, s = 90 + t() * 80;
            while (r < o - .05)
            {
                double c = r / o, p = a + (s - a) * Math.Sin(Math.PI * c) * (.8 + .4 * t()), f = Math.Sin(Math.PI * Math.Min(1, c * 1.15)) * (.6 + .4 * t());
                int M = Ln(r, n);
                if (M < e.Length) e[M] = (float)(e[M] + f);
                if (M + 1 < e.Length) e[M + 1] = (float)(e[M + 1] - f * .6);
                r += 1 / p * (.85 + .3 * t());
            }
            var i = new float[e.Length];
            foreach (var q in new[] { new[] { 310 + t() * 60, 14, 1 }, new[] { 760 + t() * 120, 18, .7 }, new[] { 1340 + t() * 200, 22, .45 }, new[] { 2250 + t() * 300, 25, .25 } })
                Hm(i, Bpf(Copy(e), q[0], n, q[1]), q[2]);
            Hm(i, H(Lp(Copy(i), 2500, n), n, new HOpt { rt = 1.2, damp = .5, size = .9 }), .5);
            return Wn(P(i, n, .15), .8);
        }

        float[] G0(Func<double> t)                                                               // G0(): barrage
        {
            int n = b, o = Ln(9, n); var e = new float[o]; int r = 10 + (int)Math.Floor(t() * 7); double a = .05;
            for (int i = 0; i < r; i++)
            {
                var c = Dn(Ln(1, n), t);
                Lp(c, 650, n); U(c, n, p => Math.Min(1, p / .05) * Math.Exp(-p / .35)); Hm(e, c, .45 + t() * .3, Ln(a, n)); a += .18 + t() * .12;
            }
            double s = 3.6 + t() * .6;
            for (int i = 0; i < r; i++)
            {
                var c = Dn(Ln(.8, n), t);
                Cf(c, "lp", p => 300 * Math.Exp(-p / .25) + 90, 0, .8, n);
                U(c, n, W(.004, .12, .5, .3)); Hm(e, c, 1.1 + t() * .7, Ln(s, n)); s += .1 + t() * .2;
            }
            Dt(e, 1.8); Hp(e, 25, n);
            Hm(e, H(Lp(Copy(e), 500, n), n, new HOpt { rt = 3.5, damp = .6, size = 1.6, len = o }), 1.6);
            return Wn(P(e, n, .6), .9);
        }

        float[] B0(Func<double> t)                                                               // B0(): debris
        {
            int n = b; double o = 2.2; var e = new float[Ln(o, n)]; var r = Bp(e.Length, t);
            Hp(r, 900, n); U(r, n, a => Math.Min(1, a / .15) * Math.Exp(-a / .6)); Hm(e, r, .35);
            for (int a = 0; a < 70; a++)
            {
                double s = Math.Pow(t(), 1.6) * (o - .2); int i = Ln(s, n); var c = Dn(Ln(.012, n), t);
                Bpf(c, 600 + t() * 2600, n, 1.5); U(c, n, p => Math.Exp(-p / .003)); Hm(e, c, (.3 + t() * .7) * Math.Exp(-s / .9), i);
            }
            for (int a = 0; a < 3; a++)
            {
                int s = Ln(.3 + t() * 1.2, n); var i = Dn(Ln(.08, n), t);
                Lp(i, 300, n); U(i, n, c => Math.Exp(-c / .02)); Hm(e, i, .8, s);
            }
            return Wn(P(e, n, .2), .7);
        }

        float[] N0(Func<double> t)                                                               // N0(): radio chatter
        {
            int n = b; double o = 2.4 + t() * 1.2; int e = Ln(o, n); var r = new float[e]; var a = new float[e]; var s = new float[e];
            double i = 105 + t() * 35, c = 0;
            for (int m = 0; m < e; m++) { double x = (double)m / n; c += i * (1 + .08 * Math.Sin(x * 5.3) + .05 * Math.Sin(x * 11)) / n; if (c >= 1) { c -= 1; a[m] = 1; } }
            double p = .12;
            while (p < o - .3)
            {
                double m = .08 + t() * .16, x = .5 + t() * .5;
                for (int I = Ln(p, n); I < Ln(p + m, n) && I < e; I++) { double S = ((double)I / n - p) / m; s[I] = (float)Math.Max(s[I], x * Math.Sin(Math.PI * S)); }
                p += m + (t() < .2 ? .2 + t() * .25 : .02 + t() * .06);
            }
            double f = t() * 6; var M = Copy(a);
            Cf(M, "bp", m => 520 + 300 * Math.Sin(m * 7.1 + f), 0, 5, n);
            var g = Copy(a);
            Cf(g, "bp", m => 1500 + 600 * Math.Sin(m * 5.3 + 1), 0, 7, n);
            var F = Dn(e, t);
            Bpf(F, 2e3, n, .8);
            for (int m = 0; m < e; m++) r[m] = (float)((M[m] + g[m] * .6) * s[m] + F[m] * (.05 + .08 * s[m]));
            Bpf(r, 1500, n, .9); Dt(r, 4);
            var A = Dn(Ln(.1, n), t);
            Hp(A, 1500, n); U(A, n, m => Math.Exp(-m / .03)); Hm(r, A, .4); Hm(r, A, .5, e - A.Length);
            return Wn(P(r, n, .05), .55);
        }

        float[] T0(Func<double> t)                                                               // T0(): rattle
        {
            int n = b; double o = 1.4 + t() * .8; var e = new float[Ln(o, n)]; double r = 0;
            while (r < o - .1)
            {
                int a = Ln(r, n); double s = (.4 + .6 * t()) * Math.Sin(Math.PI * r / o);
                L(e, n, 180 + t() * 60, s * .5, .05, a); L(e, n, 620 + t() * 200, s * .3, .03, a); L(e, n, 1900 + t() * 500, s * .15, .015, a);
                var i = Dn(Ln(.006, n), t);
                Bpf(i, 2400, n, .8); U(i, n, c => Math.Exp(-c / .0015)); Hm(e, i, s * .22, a); r += .04 + t() * .12;
            }
            Hm(e, H(Lp(Copy(e), 2500, n), n, new HOpt { rt = 1.3, damp = .5, size = 1, len = e.Length }), .5);
            return Wn(P(e, n, .2), .7);
        }

        float[] V0d(Func<double> t, int n)                                                       // V0(): deep dread
        {
            int o = Ln(12, n); var e = new float[o]; double r = 0, a = 0, s = 0;
            for (int c = 0; c < o; c++)
            {
                double p = (double)c / n;
                r += 2 * Math.PI * 41.2 / n; a += 2 * Math.PI * 43.6 / n; s += 2 * Math.PI * (61.8 + .6 * Math.Sin(p * .2)) / n;
                double f = .6 + .4 * Math.Sin(p * .52) * Math.Sin(p * .17 + 1);
                e[c] = (float)((Math.Sin(r) + .8 * Math.Sin(a) + .35 * Math.Sin(2 * r) + .2 * Math.Sin(3 * a) + .25 * Math.Sin(s)) * f * .35);
            }
            var i = Bp(o, t);
            Cf(i, "bp", c => 230 + 70 * Math.Sin(c * .27) + 30 * Math.Sin(c * .71), 0, 18, n);
            for (int c = 0; c < o; c++) { double p = (double)c / n; e[c] = (float)(e[c] + i[c] * 2.2 * Math.Pow(.5 + .5 * Math.Sin(p * .52 + 2), 3)); }
            Lp(e, 400, n); Hp(e, 25, n); return Wn(Tx(e, n, 3), .7);
        }

        float[] E0w(Func<double> t)                                                              // E0(): incoming whistle
        {
            int n = b; var o = new float[Ln(1.6, n)]; double e = 0;
            for (int a = 0; a < o.Length; a++)
            {
                double s = (double)a / n, i = 1450 * Math.Pow(.32, s / 1.5);
                e += 2 * Math.PI * i / n;
                o[a] = (float)((Math.Sin(e) + .15 * Math.Sin(e * 2.01)) * Math.Pow(Math.Min(1, s / 1.35), 2) * (s > 1.42 ? Math.Max(0, 1 - (s - 1.42) / .1) : 1));
            }
            var r = Dn(o.Length, t);
            Cf(r, "bp", a => 1450 * Math.Pow(.32, a / 1.5), 0, 8, n);
            for (int a = 0; a < o.Length; a++) o[a] = (float)(o[a] + r[a] * .3 * Math.Pow(Math.Min(1, (double)a / n / 1.35), 2));
            return Wn(o, .7);
        }
    }
}
