// Endless-region names, 1:1 with the old game: village list __IVL (prefix+noun, "-lı" words, prefix+word; one fixed
// shuffle), operation-name order __IOPO, district cycle __iDistrict, village/height pickers. Vectors: inf_names.json.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BQ.Core.Inf
{
    public static class InfNameGen
    {
        /// <summary>First letter upper-cased with the Azerbaijani rule (i → İ, ı → I).</summary>
        public static string CapAz(string t)
        {
            if (string.IsNullOrEmpty(t)) return t;
            char c = t[0];
            string u = c == 'i' ? "İ" : c == 'ı' ? "I" : char.ToUpperInvariant(c).ToString();
            return u + t.Substring(1);
        }

        /// <summary>__iLi: suffix -lı/-li/-lu/-lü by the last vowel.</summary>
        public static string Li(string w)
        {
            string low = Js.ToLower(w), vs = "aıoueəiöü";
            char v = 'a';
            for (int i = low.Length - 1; i >= 0; i--) if (vs.IndexOf(low[i]) >= 0) { v = low[i]; break; }
            return w + ("aı".IndexOf(v) >= 0 ? "lı" : "eəi".IndexOf(v) >= 0 ? "li" : "ou".IndexOf(v) >= 0 ? "lu" : "lü");
        }

        public static readonly string[][] Villages = BuildVillages();
        public static readonly int[] OpOrder = BuildOpOrder();

        static string[][] BuildVillages()
        {
            var o = new List<string[]>();
            foreach (var p in InfData.Prefixes) foreach (var q in InfData.Nouns) o.Add(new[] { p[0] + q[0], p[1] + q[1] });
            var seen = new HashSet<string>();
            foreach (var p in InfData.LiWords.Concat(InfData.Nouns.Select(q => new[] { CapAz(q[0]), CapAz(q[1]) })))
            {
                string w = Li(p[0]);
                if (seen.Add(w)) o.Add(new[] { w, p[1] + "li" });
            }
            var re = new Regex("^(Qara|Ağ|Göy|Sarı|Qızıl|Yeni|Köhnə|Uzun|Ala|Boz)$");
            foreach (var p in InfData.Prefixes.Where(q => re.IsMatch(q[0])))
                foreach (var q in InfData.LiWords) o.Add(new[] { p[0] + Js.ToLower(q[0]), p[1] + Js.ToLower(q[1]) });
            new Rng(31337).Shuffle(o);
            return o.ToArray();
        }

        static int[] BuildOpOrder()
        {
            var a = Enumerable.Range(0, InfData.OpNames.Length).ToList();
            new Rng(80817).Shuffle(a);
            return a.ToArray();
        }

        /// <summary>__iDistrict(n): a shuffled cycle of the districts, never the same one twice in a row.</summary>
        public static District District(int n)
        {
            var ds = InfData.Districts; int C = ds.Length, cyc = (n - 1) / C;
            var a = Enumerable.Range(0, C).ToList();
            new Rng(5113 + cyc * 977).Shuffle(a);
            if (cyc > 0) { var p = District(cyc * C); if (ds[a[0]] == p) (a[0], a[1]) = (a[1], a[0]); }
            return ds[a[(n - 1) % C]];
        }

        static readonly string[][] Sizes = { new[] { "Yuxarı", "Upper" }, new[] { "Aşağı", "Lower" }, new[] { "Böyük", "Big" }, new[] { "Kiçik", "Little" } };

        public static string[] VillageK(int k, int i, Rng R)
        {
            var v = Villages[((k - 1) * 3 + i) % Villages.Length];
            string az = v[0], en = v[1];
            if (R.Next() < .2) { var w = R.Pick(Sizes); az = w[0] + " " + az; en = w[1] + " " + en; }
            return new[] { az, en };
        }

        static readonly Regex HeightPre = new Regex("^(Qara|Ağ|Göy|Sarı|Qızıl|Daş|Boz|Ala|Uzun|Soyuq|Yaşıl)$");
        static readonly string[][] HeightKinds = { new[] { "qaya", "gaya", "rock" }, new[] { "təpə", "tepe", "hill" }, new[] { "yal", "yal", "ridge" }, new[] { "dağ", "dagh", "mountain" } };

        public static string[] Height(Rng R, string biome)
        {
            if (R.Next() < .45)
            {
                int m = biome == "mtn" ? 1500 + (int)Math.Floor(R.Next() * 1300) : biome == "riv" ? 620 + (int)Math.Floor(R.Next() * 900) : 280 + (int)Math.Floor(R.Next() * 420);
                return new[] { m + " yüksəkliyi", "Height " + m };
            }
            var p = R.Pick(InfData.Prefixes.Where(q => HeightPre.IsMatch(q[0])).ToList());
            var q2 = R.Pick(HeightKinds);
            return new[] { p[0] + q2[0] + " yüksəkliyi", p[1] + q2[1] + " height" };
        }
    }
}
