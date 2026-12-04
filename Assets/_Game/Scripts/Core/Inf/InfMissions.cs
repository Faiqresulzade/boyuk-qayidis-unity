// Endless regions, part 2 — 1:1 port of __infMissions / __infPick / __infFacts (old game 2.8.0+): the main mission
// (3 variants + heavy armour/counter-attack), the 11 side-mission templates, side-mission choice, briefs, victory
// texts and facts. Output is the same JSON shape as the exported campaign missions (stages in the campaign format),
// so one mission loader serves both. R continues from InfRegion (same draw order as the old game).
// Not here yet: spawn lists (they are closures over the built world's enemy positions — they come with the world
// build, T10.2) and the vehicle variants of the armour missions (vehV, for players who own the vehicle).
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BQ.Core.Inf
{
    public sealed class InfSpot { public string Key; public XZ P, Face; public int C; public double W; public JObject O; }

    public sealed class InfMissions
    {
        public static readonly object Null = new object();   // explicit JSON null (JS `x||null`); C# null = key left out

        public static JObject O(params object[] kv)
        {
            var o = new JObject();
            for (int i = 0; i < kv.Length; i += 2)
            {
                var v = kv[i + 1];
                if (v == null) continue;
                o[(string)kv[i]] = ReferenceEquals(v, Null) ? JValue.CreateNull() : v is JToken t ? t : JToken.FromObject(v);
            }
            return o;
        }

        public static JObject Pt(XZ p) => O("x", p.x, "z", p.z);
        public static JArray Arr(params object[] a) => new JArray(a.Select(x => x is JToken t ? t : JToken.FromObject(x)));
        static JArray Path(IEnumerable<double[]> P) => new JArray(P.Select(q => new JArray(q[0], q[1])));

        // ---------------------------------------------------------------- context
        readonly InfRegion g; readonly Rng R; readonly bool en; readonly InfNames nm;
        readonly XZ V1, H2, HT, DP, FM, LZ, B, OP, AR, EB; readonly int s, cnt, cnt2; readonly bool heavy; readonly double lv; readonly string dn;
        readonly List<double[]> road0;
        public readonly Dictionary<string, InfSpot> Spots = new Dictionary<string, InfSpot>();
        public readonly List<string> SpotOrder = new List<string>();

        string T(string az, string e) => en ? e : az;

        InfMissions(InfRegion reg)
        {
            g = reg; R = reg.R; en = reg.En; nm = reg.Names; s = reg.S; heavy = reg.Heavy; lv = reg.Lv; dn = nm.Dn;
            V1 = reg.P["V1"]; H2 = reg.P["H2"]; HT = reg.P["HT"]; DP = reg.P["DP"]; FM = reg.P["FM"]; LZ = reg.P["LZ"]; B = reg.P["B"]; OP = reg.P["OP"]; AR = reg.P["AR"]; EB = reg.EB;
            cnt = Math.Min(5, 3 + (lv > .3 ? 1 : 0) + (heavy ? 1 : 0)); cnt2 = Math.Max(2, cnt - 1);
            road0 = World(0);
        }

        List<double[]> World(int i) => g.RdC[i].Select(q => { var w = g.W(q[0], q[1]); return new[] { w.x, w.z }; }).ToList();
        XZ Wp(string q) => g.W(g.C[q].u, g.C[q].v);

        static double Yaw(XZ a, XZ b) => Noise.Yaw(a.x, a.z, b.x, b.z);
        static XZ Toward(XZ a, XZ b, double d) { double L = Noise.G(b.x - a.x, b.z - a.z); if (L == 0) L = 1; return new XZ(a.x + (b.x - a.x) / L * d, a.z + (b.z - a.z) / L * d); }
        static XZ Side(XZ a, XZ b, double d) { double L = Noise.G(b.x - a.x, b.z - a.z); if (L == 0) L = 1; return new XZ(a.x - (b.z - a.z) / L * d, a.z + (b.x - a.x) / L * d); }
        static JArray Cpt(XZ p, XZ t) => new JArray(p.x, p.z, Yaw(p, t));
        static XZ X2(double[] q) => new XZ(q[0], q[1]);
        static JArray Zone(XZ p) => new JArray(p.x, p.z);

        string Spot(string key, XZ p, XZ face, int c, double w, JObject o = null)
        {
            if (!Spots.ContainsKey(key)) { Spots[key] = new InfSpot { Key = key, P = p, Face = face, C = c, W = w, O = o ?? new JObject() }; SpotOrder.Add(key); }
            return key;
        }

        /// <summary>__iPath: points every ~step along a polyline (k = max(1, round(L/step)) per segment).</summary>
        public static List<double[]> IPath(IList<double[]> P, double step = 10)
        {
            var o = new List<double[]>();
            for (int i = 0; i + 1 < P.Count; i++)
            {
                double a = P[i][0], b = P[i][1], c = P[i + 1][0], e = P[i + 1][1], L = Hypot(c - a, e - b);
                int k = Math.Max(1, (int)Js.Round(L / step));
                for (int j = 0; j < k; j++) o.Add(new[] { a + (c - a) * j / k, b + (e - b) * j / k });
            }
            o.Add(new[] { P[P.Count - 1][0], P[P.Count - 1][1] });
            return o;
        }

        static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);   // V8 Math.hypot(2 args) = sqrt(x²+y²) after scaling; same value for these ranges

        public static string UpperAz(string t) => string.Concat(t.Select(c => c == 'i' ? 'İ' : c == 'ı' ? 'I' : char.ToUpperInvariant(c)));
        static string UpperEn(string t) => t.ToUpperInvariant();

        string Join(List<string> ph)
        {
            string cap(string t) => InfNameGen.CapAz(t);
            int n = ph.Count;
            if (en) return (n == 1 ? cap(ph[0]) : cap(string.Join(", then ", ph.Take(n - 1))) + " and finally " + ph[n - 1]) + ".";
            return (n == 1 ? cap(ph[0]) : cap(ph[0]) + (n > 2 ? ", sonra " + string.Join(", ", ph.Skip(1).Take(n - 2)) : "") + " və " + ph[n - 1]) + ".";
        }

        static readonly Dictionary<string, int[]> WX = new Dictionary<string, int[]>
        {
            { "clear", new[] { 6, 7, 8, 8, 10 } }, { "fog", new[] { 13, 13, 9, 9, 9 } }, { "rain", new[] { 11, 11, 11, 13, 13 } },
            { "dusk", new[] { 10, 10, 12, 12, 15 } }, { "dawn", new[] { 3, 4, 5, 6, 6 } }
        };

        static JArray TodOf(string w, int n)
        {
            var a = WX[w].Take(Math.Max(1, n)).ToList();
            for (int i = 0; i < Math.Max(0, n - 5); i++) a.Add(WX[w][4]);
            return new JArray(a);
        }

        // ---------------------------------------------------------------- mission builder
        sealed class MB { public JArray St = new JArray(); public JArray Veh = new JArray(); public int G; public List<string> Ph = new List<string>(); public int Ng() => ++G; }

        static JObject Add(MB m, JObject st, string ph = null) { m.St.Add(st); if (ph != null) m.Ph.Add(ph); return st; }

        JArray Targets(params string[] a) => new JArray(a.Concat(lv > .25 || heavy ? new[] { "gr" } : new string[0]));

        IEnumerable<JObject> VArt(int grp)
        {
            yield return O("key", "g1", "type", "artillery", "x", g.G1.x, "z", g.G1.z, "yaw", Yaw(g.G1, B), "group", grp, "target", true);
            yield return O("key", "g2", "type", "artillery", "x", g.G2.x, "z", g.G2.z, "yaw", Yaw(g.G2, B), "group", grp, "target", true);
            if (lv > .25 || heavy) yield return O("key", "gr", "type", "grad", "x", g.GR.x, "z", g.GR.z, "yaw", Yaw(g.GR, B), "group", grp, "target", true);
        }

        sealed class Op
        {
            public int G; public string Id, Key, Title, ObjT, Hint, Radio, Ph, HoldObj, HoldBanner; public XZ P, From; public bool Flag = true; public JArray TargetsA, Waves; public int Timer;
        }

        int TClear(MB m, Op o)
        {
            int grp = o.G != 0 ? o.G : m.Ng();
            XZ P0 = o.P, F = o.From;
            Spot(o.Key + "a", Toward(P0, F, 9), F, cnt, 20);
            Spot(o.Key + "b", Side(P0, F, s * 20), F, cnt2, 16, O("props", false));
            Add(m, O("id", o.Id, "title", o.Title, "obj", o.ObjT, "group", grp, "zone", Zone(P0), "cp", Cpt(Toward(P0, F, 40), P0), "hint", o.Hint, "radio", o.Radio,
                "flagAt", o.Flag ? new JArray(P0.x + 6, P0.z + 8) : null, "targets", o.TargetsA), o.Ph);
            return grp;
        }

        int TRaise(MB m, Op o)
        {
            int grp = o.G != 0 ? o.G : m.Ng(); XZ F = o.From;
            Spot("htA", Toward(HT, F, 12), F, cnt, 18, O("props", false));
            Add(m, O("id", o.Id ?? "yuksek", "title", nm.HTn, "obj", T("Yüksəkliyi təmizlə və bayraq sanc", "Clear the height and raise the flag"), "type", "raise", "flag", Pt(HT), "group", grp,
                "zone", Zone(HT), "cp", Cpt(Toward(HT, F, 30), HT),
                "hint", T("Yüksəklikdə bunker və pulemyot var. Bunkerə qumbara at; daşın üstündəki atıcıya diqqət.", "There's a bunker and a machine gun on the height. Throw a grenade into the bunker; watch for the marksman on the rock."),
                "radio", o.Radio ?? T(nm.HTn + " bütün vadiyə nəzarət edir. Onu almadan yol açılmayacaq.", nm.HTn + " controls the whole valley. The road won't open until we take it."),
                "raisedBanner", new JArray(T("YÜKSƏKLİK BİZİMDİR", "THE HEIGHT IS OURS"), dn + " · " + nm.HTn)),
                T(nm.HTn + "nə bayraq sanc", "raise the flag on " + nm.HTn));
            return grp;
        }

        int TArt(MB m, Op o)
        {
            int grp = o.G != 0 ? o.G : m.Ng(); XZ F = o.From;
            Spot("arA", Toward(AR, F, 14), F, cnt2, 18, O("wire", false, "props", false));
            foreach (var v in VArt(grp)) m.Veh.Add(v);
            Add(m, O("id", o.Id ?? "top", "title", T("Top mövqeyi", "Gun position"), "obj", T("Yayladakı topları məhv et", "Destroy the guns on the plateau"), "type", "destroy", "targets", Targets("g1", "g2"),
                "timer", o.Timer != 0 ? o.Timer : 260, "drone", 1, "group", grp, "cp", Cpt(Toward(AR, F, 60), AR),
                "hint", T("[F] topun yanında — partlayıcı. PUA zərbəsi (B) və qumbaraatan da işləyir. Qırmızı dairə mərmilərin düşəcəyi yerdir!", "[F] next to a gun — explosives. A UAV strike (B) or the grenade launcher work too. The red circle is where the shells will land!"),
                "radio", T("Yayladakı toplar yolu atəşə tutur. Tez sustur!", "The guns on the plateau are shelling the road. Silence them quickly!"),
                "failText", T("Toplar susdurulmadı — bölmə ağır itki verdi. Yenidən cəhd et.", "The guns weren't silenced — the unit took heavy losses. Try again.")),
                T("yayladakı topları sustur", "silence the guns on the plateau"));
            return grp;
        }

        int TDefend(MB m, Op o)
        {
            int grp = m.Ng(); XZ P0 = o.P, F = o.From;
            var bas = heavy ? new JArray(4, 5, 5) : lv > .4 ? new JArray(4, 4, 5) : new JArray(3, 4);
            Add(m, O("id", o.Id ?? "eks", "title", o.Title ?? T("Əks-hücum", "Counterattack"), "obj", o.ObjT ?? T("Əks-hücumu dəf et — mövqeyi saxla", "Repel the counterattack — hold the position"), "type", "defend", "group", grp,
                "zone", Zone(P0), "target", Pt(P0), "waves", o.Waves ?? bas, "waveFrom", O("x", F.x, "z", F.z, "spread", 16, "depth", 8), "cp", Cpt(Toward(P0, F, -6), F),
                "hint", o.Hint ?? T("Düşmən dalğalarla gəlir. Daşların və divarların arxasında qal.", "The enemy comes in waves. Stay behind the rocks and walls."), "radio", o.Radio),
                o.Ph ?? T("əks-hücumu dəf et", "repel the counterattack"));
            return grp;
        }

        int THold(MB m, Op o)
        {
            int grp = m.Ng(); XZ P0 = o.P, F = o.From;
            Spot(o.Key, Toward(P0, F, 8), F, cnt2, 18, O("props", false));
            var from = new JArray(Enumerable.Range(0, 3).Select(i => { var q = Side(Toward(P0, F, 95), F, (i - 1) * 45); return O("x", q.x, "z", q.z, "spread", 8); }));
            Add(m, O("id", o.Id, "title", o.Title, "obj", o.ObjT, "type", "hold", "group", grp, "zone", Zone(P0), "r", 24, "time", heavy ? 120 : 100, "cp", Cpt(Toward(P0, F, -8), F),
                "waves", O("from", from, "n", heavy ? new JArray(4, 4, 5, 5) : new JArray(3, 4, 4, 5), "every", 22, "mg", true), "holdObj", o.HoldObj, "holdBanner", o.HoldBanner,
                "heldBanner", T("ƏKS-HÜCUM DƏF EDİLDİ", "COUNTERATTACK REPELLED"),
                "holdHint", T("Düşmən mövqeni geri almağa çalışacaq — bir neçə tərəfdən. Sığınacaqda qal.", "The enemy will try to retake the position — from several sides. Stay in cover."),
                "hint", o.Hint, "radio", o.Radio), o.Ph);
            return grp;
        }

        // ---------------------------------------------------------------- the region's missions
        public JObject Main; public List<JObject> Sides = new List<JObject>(); public List<string> Pick; public List<string> Facts;

        public static InfMissions Make(InfRegion reg)
        {
            var x = new InfMissions(reg);
            var pool = new List<string> { "snayper", "mina", "gozcu", "xilas", "basqin", "pusqu", "mudafie", "ortuk", "kolon" };
            if (reg.Biome != "mtn") { pool.Add("tank"); pool.Add("btr"); }
            x.Pick = PickSides(reg.K, pool);
            x.Main = x.MainMission();
            for (int i = 0; i < x.Pick.Count; i++)
            {
                string id = "s" + (i + 1) + x.Pick[i]; var o = x.Side(x.Pick[i]);
                x.Sides.Add(x.Mk(o, id));
                if (o.VehV != null) x.VehicleVersions[id] = o.VehV;
            }
            x.Facts = x.MakeFacts();
            return x;
        }

        static bool Pair(string a, string b, params string[] set) => set.Contains(a) && set.Contains(b);

        public static List<string> Raw(int k, IList<string> pool)
        {
            var pr = new Rng(777 + k * 31); var o = new List<string>();
            for (int t = 0; t < 60 && o.Count < 2; t++)
            {
                var c = pr.Pick(pool); if (o.Contains(c)) continue;
                if (o.Count > 0 && Pair(c, o[0], "basqin", "mudafie")) continue;
                if (o.Count > 0 && Pair(c, o[0], "tank", "btr")) continue;
                o.Add(c);
            }
            return o;
        }

        public static List<string> PickSides(int k, IList<string> pool)
        {
            var prev = k > 1 ? Raw(k - 1, pool) : new List<string>();
            var pr = new Rng(1777 + k * 37); var o = new List<string>();
            for (int t = 0; t < 80 && o.Count < 2; t++)
            {
                var c = pr.Pick(pool);
                if (o.Contains(c) || prev.Contains(c) && t < 60) continue;
                if (o.Count > 0 && Pair(c, o[0], "basqin", "mudafie")) continue;
                if (o.Count > 0 && Pair(c, o[0], "tank", "btr")) continue;
                o.Add(c);
            }
            return o;
        }

        sealed class Mission
        {
            public JArray St, Veh; public JObject Start; public JArray Tod; public string Title, Brief, Wx; public string[] Victory; public bool Xt; public string XtW; public int XtSq;
            public JArray Card; public JObject Lend; public int? Drones, Rpg; public JArray Vown; public Func<string, JObject> VehV;
        }

        JObject Mk(Mission o, string id) => O("id", id, "title", o.Title, "scenario", true, "brief", o.Brief, "start", o.Start, "stages", o.St, "vehicles", o.Veh ?? new JArray(), "tod", o.Tod,
            "drones", o.Drones ?? 1, "rpg", o.Rpg ?? 3,
            "xt", o.Xt ? (object)true : null, "xtW", o.Xt ? (o.XtW ?? Null) : null, "xtSq", o.Xt ? (object)o.XtSq : null, "air", o.Xt ? O("drone", false, "heli", false) : null,
            "lend", o.Lend, "card", o.Card, "victory", O("eyebrow", o.Victory[0], "title", o.Victory[1], "text", o.Victory[2]), "vown", o.Vown);

        JObject MainMission()
        {
            var m = new MB(); double pv = R.Next();
            XZ A3 = Wp("A3"), BRp = g.P["BR"];
            bool btrIn = lv > .2 || heavy;
            if (btrIn) m.Veh.Add(O("key", "btr1", "type", "btr", "x", V1.x + 8, "z", V1.z - 6, "yaw", Yaw(V1, A3), "group", 1, "target", true));
            JArray btrT = btrIn ? new JArray("btr1") : null;
            if (pv < .34)
            {
                TClear(m, new Op { Id = "giris", Key = "a3", P = A3, From = B, Title = T("Kəndin girişi", "Village entrance"), ObjT = T("Kəndin girişindəki postu təmizlə", "Clear the post at the village entrance"),
                    Hint = T("Postda pulemyot var. Yolun kənarındakı kolların arxası ilə yaxınlaş.", "There's a machine gun at the post. Approach behind the bushes along the road."),
                    Radio = T("Yol " + nm.V1n + " kəndindən keçir. Əvvəlcə girişdəki postu götür.", "The road runs through " + nm.V1n + ". Take the post at the entrance first."),
                    Ph = T("kəndin girişindəki postu təmizlə", "clear the post at the village entrance") });
                TClear(m, new Op { Id = "kend", Key = "v1", P = V1, From = A3, Title = nm.V1n, ObjT = T(nm.V1n + " kəndini təmizlə", "Clear " + nm.V1n), TargetsA = btrT,
                    Hint = btrIn ? T("Kənddə düşmən BTR-i var — qumbaraatanla vur və ya PUA zərbəsi çağır (B).", "There's an enemy BTR in the village — hit it with the grenade launcher or call a UAV strike (B).") : T("Evlərin pəncərələrinə diqqət — atıcılar içəridədir.", "Watch the windows — there are shooters inside."),
                    Radio = T("Kəndin xarabalıqlarında düşmən möhkəmlənib. Ev-ev təmizlə.", "The enemy has dug into the ruins. Clear it house by house."), Ph = T(nm.V1n + " kəndini təmizlə", "clear " + nm.V1n) });
                TArt(m, new Op { From = H2 }); TRaise(m, new Op { From = H2 });
            }
            else if (pv < .67)
            {
                int gV = m.Ng(), gH = m.Ng(), gT = m.Ng();
                Add(m, O("id", "kesfiyyat", "title", T("Qayadan kəşfiyyat", "Recon from the rock"), "obj", T(nm.OPx + "nda [F] basıb saxla — düşmən mövqelərini durbinlə aşkar et", "Hold [F] on " + nm.OPx + " — spot the enemy positions through binoculars"), "type", "recon",
                    "at", Pt(g.NEST), "reveal", new JArray(gV, gH, gT), "revealFor", 150, "cp", Cpt(Toward(g.NEST, B, 10), V1),
                    "hint", T("Qayadan kənd, yol və yüksəklik görünür.", "From the rock you can see the village, the road and the height."), "radio", T("Hücumdan əvvəl mövqeləri aşkar et — qayaya qalx.", "Spot their positions before the attack — climb the rock.")),
                    T(nm.OPx + "ndan düşmən mövqelərini aşkar et", "spot the enemy positions from " + nm.OPx));
                TClear(m, new Op { G = gV, Id = "kend", Key = "v1", P = V1, From = OP, Title = nm.V1n, ObjT = T(nm.V1n + " kəndini təmizlə", "Clear " + nm.V1n), TargetsA = btrT,
                    Hint = T("Kəndə qayanın tərəfindən gir — bu tərəf zəif qorunur.", "Enter the village from the rock's side — it's lightly guarded."), Radio = T("Mövqelər aşkarlandı. Kəndə hücum!", "Positions spotted. Attack the village!"), Ph = T(nm.V1n + " kəndini təmizlə", "clear " + nm.V1n) });
                TClear(m, new Op { G = gH, Id = "kend2", Key = "h2", P = H2, From = V1, Title = nm.H2n, ObjT = T(nm.H2n + " kəndini təmizlə", "Clear " + nm.H2n),
                    Hint = g.Biome == "riv" ? T("Körpüdən keçəndə açıq yerdəsən — tüstü qumbarasından istifadə et.", "On the bridge you're in the open — use a smoke grenade.") : T("Yolun hər iki tərəfində atəş nöqtələri var.", "There are firing points on both sides of the road."),
                    Radio = T("Növbəti hədəf " + nm.H2n + " kəndidir.", "Next target: " + nm.H2n + "."), Ph = T(nm.H2n + " kəndini al", "take " + nm.H2n) });
                TRaise(m, new Op { G = gT, From = H2 });
            }
            else
            {
                TClear(m, new Op { Id = "kend", Key = "v1", P = V1, From = A3, Title = nm.V1n, ObjT = T(nm.V1n + " kəndini təmizlə", "Clear " + nm.V1n), TargetsA = btrT,
                    Hint = T("Kənddə küçələr dardır — künclərdən ehtiyatla çıx.", "The village streets are narrow — step out of corners carefully."), Radio = T(nm.V1n + " kəndində düşmən var. Kəndi təmizlə.", "The enemy is in " + nm.V1n + ". Clear the village."), Ph = T(nm.V1n + " kəndini təmizlə", "clear " + nm.V1n) });
                bool riv = g.Biome == "riv";
                XZ HP = riv ? Toward(BRp, H2, 14) : Toward(H2, V1, 18);
                string rv = nm.RVn ?? "";
                THold(m, new Op { Id = "saxla", Key = "hp", P = HP, From = H2, Title = riv ? T("Körpü", "The bridge") : T("Yol ayrıcı", "The crossroads"),
                    ObjT = riv ? T("Körpünün şərq başını al və saxla", "Take and hold the east end of the bridge") : T("Yol ayrıcını al və saxla", "Take and hold the crossroads"),
                    HoldObj = riv ? T("Körpünü saxla", "Hold the bridge") : T("Yol ayrıcını saxla", "Hold the crossroads"), HoldBanner = riv ? T("KÖRPÜNÜ SAXLA", "HOLD THE BRIDGE") : T("YOL AYRICINI SAXLA", "HOLD THE CROSSROADS"),
                    Radio = riv ? T(rv + " çayının üstündəki körpü yolun açarıdır. Onu saxla!", "The bridge over the " + rv + " is the key to the road. Hold it!") : T("Yol ayrıcı düşmənin əlindədir — onu al və saxla.", "The crossroads is in enemy hands — take it and hold it."),
                    Ph = riv ? T("körpünü al və saxla", "take and hold the bridge") : T("yol ayrıcını al və saxla", "take and hold the crossroads") });
                TArt(m, new Op { From = H2 }); TRaise(m, new Op { From = H2 });
            }
            if (heavy)
            {
                m.Veh.Add(O("key", "tk1", "type", "tank", "x", H2.x + 10, "z", H2.z + 6, "yaw", Yaw(H2, V1), "group", m.G, "target", true));
                ((JObject)m.St[m.St.Count - 1])["targets"] = new JArray("tk1");
                TDefend(m, new Op { P = HT, From = EB, Title = T("Böyük əks-hücum", "Major counterattack"), ObjT = T("Şərqdən gələn böyük əks-hücumu dəf et", "Repel the major counterattack from the east"),
                    Radio = T("Diqqət! Düşmənin əsas qüvvələri şərqdən gəlir!", "Watch out! The enemy's main force is coming from the east!") });
            }
            string sit = R.Pick(new[]
            {
                T(dn + " rayonu, " + nm.V1n + " kəndi. Kəşfiyyatın məlumatına görə, düşmənin diversiya-kəşfiyyat qrupu kəndin xarabalıqlarında və " + nm.HTn + "ndə mövqe qurub.", dn + " district, the village of " + nm.V1n + ". According to intelligence, an enemy sabotage and recon group has set up positions in the village ruins and on " + nm.HTn + "."),
                T(dn + " rayonu. Düşmən dəstəsi tərk edilmiş mövqeləri yenidən tutub və " + nm.V1n + " kəndindən keçən yolu bağlayıb.", dn + " district. An enemy group has re-taken abandoned positions and closed the road through " + nm.V1n + "."),
                T(dn + " rayonu, " + nm.HTn + ". Düşmən yüksəklikdən yolu atəşə tutur — mühəndis bölmələri irəliləyə bilmir.", dn + " district, " + nm.HTn + ". The enemy is firing on the road from the height — the engineer units can't move forward.")
            });
            string wx = R.Pick(new[] { "clear", "clear", "clear", "fog", "rain", "dusk", "dawn" });
            var tod = TodOf(wx, m.St.Count);
            string brief = T("Ssenari. ", "Scenario. ") + sit + " " + Join(m.Ph) + (heavy ? T(" Bu ağır əməliyyatdır: düşmən zirehli texnika ilə gəlir.", " This is a heavy operation: the enemy has armour.") : "");
            return O("stages", m.St, "vehicles", m.Veh, "brief", brief, "tod", tod, "wx", wx);
        }

        Mission Side(string c)
        {
            switch (c)
            {
                case "snayper": return Snayper();
                case "mina": return Mina();
                case "gozcu": return Gozcu();
                case "xilas": return Xilas();
                case "basqin": return Basqin();
                case "pusqu": return Pusqu();
                case "mudafie": return Mudafie();
                case "ortuk": return Ortuk();
                case "kolon": return Kolon();
                case "tank": return ArmInf("tank", new JArray("t90", "tank"));
                case "btr": return ArmInf("btr", new JArray("bmp3", "btr"));
            }
            throw new ArgumentException(c);
        }

        string Scen => T("SSENARİ · " + UpperAz(dn), "SCENARIO · " + UpperEn(dn));

        Mission Snayper()
        {
            XZ N_ = g.NEST, EX = Toward(N_, V1, -40), alt = Side(N_, V1, s * 10); int gH = 5;
            var pk0 = Toward(N_, EX, -14);
            XZ A3 = Wp("A3");
            Spot("v1", Toward(V1, A3, 9), A3, cnt, 20);
            var SQP = IPath(road0.Skip(2).Take(3).ToList(), 12);
            var names = new JArray(T("Komandir", "Commander"), T("Rabitəçi", "Radio operator"), T("Pulemyotçu", "Machine gunner"));
            var st = new JArray(
                O("id", "kesik", "title", T("Qayadakı keşikçilər", "Pickets on the rock"), "obj", T(nm.OPx + "ndakı keşikçiləri zərərsizləşdir", "Take out the pickets on " + nm.OPx), "group", 1, "zone", Zone(pk0), "cp", Cpt(EX, N_),
                    "hint", T("Səsboğuculu tapança (2) səs salmır. Çömbəl və yaxından vur.", "The suppressed pistol (2) makes no noise. Crouch and shoot up close."), "radio", T("Qayada düşmən keşikçiləri var. Səs salma — kənd səni eşitməməlidir.", "There are enemy pickets on the rock. Make no noise — the village must not hear you.")),
                O("id", "yuva", "title", T("Snayper yuvası", "Sniper nest"), "obj", T("Kəndə baxan yuvaya çat", "Reach the nest overlooking the village"), "type", "reach", "at", Pt(N_), "r", 4, "cp", Cpt(pk0, N_),
                    "radio", T("Yuva qayanın kəndə baxan tərəfindədir. Yerə yat və SVD-ni hazırla.", "The nest is on the side of the rock facing the village. Lie down and get the SVD ready.")),
                O("id", "hedef", "xt", "snipe", "spawn", new JArray(3, 4), "title", T("Üç hədəf", "Three targets"), "obj", T("İşarələnmiş hədəfləri vur", "Hit the marked targets"), "at", Pt(N_), "hvt", 3,
                    "hvp", new JArray(g.HV.Select(Pt)), "alt", Pt(alt), "perShot", .3, "cp", Cpt(N_, V1), "names", names,
                    "hint", T("Hədəflər " + nm.V1n + " kəndinin meydanındadır və qırmızı işarə ilə göstərilir. Nişan al, bir az yuxarı tut. Aşkarlanma şkalasına bax!", "The targets are on the square of " + nm.V1n + ", shown with red markers. Aim a little high. Watch the detection bar!"),
                    "radio", T("Meydanda üç hədəf: komandir, rabitəçi və pulemyotçu. Hamısını vur.", "Three targets on the square: the commander, the radio operator and the machine gunner. Hit them all.")),
                O("id", "deste", "xt", "cover", "type", "overwatch", "title", T("Dəstəni qoru", "Cover the squad"), "obj", T("Kəndə girən dəstəmizi yuxarıdan qoru", "Cover our squad entering the village from above"), "groups", new JArray(4, gH), "stopR", 75,
                    "squad", O("path", Path(SQP), "n", 4, "speed", 2.4, "hp", 100), "cp", Cpt(N_, V1),
                    "hint", T("Dəstə atəş altında yerə yatır — onu atəşə tutanları vur.", "The squad drops when it comes under fire — shoot whoever is firing at it."), "radio", T("Dəstə yola çıxdı. Kəndin girişini və damları izlə!", "The squad is moving. Watch the village entrance and the rooftops!")),
                O("id", "cekil", "title", T("Geri çəkil", "Withdraw"), "obj", T("Qayanın arxasına çəkil", "Withdraw behind the rock"), "type", "reach", "at", Pt(EX), "r", 10, "cp", Cpt(N_, EX),
                    "radio", T("Kənd bizimdir. Yaxşı iş idi — çəkilmə nöqtəsinə gəl.", "The village is ours. Good work — come to the pickup point.")));
            return new Mission
            {
                St = st, Veh = new JArray(), Xt = true, XtW = "svd", XtSq = 1, Card = new JArray(T("Snayper", "Sniper"), "scope"), Start = O("x", EX.x, "z", EX.z, "yaw", Yaw(EX, N_)), Wx = "clear", Tod = new JArray(7, 7, 7, 8, 8),
                Title = R.Pick(new[] { T("Qartal gözü", "Eagle eye"), T("Uzaq atəş", "Long shot"), T("Snayper cütü", "Sniper pair"), T("Qayadakı yuva", "The nest on the rock") }),
                Brief = T("Ssenari. Snayper tapşırığı. " + nm.OPx + "ndakı keşikçiləri səssiz zərərsizləşdir, " + nm.V1n + " kəndinə baxan yuvaya çat və SVD ilə işarələnmiş üç hədəfi vur. Hər atəş mövqeyini üzə çıxarır: aşkarlanma şkalası dolanda yuvanı minaatan atəşi ilə vururlar — ehtiyat yuvaya keç. Sonra kəndə girən dəstəmizi yuxarıdan qoru və geri çəkil.",
                    "Scenario. Sniper task. Silently take out the pickets on " + nm.OPx + ", reach the nest overlooking " + nm.V1n + " and hit the three marked targets with the SVD. Every shot gives your position away: when the detection bar fills up, mortars hit the nest — move to the spare nest. Then cover our squad entering the village from above and withdraw."),
                Victory = new[] { T("XÜSUSİ TAPŞIRIQ · SNAYPER", "SPECIAL TASK · SNIPER"), T("Hədəflər vuruldu!", "Targets hit!"), T("Komandir, rabitəçi və pulemyotçu vuruldu, dəstə " + nm.V1n + " kəndinə itkisiz girdi.", "The commander, the radio operator and the machine gunner were hit, and the squad entered " + nm.V1n + " without losses.") }
            };
        }

        JObject Lane(double[] a, double[] b, double pad, out XZ p, out XZ q)
        {
            double ax = a[0], az = a[1], bx = b[0], bz = b[1], L = Noise.G(bx - ax, bz - az), ux = (bx - ax) / L, uz = (bz - az) / L;
            p = new XZ(ax + ux * pad, az + uz * pad); q = new XZ(bx - ux * pad, bz - uz * pad);
            bool lx = Math.Abs(ux) > Math.Abs(uz);
            var zone = lx ? O("x0", Math.Min(p.x, q.x), "x1", Math.Max(p.x, q.x), "z0", p.z - 4, "z1", p.z + 4) : O("x0", p.x - 4, "x1", p.x + 4, "z0", Math.Min(p.z, q.z), "z1", Math.Max(p.z, q.z));
            return O("zone", zone, "axis", lx ? null : "x", "exit", O("x", q.x + ux * 5, "z", q.z + uz * 5, "r", 4));
        }

        Mission Mina()
        {
            var r0 = road0;
            var L1 = Lane(r0[0], r0[1], 8, out var L1p, out var L1q); var L2 = Lane(r0[1], r0[2], 6, out var L2p, out var L2q);
            XZ A2 = Wp("A2"), r03 = X2(r0[3]), amb = Side(Toward(A2, r03, 20), r03, s * 22), A3 = Wp("A3");
            Spot("v1", Toward(V1, A3, 9), A3, cnt2, 20);
            var st = new JArray(
                O("id", "zolaq1", "xt", "demine", "type", "minefield", "title", T("Zolaq 1", "Lane 1"), "obj", T("Yoldakı minaları detektorla tap və zərərsizləşdir", "Find and defuse the mines on the road with the detector"), "zone", L1["zone"], "axis", L1["axis"], "exit", L1["exit"], "mines", 20, "n", 8, "cp", Cpt(X2(r0[0]), L1p),
                    "hint", T("Detektor səsi tezləşirsə — mina yaxındadır. Yavaş yeri, mina görünəndə yanında [F] saxla.", "If the detector beeps faster, a mine is close. Walk slowly; when a mine shows up, hold [F] next to it."),
                    "radio", T("Yol minalanıb. Zolağı təmizlə, mühəndis kolonu gözləyir.", "The road is mined. Clear the lane, the engineer convoy is waiting."),
                    "done", T("İşğaldan azad edilən ərazilər minalarla ağır çirklənib; minatəmizləməni ANAMA aparır.", "The territories freed from occupation are heavily contaminated with mines; demining is carried out by ANAMA.")),
                O("id", "zolaq2", "xt", "demine", "type", "minefield", "title", T("Zolaq 2", "Lane 2"), "obj", T("Yolun növbəti hissəsini minalardan təmizlə", "Clear the next part of the road of mines"), "zone", L2["zone"], "axis", L2["axis"], "exit", L2["exit"], "mines", 20, "n", 9, "cp", Cpt(L1q, L2p),
                    "radio", T("Döngədən sonra da minalar var. Diqqətli ol — tələ minaları ola bilər.", "There are mines after the bend too. Careful — there may be booby traps.")),
                O("id", "pusqu", "title", T("Pusqu", "Ambush"), "obj", T("Yol kənarından atəş açanları zərərsizləşdir", "Take out the shooters by the road"), "group", 2, "zone", Zone(amb), "cp", Cpt(L2q, amb),
                    "radio", T("Yolun kənarından atəş açırlar! Onları sustur.", "They're firing from beside the road! Silence them.")),
                O("id", "kolon", "type", "escort", "title", T("Mühəndis kolonu", "Engineer convoy"), "obj", T("Kolonu " + nm.V1n + " kəndinə qədər müşayiət et", "Escort the convoy to " + nm.V1n), "groups", new JArray(6),
                    "convoy", O("types", new JArray("btr", "truck", "truck"), "path", Path(IPath(r0.Take(5).ToList(), 14)), "speed", 4.2, "gap", 13, "hp", 100), "cp", Cpt(A2, V1),
                    "hint", T("Kolon pusqu yaxınlığında dayanır — atıcıları zərərsizləşdir.", "The convoy stops near an ambush — take out the shooters."), "radio", T("Yol təmizdir! Kolon yola çıxır.", "The road is clear! The convoy is moving.")));
            return new Mission
            {
                St = st, Veh = new JArray(), Xt = true, XtSq = 0, Card = new JArray(T("Minatəmizləmə", "Demining"), "mine"), Start = O("x", r0[0][0] - 0, "z", r0[0][1], "yaw", Yaw(X2(r0[0]), X2(r0[1]))), Wx = "clear", Tod = new JArray(6, 6, 7, 7),
                Title = R.Pick(new[] { T("Təhlükəsiz keçid", "Safe passage"), T("Minalı yol", "The mined road"), T("Sapyorlar", "Sappers") }),
                Brief = T("Ssenari. İstehkamçı tapşırığı. Mühəndis kolonu " + nm.V1n + " kəndinə getməlidir, amma yol minalanıb. Metal detektorla iki zolağı təmizlə: detektor minaya yaxınlaşdıqca tez-tez səs verir, mina 1,5 metrdən görünür — yanında [F] saxla. Yavaş hərəkət et. Sonra yol kənarındakı pusqunu təmizlə və kolonu kəndə qədər müşayiət et.",
                    "Scenario. Deminer task. An engineer convoy must reach " + nm.V1n + ", but the road is mined. Clear two lanes with the metal detector: it beeps faster as you get closer to a mine, and a mine becomes visible from 1.5 metres — hold [F] next to it. Move slowly. Then clear the ambush by the road and escort the convoy to the village."),
                Victory = new[] { T("XÜSUSİ TAPŞIRIQ · İSTEHKAMÇI", "SPECIAL TASK · DEMINER"), T("Keçid təhlükəsizdir!", "The passage is safe!"), T("Yol minalardan təmizləndi, mühəndis kolonu " + nm.V1n + " kəndinə itkisiz çatdı.", "The road was cleared of mines and the engineer convoy reached " + nm.V1n + " without losses.") }
            };
        }

        JObject Col(List<double[]> rd3, string key, string type, int i, int grp, int stage, double speed)
        {
            var path = IPath(rd3, 12);
            var p0 = path[0]; var p1 = path[1];
            path[0] = new[] { p0[0] - (p1[0] - p0[0]) * i * 1.3, p0[1] - (p1[1] - p0[1]) * i * 1.3 };
            return O("key", key, "type", type, "x", rd3[0][0], "z", rd3[0][1], "yaw", Yaw(X2(rd3[0]), X2(rd3[1])), "group", grp, "target", true, "stage", stage, "once", 1, "speed", speed, "path", Path(path));
        }

        Mission Gozcu()
        {
            XZ st0 = Toward(HT, H2, -70);
            Spot("arA", Toward(AR, HT, 14), HT, cnt2, 18, O("wire", false, "props", false));
            var rd3 = World(3);
            var veh = new JArray(VArt(2)); veh.Add(Col(rd3, "c1", "tank", 0, 7, 3, 3)); veh.Add(Col(rd3, "c2", "btr", 1, 7, 3, 3)); veh.Add(Col(rd3, "c3", "btr", 2, 7, 3, 3));
            var SN = O("g1", T("Top 1", "Gun 1"), "g2", T("Top 2", "Gun 2"), "gr", T("«Qrad»", "Grad"), "c1", T("Tank", "Tank"), "c2", T("BTR 1", "APC 1"), "c3", T("BTR 2", "APC 2"));
            XZ wf = Toward(HT, EB, 120);
            var st = new JArray(
                O("id", "tepe", "spawn", new JArray(1), "title", nm.HTn, "obj", T("Yüksəklikdəki müşahidə postuna çat", "Reach the observation post on the height"), "type", "reach", "at", Pt(HT), "r", 5, "cp", Cpt(st0, HT),
                    "hint", T("Yamacda düşmən patrulu var. Çömbələrək daşların arxası ilə qalx.", "There's an enemy patrol on the slope. Climb up crouched, behind the rocks."), "radio", T("Yüksəkliyə çat. Oradan bütün yayla görünür.", "Get to the height. You can see the whole plateau from there.")),
                O("id", "batareya", "xt", "spot", "spawn", new JArray(2), "title", T("Düşmən batareyası", "Enemy battery"), "obj", T("Durbinlə topları tap, koordinatları göndər", "Find the guns through binoculars, send the coordinates"), "at", Pt(HT), "targets", Targets("g1", "g2"), "delay", 7, "cp", Cpt(HT, AR), "names", SN,
                    "hint", T("Nişan al (sağ düymə) — durbin. Hədəfi 2 saniyə mərkəzdə saxla.", "Aim (right button) — binoculars. Keep the target in the centre for 2 seconds."), "radio", T("Artilleriya hazırdır. Koordinatları gözləyirik!", "The artillery is ready. Waiting for coordinates!")),
                O("id", "eks", "type", "defend", "title", T("Kəşfiyyat qrupu", "Recon group"), "obj", T("Yüksəkliyi saxla — düşmən kəşfiyyatı gəlir", "Hold the height — the enemy recon group is coming"), "target", Pt(HT), "group", 3, "waves", heavy ? new JArray(4, 4, 5) : new JArray(3, 4, 4),
                    "waveFrom", O("x", wf.x, "z", wf.z, "spread", 24, "depth", 10), "cp", Cpt(HT, EB),
                    "hint", T("Düşmən səni pelenqlədi. Daşlardan istifadə et.", "The enemy has located you. Use the rocks."), "radio", T("Diqqət! Düşmən kəşfiyyat qrupu yüksəkliyə doğru gəlir!", "Watch out! An enemy recon group is heading for the height!")),
                O("id", "kolon", "xt", "spot", "title", T("Zirehli kolon", "Armoured column"), "obj", T("Şərq yolu ilə gələn kolonu tap və vur", "Find and hit the column on the east road"), "at", Pt(HT), "targets", new JArray("c1", "c2", "c3"), "names", SN.DeepClone(), "delay", 6, "timer", 130, "cp", Cpt(HT, X2(rd3[1])),
                    "failText", T("Kolon kəndə çatdı — tapşırıq uğursuz oldu.", "The column reached the village — the task failed."), "radio", T("Şərqdən zirehli kolon gəlir! Onları kəndə buraxma.", "An armoured column is coming from the east! Don't let them reach the village.")),
                O("id", "cekil", "title", T("Geri çəkil", "Withdraw"), "obj", T("Yüksəklikdən geri çəkil", "Withdraw from the height"), "type", "reach", "at", Pt(st0), "r", 10, "cp", Cpt(HT, st0),
                    "radio", T("Əla iş! Batareya və kolon məhv edildi. Geri çəkil.", "Great work! The battery and the column are destroyed. Withdraw.")));
            return new Mission
            {
                St = st, Veh = veh, Xt = true, XtSq = 0, Card = new JArray(T("Artilleriya kəşfiyyatı", "Artillery spotting"), "eye"), Start = O("x", st0.x, "z", st0.z, "yaw", Yaw(st0, HT)), Wx = "clear", Tod = new JArray(7, 7, 7, 7, 8),
                Title = R.Pick(new[] { T("Gözcü", "Spotter"), T("Koordinatlar", "Coordinates"), T("Atəş düzəlişi", "Fire correction") }),
                Brief = T("Ssenari. Artilleriya kəşfiyyatçısı. " + nm.HTn + "nə çat və durbinlə yayladakı batareyanı tap: nişan al, hədəfi mərkəzdə saxla — koordinatlar göndəriləcək və artilleriyamız zərbə endirəcək. Düşmənin kəşfiyyat qrupu səni axtaracaq — yüksəkliyi saxla. Sonra şərq yolu ilə gələn zirehli kolonu kəndə çatmamış məhv etdir.",
                    "Scenario. Artillery spotter. Reach " + nm.HTn + " and find the battery on the plateau through binoculars: aim and keep the target in the centre — the coordinates will be sent and our artillery will strike. The enemy's recon group will come looking for you — hold the height. Then destroy the armoured column on the east road before it reaches the village."),
                Victory = new[] { T("XÜSUSİ TAPŞIRIQ · GÖZCÜ", "SPECIAL TASK · SPOTTER"), T("Hədəflər məhv edildi!", "Targets destroyed!"), T("Gözcünün koordinatları ilə artilleriya düşmən batareyasını və zirehli kolonu məhv etdi.", "Guided by the spotter's coordinates, the artillery destroyed the enemy battery and the armoured column.") }
            };
        }

        Mission Xilas()
        {
            var r4 = World(4); XZ Wd = Toward(FM, DP, 12);
            var FR = new List<double[]> { new[] { Wd.x, Wd.z } }; FR.AddRange(IPath(r4, 10));
            Spot("fm", Toward(FM, LZ, 6), LZ, cnt2, 18, O("props", false, "wire", false));
            XZ LZs = Toward(LZ, FM, -10), wf = Toward(LZ, FM, 115), wv = Toward(FM, DP, 90);
            var st = new JArray(
                O("id", "ferma", "title", nm.FMn, "obj", T("Fermanı düşməndən təmizlə", "Clear the farm"), "group", 1, "zone", Zone(FM), "cp", Cpt(Toward(FM, LZ, 50), FM),
                    "hint", T("Ferma divarlarla əhatələnib — maşının arxası ilə yaxınlaş.", "The farm is walled in — approach behind the car."), "radio", T("Kəşfiyyatçımız fermanın yanında yaralanıb. Əvvəlcə fermanı təmizlə — yaralını vurmasınlar!", "Our scout was wounded by the farm. Clear the farm first — don't let them hit him!")),
                O("id", "yarali", "type", "rescue", "title", T("Yaralı kəşfiyyatçı", "Wounded scout"), "obj", T("Yaralıya çat və ilk yardım göstər", "Reach the wounded man and give first aid"), "at", O("x", Wd.x, "z", Wd.z, "yaw", .6), "group", 2, "waves", new JArray(3, 3),
                    "waveFrom", O("x", wv.x, "z", wv.z, "spread", 16, "depth", 8), "cp", Cpt(Toward(FM, LZ, 10), Wd),
                    "waveHint", T("Düşmən yaralını aparmağa imkan vermir — əks-hücum! Mövqe tut.", "The enemy won't let you take the wounded man — counter-attack! Hold your position."), "radio", T("Yaralının yanında [F] saxla — qanaxmanı dayandır.", "Hold [F] next to the wounded man — stop the bleeding.")),
                O("id", "evak", "xt", "evac", "type", "overwatch", "title", T("Meydançaya apar", "To the landing zone"), "obj", T("Yaralını vertolyot meydançasına apar", "Take the wounded man to the landing zone"), "groups", new JArray(3, 4), "stopR", 60,
                    "squad", O("path", Path(FR), "n", 1, "speed", 1.7, "hp", 100, "limp", 1), "cp", Cpt(Wd, LZ),
                    "failText", T("Yaralı həlak oldu — tapşırıq uğursuz oldu.", "The wounded man was killed — the task failed."), "hint", T("Yaralı atəş altında yerə yatır. Pusquları ondan əvvəl təmizlə.", "The wounded man drops under fire. Clear the ambushes before he gets there."),
                    "radio", T("Yaralı ayağa qalxdı, amma yavaş gedir. Ondan uzaqlaşma!", "He's on his feet, but slow. Stay close to him!")),
                O("id", "lz", "type", "defend", "title", T("Vertolyot meydançası", "Landing zone"), "obj", T("Vertolyot gələnə qədər meydançanı saxla", "Hold the landing zone until the helicopter arrives"), "target", Pt(LZ), "group", 5, "waves", heavy ? new JArray(4, 4, 5) : new JArray(3, 4, 4),
                    "waveFrom", O("x", wf.x, "z", wf.z, "spread", 22, "depth", 10), "cp", Cpt(LZs, FM),
                    "hint", T("Vertolyot yoldadır. Meydançanı saxla.", "The helicopter is on its way. Hold the landing zone."), "radio", T("Vertolyot 3 dəqiqəyə burada olacaq. Meydançanı saxla!", "The helicopter will be here in 3 minutes. Hold the landing zone!")));
            return new Mission
            {
                St = st, Veh = new JArray(), Xt = true, XtSq = 0, Card = new JArray(T("Yaralının xilası", "Rescue"), "cross"), Start = O("x", LZs.x, "z", LZs.z, "yaw", Yaw(LZ, FM)), Wx = "clear", Tod = new JArray(8, 8, 7, 7),
                Title = R.Pick(new[] { T("Heç kəs geridə qalmır", "Nobody left behind"), T("Təxliyə", "Evacuation"), T("Yaralı kəşfiyyatçı", "The wounded scout") }),
                Brief = T("Ssenari. Xilasetmə. Kəşfiyyatçımız " + nm.FMn + "nın yanında yaralanıb və kömək istəyir. Fermanı təmizlə, yaralıya çat və ilk yardım göstər ([F] saxla). Sonra onu pusqulardan qoruyaraq vertolyot meydançasına apar və vertolyot gələnə qədər meydançanı saxla.",
                    "Scenario. Rescue. Our scout was wounded by " + nm.FMn + " and is calling for help. Clear the farm, reach the wounded man and give first aid (hold [F]). Then take him to the landing zone, protecting him from ambushes, and hold the landing zone until the helicopter arrives."),
                Victory = new[] { T("XÜSUSİ TAPŞIRIQ · XİLAS", "SPECIAL TASK · RESCUE"), T("Yaralı təxliyə edildi!", "The wounded man is evacuated!"), T("Kəşfiyyatçı vertolyotla hospitala çatdırıldı. Heç kəs geridə qalmadı.", "The scout was flown to the hospital by helicopter. Nobody was left behind.") }
            };
        }

        Mission Basqin()
        {
            var V1D = World(1); XZ post = X2(V1D[1]), ex = Toward(DP, V1, -60), st0 = Side(Toward(post, DP, -60), DP, s * 30);
            Spot("dpP", post, st0, cnt2, 14, O("wire", false));
            var night = R.Next() < .5 ? new JArray(14, 14, 14) : new JArray(1, 1, 2);
            var st = new JArray(
                O("id", "post", "title", T("Yoldakı post", "The road post"), "obj", T("Postu səssiz ələ keçir", "Silently take the post"), "group", 1, "zone", Zone(post), "flagAt", new JArray(post.x + 5, post.z + 6), "cp", Cpt(st0, post),
                    "hint", T("Gecədir — düşmən səni gec görür. Çömbəl və səssiz hərəkət et.", "It's night — the enemy is slow to spot you. Crouch and move quietly."), "radio", T("Yolda post var. Anbara qədər görünməməlisən.", "There's a post on the road. You must stay unseen until the depot.")),
                O("id", "anbar", "title", T("Anbar", "The depot"), "obj", T("Anbara partlayıcı qoy", "Plant explosives at the depot"), "type", "stealth", "at", Pt(DP), "atYaw", .3, "group", 2,
                    "alarm", O("group", 3, "hint", T("Həyəcan! " + nm.V1n + " kəndindəki dəstə köməyə gəlir.", "Alarm! The squad in " + nm.V1n + " is coming to help.")), "fuse", 8, "exit", O("x", ex.x, "z", ex.z, "r", 9),
                    "exitObj", T("Meşəyə çəkil", "Withdraw to the woods"), "exitHint", T("Anbar partladı! Çəkil.", "The depot blew up! Withdraw."),
                    "cp", Cpt(post, DP), "hint", T("Keşikçilərin patrul yolunu izlə.", "Watch the guards' patrol route."), "radio", T("Anbar yolun sonundadır. Görünmə.", "The depot is at the end of the road. Don't get spotted.")));
            return new Mission
            {
                St = st, Veh = new JArray(), Start = O("x", st0.x, "z", st0.z, "yaw", Yaw(st0, post)), Lend = O("rifle", O("muzzle", "supp")), Wx = "night", Tod = night,
                Title = R.Pick(new[] { T("Gecə: anbar", "Night: the depot"), T("Gecə basqını", "Night raid"), T("Səssiz addım", "Silent step"), T("Qaranlıqda", "In the dark") }),
                Brief = T("Ssenari. Gecə. Təxribat qrupu yoldakı postu səssiz ələ keçirməli, düşmənin köhnə anbardakı sursatına partlayıcı qoymalı və geri çəkilməlidir. Aşkarlansan, " + nm.V1n + " kəndindəki dəstə köməyə gələcək. Bu missiyada avtomatında səsboğucu var.",
                    "Scenario. Night. A sabotage group must silently take the post on the road, plant explosives on the enemy's ammunition in the old depot and withdraw. If you're spotted, the squad in " + nm.V1n + " will come to help. In this mission your rifle has a suppressor."),
                Victory = new[] { Scen, T("Anbar məhv edildi!", "Depot destroyed!"), T("Təxribat qrupu gecə düşmənin sursat anbarını məhv etdi.", "The sabotage group destroyed the enemy's ammunition depot at night.") }
            };
        }

        Mission Pusqu()
        {
            var rd3 = World(3); XZ mid = new XZ((rd3[1][0] + rd3[2][0]) / 2, (rd3[1][1] + rd3[2][1]) / 2), ap = Side(mid, X2(rd3[2]), s * 26), st0 = Toward(ap, H2, -70);
            Spot("h2", Toward(H2, V1, 9), V1, cnt2, 18);
            var st = new JArray(
                O("id", "mov", "title", T("Pusqu mövqeyi", "Ambush position"), "obj", T("Yolun kənarındakı pusqu mövqeyinə çat", "Reach the ambush position by the road"), "type", "reach", "at", Pt(ap), "r", 8, "cp", Cpt(st0, ap),
                    "radio", T("Düşmənin təchizat kolonu şərq yolu ilə gələcək. Mövqe tut.", "The enemy's supply column will come down the east road. Take position.")),
                O("id", "kolon", "type", "destroy", "title", T("Təchizat kolonu", "Supply column"), "obj", T("Kolonu kəndə çatmamış məhv et", "Destroy the column before it reaches the village"), "targets", new JArray("c1", "c2", "c3"), "group", 3, "timer", 100, "drone", 1, "cp", Cpt(ap, mid),
                    "hint", T("Əvvəlcə BTR-i vur — yük maşınları onsuz dayanır. Qumbaraatan (3) və PUA (B).", "Hit the BTR first. The grenade launcher (3) and the UAV (B)."),
                    "radio", T("Kolon görünür! Atəş!", "The column is in sight! Fire!"), "failText", T("Kolon kəndə çatdı — tapşırıq uğursuz oldu.", "The column reached the village — the task failed.")),
                O("id", "kend2", "title", nm.H2n, "obj", T(nm.H2n + " kəndindəki postu təmizlə", "Clear the post in " + nm.H2n), "group", 4, "zone", Zone(H2), "flagAt", new JArray(H2.x + 6, H2.z + 8), "cp", Cpt(ap, H2),
                    "radio", T("Kolon məhv edildi. İndi kənddəki postu təmizlə.", "The column is destroyed. Now clear the post in the village.")));
            var veh = new JArray(Col(rd3, "c1", "btr", 0, 3, 1, 3.2), Col(rd3, "c2", "truck", 1, 3, 1, 3.2), Col(rd3, "c3", "truck", 2, 3, 1, 3.2));
            string wx = R.Pick(new[] { "dawn", "fog", "clear" });
            return new Mission
            {
                St = st, Veh = veh, Start = O("x", st0.x, "z", st0.z, "yaw", Yaw(st0, ap)), Wx = wx, Tod = TodOf(wx, 3),
                Title = R.Pick(new[] { T("Pusqu", "Ambush"), T("Dar keçid", "The narrow pass"), T("Təchizat yolu", "The supply road") }),
                Brief = T("Ssenari. Düşmənin təchizat kolonu şərq yolu ilə " + nm.H2n + " kəndinə gəlir. Yolun kənarında pusqu qur, kolonu kəndə çatmamış məhv et, sonra kənddəki postu təmizlə.",
                    "Scenario. The enemy's supply column is coming down the east road to " + nm.H2n + ". Set an ambush by the road, destroy the column before it reaches the village, then clear the post in the village."),
                Victory = new[] { Scen, T("Kolon məhv edildi!", "Column destroyed!"), T("Düşmənin təchizat kolonu yolda məhv edildi, post təmizləndi.", "The enemy's supply column was destroyed on the road and the post was cleared.") }
            };
        }

        Mission Mudafie()
        {
            var m = new MB(); XZ from = Toward(V1, H2, 130), pos = Toward(V1, H2, 10);
            Add(m, O("id", "mevqe", "type", "reach", "title", T("Mövqe", "Position"), "obj", T("Kəndin şərq kənarında mövqe tut", "Take up position on the east edge of the village"), "at", Pt(pos), "r", 8, "cp", Cpt(Toward(V1, H2, -8), pos),
                "radio", T("Kəşfiyyat düşmənin hücuma hazırlaşdığını bildirir. Şərq kənarında mövqe tut.", "Recon reports the enemy is getting ready to attack. Take up position on the east edge.")));
            TDefend(m, new Op { P = V1, From = from, Title = T("Gecə hücumu", "Night attack"), ObjT = T("Kəndə gecə hücumunu dəf et", "Repel the night attack on the village"),
                Waves = heavy ? new JArray(4, 5, 5) : lv > .4 ? new JArray(4, 4, 5) : new JArray(3, 4, 4), Radio = T("Düşmən gecə kəndi geri almağa çalışacaq. Mövqe tut!", "The enemy will try to retake the village tonight. Hold your position!") });
            TClear(m, new Op { Id = "post", Key = "h2", P = Toward(H2, V1, 6), From = V1, Title = nm.H2n, ObjT = T("Hücumun gəldiyi postu təmizlə", "Clear the post the attack came from"), Flag = true,
                Radio = T("Hücum dəf edildi. İndi onların postunu götür.", "The attack is repelled. Now take their post.") });
            XZ st0 = Toward(V1, H2, -8);
            return new Mission
            {
                St = m.St, Veh = new JArray(), Start = O("x", st0.x, "z", st0.z, "yaw", Yaw(st0, H2)), Wx = "night", Tod = new JArray(0, 0, 0, 4),
                Title = R.Pick(new[] { T("Sübhə qədər", "Until dawn"), T("Gecə növbəsi", "Night watch"), T("Kəndi saxla", "Hold the village") }),
                Brief = T("Ssenari. Gecə. " + nm.V1n + " kəndi bizimdir, amma kəşfiyyat düşmənin gecə hücuma hazırlaşdığını bildirir. Kəndi dalğa-dalğa gələn hücumdan qoru, səhərə yaxın isə hücumun gəldiyi postu təmizlə.",
                    "Scenario. Night. " + nm.V1n + " is ours, but recon reports the enemy is preparing a night attack. Defend the village against the waves of attackers, and towards dawn clear the post the attack came from."),
                Victory = new[] { Scen, T("Kənd saxlanıldı!", "The village held!"), T("Gecə hücumu dəf edildi, düşmən postu səhərə yaxın təmizləndi.", "The night attack was repelled and the enemy post was cleared at dawn.") }
            };
        }

        Mission Ortuk()
        {
            XZ N_ = g.NEST, pk = Toward(N_, B, -12), st0 = Toward(N_, B, 60), A3 = Wp("A3");
            Spot("v1", Toward(V1, A3, 9), A3, cnt, 20); Spot("v1b", Side(V1, A3, -s * 18), A3, cnt2, 16, O("props", false));
            var SQP = IPath(road0.Skip(2).Take(3).ToList(), 12);
            XZ wv = Toward(N_, V1, 100);
            var st = new JArray(
                O("id", "qaya", "title", nm.OPx, "obj", T("Qayadakı postu təmizlə", "Clear the post on the rock"), "group", 1, "zone", Zone(pk), "cp", Cpt(st0, N_),
                    "hint", T("Avtomatında PSO-1 nişangahı var — uzaqdan atəş aç.", "Your rifle has a PSO-1 scope — shoot from a distance."), "radio", T("Qrup yola çıxır. Qayanı tut — oradan kənd ovcunun içindədir.", "The squad is heading out. Take the rock — from there the village is in the palm of your hand.")),
                O("id", "kend", "type", "overwatch", "title", T("Kəndə doğru", "Towards the village"), "obj", T("Kəşfiyyat qrupunu kəndə çatana qədər qayadan örtük altında saxla", "Cover the recon squad from the rock until it reaches the village"), "groups", new JArray(2, 3),
                    "squad", O("n", 4, "path", Path(SQP), "speed", 2.2, "hp", 100), "cp", Cpt(N_, V1),
                    "hint", T("Atəş altında qrup yerə yatır. Atıcıları nişangahla evlərdə tap.", "Under fire, the squad goes prone. Find the shooters in the houses with the scope."), "radio", T("Qrup hərəkətdədir. Damlara diqqət!", "The squad is on the move. Watch the roofs!")),
                O("id", "eks", "type", "defend", "title", T("Əks-hücum", "Counterattack"), "obj", T("Qayanı saxla — düşmən yamacdan gəlir", "Hold the rock — the enemy is coming up the slope"), "group", 6, "zone", Zone(N_), "target", Pt(N_), "waves", new JArray(3, 4),
                    "waveFrom", O("x", wv.x, "z", wv.z, "spread", 16, "depth", 8), "cp", Cpt(N_, V1),
                    "radio", T("Qayanı aşkar etdilər — yamacdan qalxırlar!", "They've found the rock — they're climbing the slope!")));
            string wx = R.Pick(new[] { "clear", "dusk" });
            return new Mission
            {
                St = st, Veh = new JArray(), Start = O("x", st0.x, "z", st0.z, "yaw", Yaw(st0, N_)), Lend = O("rifle", O("optic", "pso")), Wx = wx, Tod = TodOf(wx, 3),
                Title = R.Pick(new[] { T("Örtük", "Overwatch"), T("Qayadan", "From the rock"), T("Yuxarıdan göz", "Eye above") }),
                Brief = T("Ssenari. Kəşfiyyat qrupu yol ilə " + nm.V1n + " kəndinə gedir. Əvvəlcə " + nm.OPx + "ndakı postu ələ keçir, sonra PSO-1 nişangahlı avtomatla qrupu oradan örtük altında saxla — evlərdə və yol kənarında atıcılar var. Qrup kəndə çatanda düşmən qayaya hücum edəcək — mövqeni saxla.",
                    "Scenario. A recon squad is going down the road to " + nm.V1n + ". First take the post on " + nm.OPx + ", then cover the squad from there with a rifle fitted with a PSO-1 scope — there are shooters in the houses and by the road. When the squad reaches the village the enemy will attack the rock — hold the position."),
                Victory = new[] { Scen, T("Qrup kəndə çatdı!", "The squad reached the village!"), T("Qayadan örtüklə kəşfiyyat qrupu kəndə itkisiz çatdı.", "With cover from the rock, the recon squad reached the village without losses.") }
            };
        }

        Mission Kolon()
        {
            var r0 = road0; XZ A2 = Wp("A2");
            var m2 = new MB { G = 2 };
            THold(m2, new Op { Id = "meydan", Key = "v1", P = V1, From = H2, Title = T("Kənd meydanı", "The village square"), ObjT = T("Meydanı təmizlə və saxla", "Clear and hold the square"), HoldObj = T("Meydanı saxla", "Hold the square"),
                HoldBanner = T("MEYDANI SAXLA", "HOLD THE SQUARE"), Radio = T("Kolon kənddədir. Meydanı saxla — yük boşaldılır.", "The convoy is in the village. Hold the square — they're unloading.") });
            var st = new JArray(O("id", "kolon", "type", "escort", "title", T("Təchizat kolonu", "Supply convoy"), "obj", T("Kolonu " + nm.V1n + " kəndinə qədər müşayiət et", "Escort the convoy to " + nm.V1n), "groups", new JArray(1, 2),
                "convoy", O("types", new JArray("btr", "truck", "truck"), "path", Path(IPath(r0.Take(5).ToList(), 14)), "speed", 4.2, "gap", 13, "hp", 100), "cp", Cpt(X2(r0[0]), A2),
                "hint", T("Kolondan 85 m-dən çox uzaqlaşma. Pusqu yolun döngəsindədir.", "Don't get more than 85 m from the convoy. The ambush is at the bend of the road."), "radio", T("Kolon yola çıxır. Yamaclara diqqət!", "The convoy is moving out. Watch the slopes!")));
            foreach (var x in m2.St) st.Add(x);
            string wx = R.Pick(new[] { "clear", "rain", "fog" });
            return new Mission
            {
                St = st, Veh = new JArray(), Start = O("x", r0[0][0], "z", r0[0][1], "yaw", Yaw(X2(r0[0]), X2(r0[1]))), Wx = wx, Tod = TodOf(wx, 2),
                Title = R.Pick(new[] { T("Kolon", "The convoy"), T("Yol açıqdır", "The road is open"), T("Təchizat", "Supplies") }),
                Brief = T("Ssenari. Təchizat kolonu " + nm.V1n + " kəndinə gedir. Kolonu yol boyu pusqulardan qoru, kənddə meydanı təmizlə və yük boşaldılana qədər saxla.",
                    "Scenario. A supply convoy is heading for " + nm.V1n + ". Protect it from ambushes along the road, clear the village square and hold it while the trucks are unloaded."),
                Victory = new[] { Scen, T("Təchizat çatdırıldı!", "Supplies delivered!"), T("Kolon kəndə itkisiz çatdı, meydan saxlanıldı.", "The convoy reached the village without losses and the square was held.") }
            };
        }

        /// <summary>Armour side mission: the infantry version (SIDE.__armInf) + the vehicle keys that unlock the vehicle version.</summary>
        Mission ArmInf(string kind, JArray vown)
        {
            var m = new MB(); XZ A3 = Wp("A3");
            m.Veh.Add(O("key", "vb1", "type", "btr", "x", V1.x + 8, "z", V1.z - 6, "yaw", Yaw(V1, A3), "group", 1, "target", true));
            TClear(m, new Op { Id = "kend", Key = "v1", P = V1, From = A3, Title = nm.V1n, ObjT = T("Kəndi və BTR-i təmizlə", "Clear the village and the BTR"), TargetsA = new JArray("vb1"),
                Hint = T("BTR-i qumbaraatanla (3) və ya PUA zərbəsi (B) ilə vur.", "Hit the BTR with the grenade launcher (3) or a UAV strike (B).") });
            int gt = m.Ng(); XZ e1 = Side(H2, V1, 16), t40 = Toward(V1, H2, 40);
            m.Veh.Add(O("key", "a1", "type", kind == "tank" ? "tank" : "btr", "x", e1.x, "z", e1.z, "yaw", Yaw(e1, V1), "group", gt, "target", true, "stage", 1, "once", 1, "speed", 2.6,
                "path", Path(IPath(new List<double[]> { new[] { e1.x, e1.z }, new[] { t40.x, t40.z } }, 12))));
            Add(m, O("id", "zireh", "type", "destroy", "title", T("Zirehli texnika", "Armour"), "obj", T("Kəndə gələn texnikanı məhv et", "Destroy the armour coming at the village"), "targets", new JArray("a1"), "group", gt, "timer", 200, "drone", 1, "cp", Cpt(V1, H2),
                "hint", T("Qumbaraatan (3) və PUA zərbəsi (B). Evlərin arxasından vur.", "The grenade launcher (3) and a UAV strike (B). Shoot from behind the houses."), "radio", T("Düşmən texnikası kəndə gəlir! Onu məhv et.", "Enemy armour is coming at the village! Destroy it."),
                "failText", T("Texnika kəndə girdi — bölmə geri çəkildi. Yenidən cəhd et.", "The armour got into the village — the unit fell back. Try again.")));
            TArt(m, new Op { From = H2 });
            var o = new Mission
            {
                St = m.St, Veh = m.Veh, Start = O("x", B.x, "z", B.z, "yaw", Yaw(B, A3)), Wx = "clear", Tod = new JArray(7, 8, 8), Rpg = 4,
                Title = kind == "tank" ? R.Pick(new[] { T("Polad yumruq", "Steel fist"), T("Zirehli zərbə", "Armoured strike"), T("Tank yolu", "Tank road") }) : R.Pick(new[] { T("Zirehli kəşfiyyat", "Armoured recon"), T("Sürətli zərbə", "Fast strike") }),
                Brief = T("Ssenari. " + nm.V1n + " kəndində düşmənin zirehli texnikası var. Kəndi təmizlə, kəndə gələn texnikanı qumbaraatan və PUA ilə məhv et, sonra yayladakı topları sustur.",
                    "Scenario. There is enemy armour in " + nm.V1n + ". Clear the village, destroy the armour coming at it with the grenade launcher and the UAV, then silence the guns on the plateau."),
                Victory = new[] { Scen, T("Zirehli texnika məhv edildi!", "Armour destroyed!"), T("Kənd təmizləndi, düşmən texnikası və toplar məhv edildi.", "The village was cleared and the enemy armour and guns were destroyed.") }
            };
            // the vehicle version's enemy positions are registered when the template is built (before vehV is ever called)
            XZ A2 = Wp("A2");
            if (kind == "tank") { Spot("v1", Toward(V1, A3, 9), A3, cnt, 20); Spot("arA", Toward(AR, H2, 14), H2, cnt2, 18, O("wire", false, "props", false)); }
            else { Spot("v1", Toward(V1, A3, 9), A3, cnt, 20); Spot("h2", Toward(H2, V1, 9), V1, cnt2, 18); }
            o.Vown = vown; o.Card = new JArray(T("Zirehli texnika", "Armour"), "flag");
            o.VehV = kind == "tank" ? TankVersion() : BtrVersion();
            return o;
        }

        static JObject With(JObject a, JObject b) { var o = (JObject)a.DeepClone(); foreach (var p in b.Properties()) o[p.Name] = p.Value.DeepClone(); return o; }
        List<double[]> Pth(XZ a, XZ b) => IPath(new List<double[]> { new[] { a.x, a.z }, new[] { (a.x + b.x) / 2, (a.z + b.z) / 2 }, new[] { b.x, b.z } }, 12);

        /// <summary>SIDE.tank's veh_(own): the tank-platoon version for a player who owns a tank (vk "t90" for the T-90).</summary>
        Func<string, JObject> TankVersion()
        {
            XZ A2 = Wp("A2"), A3 = Wp("A3"), e1 = Side(H2, V1, 20), e2 = Side(H2, V1, -20), t1 = Toward(V1, A3, -30), b0 = Toward(H2, V1, 10);
            JObject Tv(string type, string key, XZ p, double yaw, JObject o) => With(O("key", key, "type", type, "x", p.x, "z", p.z, "yaw", yaw, "group", 1, "target", true), o);
            var veh = new JArray(
                Tv("tank", "a1", e1, Yaw(e1, V1), O("stage", 1, "once", 1, "speed", 3, "path", Path(Pth(e1, Side(V1, A3, 16))))),
                Tv("tank", "a2", e2, Yaw(e2, V1), O("stage", 1, "once", 1, "speed", 3, "path", Path(Pth(e2, Side(V1, A3, -16))))),
                Tv("btr", "b1", b0, Yaw(H2, V1), O("stage", 1, "once", 1, "speed", 3.4, "path", Path(Pth(b0, t1)))),
                Tv("btr", "vb1", new XZ(V1.x + 6, V1.z + 4), Yaw(V1, A3), O("group", 2)));
            foreach (var v in VArt(4)) veh.Add(v);
            var st = new JArray(
                O("id", "xett", "type", "reach", "title", T("Atəş xətti", "Firing line"), "obj", T("Kəndin qarşısında mövqe tut", "Take up position in front of the village"), "at", Pt(A2), "r", 18, "cp", Cpt(B, A2), "radio", T("Düşmən tankları kəndə doğru gəlir. Mövqe tut.", "Enemy tanks are heading for the village. Take up position.")),
                O("id", "hucum", "type", "destroy", "title", T("Zirehli hücum", "Armoured attack"), "obj", T("Hücum edən tankları və BTR-i məhv et", "Destroy the attacking tanks and the BTR"), "targets", new JArray("a1", "a2", "b1"), "group", 1, "cp", Cpt(A2, V1), "radio", T("İki tank və BTR gəlir! Əvvəlcə tankları zirehdələn mərmi ilə vur.", "Two tanks and a BTR coming! Hit the tanks first, with armour-piercing.")),
                O("id", "kend", "title", nm.V1n, "obj", T("Kəndi təmizlə, raket qurğularını məhv et", "Clear the village and the ATGM teams"), "group", 2, "zone", Zone(V1), "targets", new JArray("vb1"), "cp", Cpt(A3, V1), "hint", T("Raket atanlara diqqət — tüstü (G) ilə özünü gizlət.", "Watch out for the missile teams — hide in smoke (G).")),
                O("id", "top", "type", "destroy", "title", T("Toplar", "The guns"), "obj", T("Yayladakı topları məhv et", "Destroy the guns on the plateau"), "targets", Targets("g1", "g2"), "group", 4, "cp", Cpt(V1, AR), "radio", T("Yayladakı toplar kəndi atəşə tutur. Onları məhv et!", "The guns on the plateau are shelling the village. Destroy them!")));
            XZ sp = Toward(B, A2, -12);
            string brief = T("Ssenari. Tank bölüyü. Düşmən zirehli texnikası " + nm.V1n + " kəndinə hücuma keçib. Kəndin qarşısında mövqe tut, hücum edən tankları məhv et, kəndi raket qurğularından təmizlə və yayladakı topları sustur.",
                "Scenario. A tank platoon. Enemy armour is attacking " + nm.V1n + ". Take up position in front of the village, destroy the attacking tanks, clear the village of missile teams and silence the guns on the plateau.");
            return own => O("st", st.DeepClone(), "veh", veh.DeepClone(), "tank", true, "tk", O("B", Pt(B), "SP", O("x", sp.x, "z", sp.z, "r", 24), "AT", new JArray()), "vk", own == "t90" ? "t90" : null,
                "drones", 0, "rpg", 0, "start", O("x", B.x, "z", B.z, "yaw", Yaw(B, A2)), "wx", "clear", "tod", new JArray(7, 7, 8, 8), "brief", brief);
        }

        /// <summary>SIDE.btr's veh_(own): the armoured-carrier version (vk "bmp3" for the BMP-3).</summary>
        Func<string, JObject> BtrVersion()
        {
            XZ A2 = Wp("A2"), A3 = Wp("A3");
            var veh = new JArray(O("key", "vb1", "type", "btr", "x", V1.x + 8, "z", V1.z - 6, "yaw", Yaw(V1, A3), "group", 1, "target", true),
                O("key", "hb1", "type", "btr", "x", H2.x + 6, "z", H2.z + 4, "yaw", Yaw(H2, V1), "group", 2, "target", true));
            var st = new JArray(
                O("id", "yol", "type", "reach", "title", T("Yol", "The road"), "obj", T("Kəndin girişinə çat", "Reach the village entrance"), "at", Pt(A3), "r", 16, "cp", Cpt(B, A3), "radio", T("«Şimşək», kəndə gir. Piyadaya 14,5 mm-lik pulemyotla atəş aç.", "\"Lightning\", go into the village. Fire on the infantry with the 14.5 mm machine gun.")),
                O("id", "kend", "title", nm.V1n, "obj", T("Kəndi və BTR-i təmizlə", "Clear the village and the BTR"), "group", 1, "zone", Zone(V1), "targets", new JArray("vb1"), "cp", Cpt(A3, V1), "hint", T("Raket atanlara diqqət — tüstü (G) ilə özünü gizlət.", "Watch out for the missile teams — hide in smoke (G).")),
                O("id", "kend2", "title", nm.H2n, "obj", T(nm.H2n + " kəndini təmizlə", "Clear " + nm.H2n), "group", 2, "zone", Zone(H2), "targets", new JArray("hb1"), "cp", Cpt(V1, H2), "radio", T("Növbəti hədəf yolun sonundakı kənddir.", "Next target: the village at the end of the road.")));
            XZ sp = Toward(B, A2, -12);
            string brief = T("Ssenari. Zirehli transportyor. " + nm.V1n + " və " + nm.H2n + " kəndlərindəki düşmən postlarını təmizlə. Zirehli texnikanı və raket qurğularını birinci məhv et.",
                "Scenario. An armoured personnel carrier. Clear the enemy posts in " + nm.V1n + " and " + nm.H2n + ". Destroy the armour and the missile teams first.");
            return own => O("st", st.DeepClone(), "veh", veh.DeepClone(), "tank", true, "apc", true, "tk", O("B", Pt(B), "SP", O("x", sp.x, "z", sp.z, "r", 24), "AT", new JArray()), "vk", own == "bmp3" ? "bmp3" : null,
                "drones", 0, "rpg", 0, "start", O("x", B.x, "z", B.z, "yaw", Yaw(B, A2)), "wx", "clear", "tod", new JArray(7, 7, 8), "brief", brief);
        }

        /// <summary>Vehicle versions by side-mission id (only armour missions have one).</summary>
        public readonly Dictionary<string, Func<string, JObject>> VehicleVersions = new Dictionary<string, Func<string, JObject>>();

        List<string> MakeFacts()
        {
            var f = g.D.Facts.Select(q => T(q[0], q[1])).ToList(); var gg = InfData.GeneralFacts.Select(q => T(q[0], q[1])).ToList();
            var o = new List<string> { R.Pick(f) };
            var a = gg.ToList();
            for (int i = 0; i < 2; i++) { int j = (int)Math.Floor(R.Next() * a.Count); o.Add(a[j]); a.RemoveAt(j); }
            if (f.Count > 1 && R.Next() < .5) o[2] = f.First(q => q != o[0]);
            return o;
        }

        /// <summary>The region's own fields that come from the missions (reg.start … reg.victory, missions, facts), as the old game sets them.</summary>
        public JObject RegionJson()
        {
            var tod = (JArray)Main["tod"];
            return O("missions", new JArray(Sides), "infSides", new JArray(Pick), "start", O("x", B.x, "z", B.z, "yaw", Yaw(B, V1)), "stages", Main["stages"], "vehicles", Main["vehicles"],
                "tod", tod, "menuTod", tod[0], "brief", Main["brief"],
                "menuCam", O("x", (B.x + V1.x) / 2, "z", (B.z + V1.z) / 2, "r", 170, "h", g.Biome == "mtn" ? 110 : 80, "look", new JArray(V1.x, 10, V1.z)),
                "victory", O("eyebrow", T("MÜHARİBƏDƏN SONRA · " + UpperAz(dn), "AFTER THE WAR · " + UpperEn(dn)), "title", T(nm.HTn + " bizimdir!", nm.HTn + " is ours!"),
                    "text", T(nm.V1n + " kəndi təmizləndi, " + nm.HTn + "nə bayraq sancıldı. " + nm.OpT + " başa çatdı. Bu missiya oyun ssenarisidir.", nm.V1n + " was cleared and the flag was raised on " + nm.HTn + ". " + nm.OpT + " is complete. This mission is a game scenario.")),
                "facts", new JArray(Facts),
                "spSub", T("MÜHARİBƏDƏN SONRA · " + UpperAz(dn) + " RAYONU", "AFTER THE WAR · " + UpperEn(dn) + " DISTRICT") + "<span class=\"wide-only\"> · " + g.Coords + "</span>",
                "spOcc", T("<div><small>Rayon</small>" + dn + "</div><div class=\"lib\"><small>Əməliyyat</small>" + nm.Ops[0] + "</div>", "<div><small>District</small>" + dn + "</div><div class=\"lib\"><small>Operation</small>" + nm.Ops[1] + "</div>"));
        }
    }
}
