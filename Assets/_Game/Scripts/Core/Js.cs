// JavaScript semantics the old game relies on, reproduced exactly (parity with 2.9.16).
// BQ.Core has no UnityEngine reference: it also compiles and is tested with plain dotnet (tools/dotnet).
using System;
using System.Text;

namespace BQ.Core
{
    public static class Js
    {
        const char DottedCapitalI = (char)0x0130;      // 'İ'
        const char CombiningDotAbove = (char)0x0307;

        /// <summary>JS Math.round: halves go towards +infinity (Math.round(-2.5) = -2, Math.round(2.5) = 3).
        /// C# Math.Round defaults to banker's rounding — never use it for parity values.</summary>
        public static double Round(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) return x;
            return Math.Floor(x + 0.5);
        }

        public static int RoundInt(double x) => (int)Round(x);

        /// <summary>JS `x | 0` for values inside int range (truncation towards zero).</summary>
        public static int OrZero(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) return 0;
            return unchecked((int)(long)Math.Truncate(x));
        }

        /// <summary>White space as JS String.prototype.trim and the regex class \s see it.</summary>
        public static bool IsSpace(char c)
        {
            switch (c)
            {
                case (char)0x09: case (char)0x0A: case (char)0x0B: case (char)0x0C: case (char)0x0D: case (char)0x20:
                case (char)0xA0: case (char)0x1680: case (char)0x2028: case (char)0x2029: case (char)0x202F: case (char)0x205F:
                case (char)0x3000: case (char)0xFEFF:
                    return true;
            }
            return c >= (char)0x2000 && c <= (char)0x200A;
        }

        public static string Trim(string s)
        {
            int a = 0, b = s.Length - 1;
            while (a <= b && IsSpace(s[a])) a++;
            while (b >= a && IsSpace(s[b])) b--;
            return s.Substring(a, b - a + 1);
        }

        /// <summary>JS toLowerCase (locale independent, Unicode full mapping). The only unconditional multi-char mapping
        /// that matters for Azerbaijani / Latin / Cyrillic text is U+0130 'İ' → "i̇" (i + U+0307); everything else is
        /// the simple invariant mapping. (Context-dependent Greek final sigma is not used by the game.)</summary>
        public static string ToLower(string s)
        {
            var sb = new StringBuilder(s.Length + 4);
            foreach (char c in s)
            {
                if (c == DottedCapitalI) sb.Append('i').Append(CombiningDotAbove);
                else sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>FNV-1a 32 over UTF-8 bytes, as the old game computes with Math.imul(h, 0x01000193) >>> 0.</summary>
        public static uint Fnv1a32(string s)
        {
            uint h = 0x811c9dc5;
            foreach (byte b in Encoding.UTF8.GetBytes(s))
            {
                h ^= b;
                h = unchecked(h * 0x01000193);
            }
            return h;
        }
    }
}
