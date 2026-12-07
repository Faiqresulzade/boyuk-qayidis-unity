// T9.8 — the language at run time: the az → en table (Resources/Lang/en.json, tools/lang/build.js) loaded before the first scene,
// the saved choice (bq.lang; none yet: the phone's language, K6) applied, and every UI Text on screen put into the language just before the canvases
// are drawn (Canvas.willRenderCanvases): the code keeps writing Azerbaijani, the player reads English. Each Text's own source text
// is kept, so switching back to Azerbaijani (Settings → Dil) restores it at once.
using System.Collections.Generic;
using BQ.Core;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BQ.Gameplay
{
    public sealed class LocRuntime : MonoBehaviour
    {
        public const string KLang = "bq.lang";
        static LocRuntime inst;
        sealed class Entry { public string src, shown; }
        readonly Dictionary<Text, Entry> seen = new Dictionary<Text, Entry>();
        Text[] texts = new Text[0]; float scanT;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Loc.Count == 0)
            {
                var ta = Resources.Load<TextAsset>("Lang/en");
                if (ta != null)
                {
                    var o = JObject.Parse(ta.text); var l = new List<KeyValuePair<string, string>>(o.Count);
                    foreach (var p in o) l.Add(new KeyValuePair<string, string>(p.Key, (string)p.Value));
                    Loc.Load(l);
                }
                else Debug.LogWarning("[BQ-LANG] Resources/Lang/en.json yoxdur");
            }
            Loc.Set(PlayerPrefs.GetString(KLang, DeviceLang()));
            if (inst == null)
            {
                var go = new GameObject("LocRuntime"); DontDestroyOnLoad(go); go.hideFlags = HideFlags.HideInHierarchy;
                inst = go.AddComponent<LocRuntime>();
            }
        }

        /// <summary>K6: no choice yet — the phone's language: Azerbaijani, Turkish, Russian (and the unknown ones, as Azerbaijani phones
        /// report: Unity has no Azerbaijani) → az, any other → en.</summary>
        public static string DeviceLang()
        {
            var s = Application.systemLanguage;
            return s == SystemLanguage.Turkish || s == SystemLanguage.Russian || s == SystemLanguage.Unknown ? "az" : "en";
        }

        /// <summary>Choose and keep the language ("az" / "en").</summary>
        public static void SetLang(string lang)
        {
            if (Loc.Count == 0 || inst == null) Boot();
            PlayerPrefs.SetString(KLang, lang == "en" ? "en" : "az"); PlayerPrefs.Save();
            Loc.Set(lang);
        }

        void OnEnable() { Canvas.willRenderCanvases += Apply; Loc.Changed += Redo; }
        void OnDisable() { Canvas.willRenderCanvases -= Apply; Loc.Changed -= Redo; }

        /// <summary>The language changed: every Text back to its source, then into the new language.</summary>
        void Redo()
        {
            foreach (var kv in seen) if (kv.Key != null && ReferenceEquals(kv.Key.text, kv.Value.shown)) kv.Key.text = kv.Value.src;
            seen.Clear(); scanT = 0; Apply();
        }

        void Apply()
        {
            if (!Loc.En) return;
            if ((scanT -= Time.unscaledDeltaTime) <= 0)
            {
                scanT = .3f;
                texts = FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                if (seen.Count > 2000) seen.Clear();
            }
            foreach (var t in texts)
            {
                if (t == null) continue;
                string cur = t.text;
                if (string.IsNullOrEmpty(cur)) continue;
                if (seen.TryGetValue(t, out var e) && (ReferenceEquals(cur, e.shown) || cur == e.shown)) continue;
                string tr = Loc.T(cur);
                if (e == null) seen[t] = e = new Entry();
                e.src = cur; e.shown = tr;
                if (!ReferenceEquals(tr, cur) && tr != cur) t.text = tr;
                e.shown = t.text;
            }
        }
    }
}
