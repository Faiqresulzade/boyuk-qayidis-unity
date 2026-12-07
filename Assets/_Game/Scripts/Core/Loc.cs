// T9.8 — the language (az / en). The game's texts stay Azerbaijani in the code and the map data; English comes from the old game's
// own az → en tables (data/export/strings: base, dom, defs — every pair the old page swapped) plus the new game's own lines
// (data/lang/en_extra.json), merged by tools/lang/build.js into Resources/Lang/en.json.
// T(text) looks a text up as a whole, then piece by piece: rich-text tags kept, lines, " · " parts; each piece exactly, by its
// upper case (the old tables hold "Parametrlər", the menu shows "PARAMETRLƏR"), with its numbers as "#" ("DALĞA # / #"),
// with a leading name as "#" ("# şəhid oldu…") and "Label: rest" as two pieces. What is not found stays Azerbaijani.
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace BQ.Core
{
    public static class Loc
    {
        public static readonly string[] Langs = { "az", "en" };
        /// <summary>"az" (the default, as the old game) or "en".</summary>
        public static string Lang { get; private set; } = "az";
        public static bool En => Lang == "en";
        public static event Action Changed;

        static readonly Dictionary<string, string> en = new Dictionary<string, string>();
        static readonly Dictionary<string, string> enUp = new Dictionary<string, string>();
        static readonly Dictionary<string, string> cache = new Dictionary<string, string>();
        public static int Count => en.Count;

        public static void Set(string lang)
        {
            lang = lang == "en" ? "en" : "az";
            if (lang == Lang) return;
            Lang = lang; cache.Clear(); Changed?.Invoke();
        }

        public static void Clear() { en.Clear(); enUp.Clear(); cache.Clear(); }

        /// <summary>az → en pairs (later ones win).</summary>
        public static void Load(IEnumerable<KeyValuePair<string, string>> pairs)
        {
            foreach (var kv in pairs)
            {
                if (string.IsNullOrWhiteSpace(kv.Key) || kv.Value == null) continue;
                string k = kv.Key.Trim(), v = kv.Value.Trim();
                en[k] = v; enUp[Up(k)] = v;
                // the same pair as a template when both sides carry the same numbers ("Mərhələ 1 / 7" → "Mərhələ # / #")
                var nk = new List<string>(); var nv = new List<string>();
                string tk = Num.Replace(k, m => { nk.Add(m.Value); return "#"; }), tv = Num.Replace(v, m => { nv.Add(m.Value); return "#"; });
                if (nk.Count > 0 && string.Join("|", nk) == string.Join("|", nv) && !en.ContainsKey(tk)) { en[tk] = tv; enUp[Up(tk)] = tv; }
            }
            cache.Clear();
        }

        /// <summary>The Azerbaijani upper case (i → İ, ı → I; no culture data needed on the phone).</summary>
        public static string Up(string s) => s.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant();
        static bool IsUpper(string s) { bool letter = false; foreach (char c in s) { if (char.IsLetter(c)) { letter = true; if (char.IsLower(c)) return false; } } return letter; }

        /// <summary>The text in the current language.</summary>
        public static string T(string az)
        {
            if (!En || string.IsNullOrEmpty(az)) return az;
            if (cache.TryGetValue(az, out var hit)) return hit;
            string r = Tags(az);
            if (cache.Count > 4000) cache.Clear();
            cache[az] = r;
            return r;
        }

        /// <summary>Always English (tests, tools), whatever the language.</summary>
        public static string ToEn(string az) { var l = Lang; Lang = "en"; try { return Tags(az); } finally { Lang = l; } }

        static readonly Regex Tag = new Regex("<[^>]+>");
        static string Tags(string s)
        {
            if (Lookup(s.Trim(), out var whole)) return Keep(s, whole);
            if (s.IndexOf('<') < 0) return Lines(s);
            var sb = new StringBuilder(); int at = 0;
            foreach (Match m in Tag.Matches(s)) { sb.Append(Lines(s.Substring(at, m.Index - at))); sb.Append(m.Value); at = m.Index + m.Length; }
            sb.Append(Lines(s.Substring(at)));
            return sb.ToString();
        }

        static readonly string[] Seps = { "  ·  ", " · ", "   ", "  " };
        static string Lines(string s)
        {
            if (s.Trim().Length == 0) return s;
            if (s.IndexOf('\n') >= 0) { var ls = s.Split('\n'); for (int i = 0; i < ls.Length; i++) ls[i] = Lines(ls[i]); return string.Join("\n", ls); }
            if (Piece(s, out var r)) return r;
            // a list item: "•  text"
            int b0 = 0; while (b0 < s.Length && char.IsWhiteSpace(s[b0])) b0++;
            if (b0 < s.Length && (s[b0] == '•' || s[b0] == '–'))
            {
                int b1 = b0 + 1; while (b1 < s.Length && char.IsWhiteSpace(s[b1])) b1++;
                if (b1 < s.Length) return s.Substring(0, b1) + Lines(s.Substring(b1));
            }
            foreach (var sep in Seps)
                if (s.Contains(sep))
                {
                    var ps = s.Split(new[] { sep }, StringSplitOptions.None);
                    for (int i = 0; i < ps.Length; i++) ps[i] = Lines(ps[i]);
                    return string.Join(sep, ps);
                }
            int c = s.IndexOf(": ", StringComparison.Ordinal);
            if (c > 0 && c < s.Length - 2)
            {
                string a = s.Substring(0, c), b = s.Substring(c + 2);
                bool fa = Piece(a, out var ta), fb = Piece(b, out var tb);
                if (fa || fb) return (fa ? ta : a) + ": " + (fb ? tb : Lines(b));
            }
            return s;
        }

        /// <summary>The text with its leading / trailing spaces put back around the translation.</summary>
        static string Keep(string src, string tr)
        {
            int a = 0; while (a < src.Length && char.IsWhiteSpace(src[a])) a++;
            int b = src.Length; while (b > a && char.IsWhiteSpace(src[b - 1])) b--;
            return src.Substring(0, a) + tr + src.Substring(b);
        }

        static readonly Regex Num = new Regex(@"[+−-]?\d+(?:[.,:]\d+)*");
        static readonly Regex Lead = new Regex(@"^([A-ZƏÖÜÇŞĞİ][a-zəöüçşğıi]+)(?=[\s:,-])");

        /// <summary>One piece (no line breaks): exact, upper case, numbers as #, a leading name as #.</summary>
        static bool Piece(string s, out string r)
        {
            r = s; string k = s.Trim(); if (k.Length == 0) return false;
            if (Lookup(k, out var t)) { r = Keep(s, t); return true; }
            var nums = new List<string>();
            string kn = Num.Replace(k, m => { nums.Add(m.Value); return "#"; });
            if (nums.Count > 0 && Lookup(kn, out t) && Fill(t, nums, out t)) { r = Keep(s, t); return true; }
            var lead = Lead.Match(kn);
            if (lead.Success)
            {
                string kl = "#" + kn.Substring(lead.Length);
                var all = new List<string> { lead.Value }; all.AddRange(nums);
                if (Lookup(kl, out t) && Fill(t, all, out t)) { r = Keep(s, t); return true; }
            }
            return false;
        }

        static bool Lookup(string k, out string v)
        {
            if (en.TryGetValue(k, out v)) return true;
            if (IsUpper(k) && enUp.TryGetValue(k, out v)) { v = v.ToUpperInvariant(); return true; }
            if (enUp.TryGetValue(Up(k), out v)) return true;
            return false;
        }

        static bool Fill(string t, List<string> vals, out string r)
        {
            int i = 0; var sb = new StringBuilder();
            foreach (char c in t) { if (c == '#' && i < vals.Count) sb.Append(vals[i++]); else sb.Append(c); }
            r = sb.ToString(); return i == vals.Count;
        }
    }
}
