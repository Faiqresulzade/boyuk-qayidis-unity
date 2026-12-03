// Radio voice file key (old game __voK, formulas/vo.js): the mp3 for a radio line is vo/<key>.mp3.
//   t = String(t).normalize("NFC").trim().toLowerCase().replace(/\d+/g,"#").replace(/\s+/g," ")
//   key = fnv1a32(utf8(t)) as 8 lowercase hex digits
using System.Text;

namespace BQ.Core
{
    public static class VoKey
    {
        public static string Normalize(string text)
        {
            string t = Js.ToLower(Js.Trim((text ?? "").Normalize(NormalizationForm.FormC)));
            var sb = new StringBuilder(t.Length);
            for (int i = 0; i < t.Length;)
            {
                char c = t[i];
                if (c >= '0' && c <= '9')                       // JS \d is ASCII digits only
                {
                    while (i < t.Length && t[i] >= '0' && t[i] <= '9') i++;
                    sb.Append('#');
                }
                else if (Js.IsSpace(c))
                {
                    while (i < t.Length && Js.IsSpace(t[i])) i++;
                    sb.Append(' ');
                }
                else { sb.Append(c); i++; }
            }
            return sb.ToString();
        }

        public static string Of(string text) => Js.Fnv1a32(Normalize(text)).ToString("x8");
    }
}
