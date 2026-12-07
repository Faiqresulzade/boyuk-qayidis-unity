// T6.9 — the loading screen: the map's scene loads in the background (LoadSceneAsync) behind a screen with the map's date and
// name, the chosen mission, one of the map's facts and a progress bar, instead of the menu freezing for the 15+ s of the load.
using System.Collections;
using System.Linq;
using BQ.Data;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BQ.Gameplay.Ui;

namespace BQ.Gameplay
{
    public sealed partial class GameFlow
    {
        RectTransform loading; Image loadBar; Text loadPct;
        public bool Loading { get; private set; }

        IEnumerator LoadMission(MapInfo m, string path, MissionInfo mi)
        {
            Loading = true;
            menu.gameObject.SetActive(false); brief.gameObject.SetActive(false);
            loading = Rt("loading", canvas.transform, CC, CC, Vector2.zero, Vector2.zero); Stretch(loading);
            Img("bg", loading, CC, CC, Vector2.zero, new Vector2(4000, 4000), new Color(.045f, .06f, .05f, 1));
            Txt("eye", loading, CC, CC, new Vector2(0, 150), new Vector2(1000, 26), 20, TextAnchor.MiddleCenter, Gold, FontStyle.Bold).text = Up(m.date ?? "") + "  ·  " + (m.coords ?? "");
            Txt("name", loading, CC, CC, new Vector2(0, 92), new Vector2(1100, 84), 66, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold).text = m.nameAz;
            Txt("mission", loading, CC, CC, new Vector2(0, 36), new Vector2(1000, 26), 20, TextAnchor.MiddleCenter, new Color(1, 1, 1, .8f)).text = mi != null ? MissionTitle(mi) : "";
            string fact = "";
            try { var facts = m.defJson != null ? JObject.Parse(m.defJson.text)["facts"] as JArray : null; if (facts != null && facts.Count > 0) fact = (string)facts[Random.Range(0, facts.Count)]; } catch { }
            Txt("fact", loading, CC, CC, new Vector2(0, -40), new Vector2(820, 90), 17, TextAnchor.UpperCenter, new Color(1, 1, 1, .62f), FontStyle.Italic, true).text = fact;
            Img("barBg", loading, CC, CC, new Vector2(0, -150), new Vector2(520, 6), new Color(1, 1, 1, .15f));
            loadBar = Img("bar", loading, CC, new Vector2(0, .5f), new Vector2(-260, -150), new Vector2(0, 6), Gold);
            loadPct = Txt("pct", loading, CC, CC, new Vector2(0, -176), new Vector2(300, 22), 16, TextAnchor.MiddleCenter, new Color(1, 1, 1, .7f));
            loadPct.text = "YÜKLƏNİR…";
            yield return null; yield return null;   // the screen is drawn before the heavy work starts
            var op = SceneManager.LoadSceneAsync(path);
            if (op == null) { Debug.LogError("[BQ] səhnə yüklənmədi: " + path); Loading = false; yield break; }
            while (!op.isDone)
            {
                float p = Mathf.Clamp01(op.progress / .9f);
                loadBar.rectTransform.sizeDelta = new Vector2(520 * p, 6); loadPct.text = $"YÜKLƏNİR…  {Mathf.RoundToInt(p * 100)}%";
                yield return null;
            }
        }
    }
}
