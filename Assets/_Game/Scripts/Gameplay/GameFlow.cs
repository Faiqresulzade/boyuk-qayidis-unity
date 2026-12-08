// T6.9 / K2 — the way into the game, on the Boot scene: the main menu (the maps as cards) and the brief (the map's own date,
// coordinates, brief and facts, the missions to pick, START) that loads the map's scene with the chosen mission
// (GameFlow.MissionId, read by MissionDirector). The way back is the pause menu in a mission (Hud.Screens).
// Input: mouse / touch on the cards and buttons, or ← → ↑ ↓ / Enter / Esc.
using System.Collections.Generic;
using System.Linq;
using BQ.Data;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BQ.Gameplay.Ui;

namespace BQ.Gameplay
{
    public sealed partial class GameFlow : MonoBehaviour
    {
        public MapCatalog catalog;
        public const string BootScene = "Assets/_Game/Scenes/Boot.unity";
        /// <summary>The mission to run in the next map scene ("main", "main@night", …); null = the scene's own default.</summary>
        public static string MissionId;

        sealed class Card { public MapInfo map; public RectTransform rt; public Image bg; }
        readonly List<Card> cards = new List<Card>();
        sealed class MBtn { public MissionInfo mi; public RectTransform rt; public Image bg; }
        readonly List<MBtn> mbtns = new List<MBtn>();
        Canvas canvas; RectTransform menu, brief, btnStart, btnBack, mission; Image startBg;
        Text bEye, bName, bText, bFacts; MapInfo cur; int sel, msel; bool inBrief;
        SettingsPanel settings; RectTransform btnSettings; Text profile;

        void Start()
        {
            Time.timeScale = 1; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;   // back from a mission: the mouse is free
            GameSettings.Apply();
            if (catalog != null) Profile.Tables = catalog.tables;
            if (catalog == null || catalog.maps.Count == 0) { Debug.LogWarning("[BQ] GameFlow: xəritə kataloqu boşdur"); enabled = false; return; }
            canvas = Canvas("Menu", transform);
            FitScreen();
            Build();
            settings = new SettingsPanel(canvas.transform, false, null);
            RefreshProfile();
            BuildDaily();
            Show(false);
        }

        // ------------------------------------------------------------------------------------------------ build
        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        internal static string MissionTitle(MissionInfo m)
        {
            if (m.id == "main") return "Əsas missiya";   // (MissionInfo.title of the main mission is its first stage's name)
            if (m.id == "main@night") return "Əsas missiya · gecə (səssiz tüfəng)"; if (m.id == "main@sniper") return "Əsas missiya · snayper"; if (m.id == "endless") return "Sonsuz müdafiə";
            if (!string.IsNullOrEmpty(m.title)) return m.title;
            return m.id;
        }

        void Build()
        {
            var root = canvas.transform;
            Img("bg", root, CC, CC, Vector2.zero, new Vector2(4000, 4000), new Color(.045f, .06f, .05f, 1));
            Img("band", root, TL, TL, new Vector2(0, 0), new Vector2(4000, 5), Gold);

            // ---- the menu
            menu = Rt("menu", root, CC, CC, Vector2.zero, Vector2.zero); Stretch(menu);
            Txt("eyebrow", menu, TC, TC, new Vector2(0, -70), new Vector2(900, 28), 20, TextAnchor.MiddleCenter, Gold, FontStyle.Bold).text = "AZƏRBAYCAN · QARABAĞ";
            Txt("title", menu, TC, TC, new Vector2(0, -104), new Vector2(1100, 90), 74, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold).text = "BÖYÜK QAYIDIŞ";
            profile = Txt("profile", menu, TR, TR, new Vector2(-40, -26), new Vector2(700, 24), 18, TextAnchor.MiddleRight, new Color(1, 1, 1, .85f), FontStyle.Bold);
            Txt("sub", menu, TC, TC, new Vector2(0, -206), new Vector2(900, 28), 20, TextAnchor.MiddleCenter, new Color(1, 1, 1, .75f)).text = "XƏRİTƏ SEÇ";
            var maps = catalog.maps.Where(m => m != null).OrderBy(m => m.order).ToList();
            float w = 330, gap = 26, total = maps.Count * w + (maps.Count - 1) * gap;
            for (int i = 0; i < maps.Count; i++)
            {
                var m = maps[i]; float x = -total / 2 + w / 2 + i * (w + gap);
                var bg = Img("card" + i, menu, CC, CC, new Vector2(x, 6), new Vector2(w, 220), new Color(1, 1, 1, .08f));
                Img("top", bg.transform, TC, TC, Vector2.zero, new Vector2(w, 5), Gold);
                Txt("date", bg.transform, TC, TC, new Vector2(0, -30), new Vector2(w - 30, 24), 17, TextAnchor.MiddleCenter, Gold, FontStyle.Bold).text = Up(m.date ?? "");
                Txt("name", bg.transform, CC, CC, new Vector2(0, 28), new Vector2(w - 20, 60), 40, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold).text = m.nameAz;
                var ms = m.missions != null ? m.missions.Count(q => q.id != "endless") : 0;
                Txt("meta", bg.transform, BC, BC, new Vector2(0, 54), new Vector2(w - 30, 22), 16, TextAnchor.MiddleCenter, new Color(1, 1, 1, .7f)).text = m.coords ?? "";
                Txt("count", bg.transform, BC, BC, new Vector2(0, 26), new Vector2(w - 30, 22), 16, TextAnchor.MiddleCenter, new Color(1, 1, 1, .7f)).text = ms + " missiya";
                if (Profile.IsDone(m.id)) Txt("done", bg.transform, BC, BC, new Vector2(0, 96), new Vector2(w - 30, 22), 16, TextAnchor.MiddleCenter, new Color(.55f, .9f, .5f), FontStyle.Bold).text = "✔  TAMAMLANDI";
                cards.Add(new Card { map = m, rt = bg.rectTransform, bg = bg });
            }
            Txt("hint", menu, BC, BC, new Vector2(0, 16), new Vector2(900, 24), 16, TextAnchor.MiddleCenter, new Color(1, 1, 1, .55f)).text = "← →  seç  ·  Enter  ·  P  parametrlər  ·  və ya toxun";
            btnSettings = Button("settings", menu, BR, new Vector2(-60, 60), new Vector2(240, 46), "PARAMETRLƏR", false, out _, 18);

            // ---- the brief
            brief = Rt("brief", root, CC, CC, Vector2.zero, Vector2.zero); Stretch(brief);
            bEye = Txt("eyebrow", brief, TL, TL, new Vector2(120, -84), new Vector2(1000, 26), 20, TextAnchor.UpperLeft, Gold, FontStyle.Bold);
            bName = Txt("name", brief, TL, TL, new Vector2(120, -112), new Vector2(1000, 84), 70, TextAnchor.UpperLeft, Color.white, FontStyle.Bold);
            bText = Txt("text", brief, TL, TL, new Vector2(120, -216), new Vector2(700, 200), 21, TextAnchor.UpperLeft, new Color(1, 1, 1, .94f), FontStyle.Normal, true);
            bFacts = Txt("facts", brief, TL, TL, new Vector2(120, -450), new Vector2(700, 200), 16, TextAnchor.UpperLeft, new Color(1, 1, 1, .62f), FontStyle.Normal, true);
            mission = Rt("missions", brief, TR, TR, new Vector2(-110, -110), new Vector2(380, 400));
            Txt("mh", mission, TL, TL, new Vector2(0, 0), new Vector2(380, 24), 17, TextAnchor.UpperLeft, Gold, FontStyle.Bold).text = "MİSSİYA";
            btnStart = Button("start", brief, BR, new Vector2(-110, 24), new Vector2(380, 50), "BAŞLA", true, out startBg, 22);
            btnBack = Button("back", brief, TL, new Vector2(120, -22), new Vector2(150, 40), "← GERİ", false, out _, 17);   // top left: the facts run to the bottom on a short screen
            BuildSquad();
        }

        /// <summary>The menu canvas fits the height on screens wider than 16:9 (a 20:9 phone gets room at the sides instead of the title on
        /// the cards and the brief's squad row on BAŞLA) and the width on narrower ones (a 4:3 tablet keeps the three cards on screen).</summary>
        void FitScreen()
        {
            var cs = canvas != null ? canvas.GetComponent<CanvasScaler>() : null; if (cs == null) return;
            float want = Screen.width >= Screen.height * 16f / 9f ? 1 : 0;
            if (cs.matchWidthOrHeight != want) cs.matchWidthOrHeight = want;
        }

        static string Up(string s) => s.Replace("i", "İ").ToUpperInvariant();

        // ------------------------------------------------------------------------------------------------ screens
        void Show(bool briefOn)
        {
            inBrief = briefOn; menu.gameObject.SetActive(!briefOn); brief.gameObject.SetActive(briefOn);
            if (!briefOn) Hilite();
        }

        void Hilite()
        {
            for (int i = 0; i < cards.Count; i++) cards[i].bg.color = i == sel ? new Color(1f, .835f, .29f, .22f) : new Color(1, 1, 1, .08f);
        }

        void OpenBrief(MapInfo m)
        {
            cur = m; Show(true);
            JObject def = null; try { def = m.defJson != null ? JObject.Parse(m.defJson.text) : null; } catch { }
            bEye.text = Up(m.date ?? "") + "  ·  " + (m.coords ?? "");
            bName.text = m.nameAz;
            bText.text = (string)def?["brief"] ?? "";
            var facts = def?["facts"] as JArray;
            bFacts.text = facts == null ? "" : string.Join("\n\n", facts.Select(f => "•  " + (string)f));
            foreach (var b in mbtns) Destroy(b.rt.gameObject);
            mbtns.Clear(); msel = 0;
            // the main mission and the side missions made of the stage kinds the runner plays (the night / sniper variants need their own
            // time of day and weather in the scene; endless, escort, overwatch, rescue come with their stage kinds)
            var list = (m.missions ?? new List<MissionInfo>()).Where(q => q.id == "main" || (q.json != null && BQ.Core.Mission.MissionRunner.Supports(JObject.Parse(q.json.text))))
                .OrderBy(q => q.id == "main" ? 0 : q.id.StartsWith("main@") ? 1 : q.id == "endless" ? 3 : 2).ThenBy(q => q.id).ToList();   // the main mission first (selected), the endless last
            for (int i = 0; i < list.Count; i++)
            {
                var rt = Button("m" + i, mission, TL, new Vector2(0, -32 - i * MissionStep), new Vector2(380, MissionStep - 6), MissionTitle(list[i]), false, out var bg, 16);   // compact: a wide phone is ~580 units tall
                mbtns.Add(new MBtn { mi = list[i], rt = rt, bg = bg });
            }
            PlaceSquad(list.Count);
            HiliteMissions();
        }

        const int MissionStep = 38;

        void HiliteMissions()
        {
            for (int i = 0; i < mbtns.Count; i++) mbtns[i].bg.color = i == msel ? new Color(1f, .835f, .29f, .35f) : new Color(1, 1, 1, .12f);
            HiliteSquad();
        }

        void StartMission()
        {
            if (cur == null) return;
            if (Loading) return;
            var mi = mbtns.Count > 0 ? mbtns[msel].mi : null;
            MissionId = mi != null ? mi.id : null;
            StartCoroutine(LoadMission(cur, cur.scenePath, mi));
        }

        // ------------------------------------------------------------------------------------------------ input
        void Update()
        {
            if (Loading) return;
            FitScreen();   // (a phone turned, a window resized)
            TickSquadMsg(Time.unscaledDeltaTime);
            if (settings != null && settings.Open) { settings.Tick(); return; }
            var kb = Keyboard.current; Vector2 at = default; bool press = false;
            var ts = Touchscreen.current; var ms = Mouse.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) { at = ts.primaryTouch.position.ReadValue(); press = true; }
            else if (ms != null && ms.leftButton.wasPressedThisFrame) { at = ms.position.ReadValue(); press = true; }

            if (!inBrief)
            {
                if (press && Hit(btnSettings, at)) { settings.Show(); return; }
                if (DailyInput(press, at)) return;
                if (kb != null)
                {
                    if (kb.pKey.wasPressedThisFrame) { settings.Show(); return; }
                    if (kb.rightArrowKey.wasPressedThisFrame) { sel = (sel + 1) % cards.Count; Hilite(); }
                    if (kb.leftArrowKey.wasPressedThisFrame) { sel = (sel + cards.Count - 1) % cards.Count; Hilite(); }
                    if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) OpenBrief(cards[sel].map);
                }
                if (press) for (int i = 0; i < cards.Count; i++) if (Hit(cards[i].rt, at)) { sel = i; Hilite(); OpenBrief(cards[i].map); break; }
                return;
            }
            if (kb != null)
            {
                if (kb.downArrowKey.wasPressedThisFrame && mbtns.Count > 0) { msel = (msel + 1) % mbtns.Count; HiliteMissions(); }
                if (kb.upArrowKey.wasPressedThisFrame && mbtns.Count > 0) { msel = (msel + mbtns.Count - 1) % mbtns.Count; HiliteMissions(); }
                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) { StartMission(); return; }
                if (kb.escapeKey.wasPressedThisFrame) { Show(false); return; }
            }
            if (!press) return;
            if (Hit(btnStart, at)) { StartMission(); return; }
            if (Hit(btnBack, at)) { Show(false); return; }
            if (SquadInput(at)) return;
            for (int i = 0; i < mbtns.Count; i++) if (Hit(mbtns[i].rt, at)) { msel = i; HiliteMissions(); }
        }
    }
}
