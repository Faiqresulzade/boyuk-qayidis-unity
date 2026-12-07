// T6.4 / E3 / E4 — the mission's end screens, a part of the HUD (same overlay canvas):
//   death     "ŞƏHİD OLDUN" and, after a moment, the free "SON NÖQTƏDƏN DAVAM ET" (Enter / Space / tap / click) and
//             "YENİDƏN BAŞLA" (the map again). The ad revive buttons come with the ads (T12.1).
//   victory   the mission's own eyebrow / title / text, then the score (VictoryScore: kills + the time bonus + the difficulty
//             bonus), kills, head shots, time, the coins (WinCoins) and XP (WinXp) the win pays, and "YENİDƏN OYNA".
// The coins and XP are shown, not yet banked: the profile / save screens (T9.x) take them from MissionDirector.Result.
using BQ.Core;
using BQ.Core.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BQ.Gameplay
{
    public sealed partial class Hud
    {
        /// <summary>What a win pays (computed once when the mission is won).</summary>
        public struct MissionResult { public int Score, Kills, Heads, Seconds, Coins, Xp; }
        public MissionResult Result { get; private set; }

        RectTransform deadPanel, winPanel; Text winEyebrow, winTitle, winText, winStats, winPay, winRank;
        RectTransform btnContinue, btnRestart, btnAgain; Image btnContinueBg;
        bool winShown; float winT; CanvasGroup winGroup;

        RectTransform Button(string name, Transform parent, Vector2 pos, Vector2 size, string label, bool primary)
        {
            var bg = Img(name, parent, CC, CC, pos, size, primary ? new Color(1f, .835f, .29f, .95f) : new Color(1, 1, 1, .16f));
            var t = Txt("l", bg.transform, CC, CC, Vector2.zero, size, 19, TextAnchor.MiddleCenter, primary ? new Color(.1f, .1f, .08f) : Color.white, FontStyle.Bold, false);
            t.text = label; return bg.rectTransform;
        }

        void BuildScreens()
        {
            // death: below "ŞƏHİD OLDUN"
            deadPanel = Rt("deadPanel", root, CC, CC, Vector2.zero, Vector2.zero);
            btnContinue = Button("btnContinue", deadPanel, new Vector2(0, -50), new Vector2(380, 54), "SON NÖQTƏDƏN DAVAM ET", true);
            btnRestart = Button("btnRestart", deadPanel, new Vector2(0, -116), new Vector2(380, 46), "YENİDƏN BAŞLA", false);
            deadPanel.gameObject.SetActive(false);

            // victory
            winPanel = Rt("winPanel", root, CC, CC, Vector2.zero, Vector2.zero); winGroup = winPanel.gameObject.AddComponent<CanvasGroup>();
            var dim = Img("dim", winPanel, CC, CC, Vector2.zero, new Vector2(4000, 4000), new Color(0, 0, 0, .55f));
            winEyebrow = Txt("eyebrow", winPanel, CC, CC, new Vector2(0, 190), new Vector2(900, 30), 20, TextAnchor.MiddleCenter, Gold, FontStyle.Bold);
            winTitle = Txt("title", winPanel, CC, CC, new Vector2(0, 142), new Vector2(1000, 60), 46, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            winText = Txt("text", winPanel, CC, CC, new Vector2(0, 52), new Vector2(820, 90), 20, TextAnchor.UpperCenter, new Color(1, 1, 1, .92f));
            winText.horizontalOverflow = HorizontalWrapMode.Wrap; winText.verticalOverflow = VerticalWrapMode.Overflow;
            winStats = Txt("stats", winPanel, CC, CC, new Vector2(-150, -60), new Vector2(360, 150), 21, TextAnchor.UpperLeft, Color.white);
            winPay = Txt("pay", winPanel, CC, CC, new Vector2(150, -60), new Vector2(360, 150), 26, TextAnchor.UpperLeft, Gold, FontStyle.Bold);
            winRank = Txt("rank", winPanel, CC, CC, new Vector2(0, -128), new Vector2(900, 28), 20, TextAnchor.MiddleCenter, new Color(1, 1, 1, .9f), FontStyle.Bold);
            btnAgain = Button("btnAgain", winPanel, new Vector2(0, -186), new Vector2(320, 54), "YENİDƏN OYNA", true);
            winPanel.gameObject.SetActive(false);

            // the pause (Esc / the touch menu button later): the world stands still (timeScale 0), two choices
            pausePanel = Rt("pausePanel", root, CC, CC, Vector2.zero, Vector2.zero);
            Img("dim", pausePanel, CC, CC, Vector2.zero, new Vector2(4000, 4000), new Color(0, 0, 0, .62f));
            Txt("title", pausePanel, CC, CC, new Vector2(0, 110), new Vector2(800, 60), 44, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold).text = "PAUZA";
            btnResume = Button("btnResume", pausePanel, new Vector2(0, 20), new Vector2(380, 54), "DAVAM ET", true);
            btnSettings = Button("btnSettings", pausePanel, new Vector2(0, -46), new Vector2(380, 46), "PARAMETRLƏR", false);
            btnMenu = Button("btnMenu", pausePanel, new Vector2(0, -106), new Vector2(380, 46), "MENYUYA QAYIT", false);
            btnLayout = Button("btnLayout", pausePanel, new Vector2(0, -166), new Vector2(380, 46), "DÜYMƏLƏRİN YERİ", false);   // touch only
            pausePanel.gameObject.SetActive(false);
            settings = new SettingsPanel(root, true, () => pc.ApplySettings());
            fpsText = Txt("fps", root, BR, BR, new Vector2(-26, 150), new Vector2(200, 22), 15, TextAnchor.LowerRight, new Color(1, 1, 1, .7f), FontStyle.Bold);
            fpsText.gameObject.SetActive(false);

            // the stage clock (top right, under the kill feed's first lines it would clash: above them)
            clockText = Txt("clock", root, TR, TR, new Vector2(-26, -20), new Vector2(300, 28), 22, TextAnchor.UpperRight, Color.white, FontStyle.Bold);
            clockText.gameObject.SetActive(false);

            // the failure: the stage again from its start, or the map from the beginning
            failPanel = Rt("failPanel", root, CC, CC, Vector2.zero, Vector2.zero);
            Img("dim", failPanel, CC, CC, Vector2.zero, new Vector2(4000, 4000), new Color(0, 0, 0, .6f));
            Txt("title", failPanel, CC, CC, new Vector2(0, 120), new Vector2(1000, 60), 44, TextAnchor.MiddleCenter, new Color(1, .35f, .3f), FontStyle.Bold).text = "TAPŞIRIQ UĞURSUZ OLDU";
            failText = Txt("text", failPanel, CC, CC, new Vector2(0, 52), new Vector2(820, 90), 22, TextAnchor.UpperCenter, new Color(1, 1, 1, .95f));
            failText.horizontalOverflow = HorizontalWrapMode.Wrap;
            btnRetry = Button("btnRetry", failPanel, new Vector2(0, -60), new Vector2(380, 54), "YENİDƏN CƏHD ET", true);
            btnRestart2 = Button("btnRestart2", failPanel, new Vector2(0, -126), new Vector2(380, 46), "YENİDƏN BAŞLA", false);
            failPanel.gameObject.SetActive(false);

            // the hold prompt (defusing a mine …): under the crosshair, a text and a progress bar
            promptText = Txt("prompt", root, CC, CC, new Vector2(0, -70), new Vector2(500, 28), 20, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            promptBg = Img("promptBg", root, CC, CC, new Vector2(0, -96), new Vector2(200, 7), new Color(1, 1, 1, .25f));
            promptBar = Img("promptBar", root, CC, CC, new Vector2(-100, -96), new Vector2(0, 7), Gold);
            promptBar.rectTransform.pivot = new Vector2(0, .5f);
            promptText.gameObject.SetActive(false); promptBg.gameObject.SetActive(false); promptBar.gameObject.SetActive(false);
        }

        Text promptText; Image promptBg, promptBar;
        RectTransform failPanel, btnRetry, btnRestart2, pausePanel, btnResume, btnMenu, btnSettings; Text failText, clockText, fpsText;
        RectTransform btnLayout;
        bool paused; SettingsPanel settings; float fpsT, fpsAcc; int fpsN;

        /// <summary>A panel that needs the mouse is up (pause, settings, an end screen): the cursor is free; else locked for the look.</summary>
        void UpdateCursor(bool uiOpen)
        {
            if (Application.isMobilePlatform || pc.useSimulated || (pc.touch != null && pc.touch.forceShow)) return;
            var want = uiOpen ? CursorLockMode.None : CursorLockMode.Locked;
            if (Cursor.lockState != want) Cursor.lockState = want;
            if (Cursor.visible != uiOpen) Cursor.visible = uiOpen;
        }

        void UpdateFps()
        {
            bool on = GameSettings.ShowFps; if (fpsText.gameObject.activeSelf != on) fpsText.gameObject.SetActive(on);
            if (!on) return;
            fpsAcc += Time.unscaledDeltaTime; fpsN++;
            if (fpsAcc >= .5f) { fpsText.text = Mathf.RoundToInt(fpsN / fpsAcc) + " FPS"; fpsAcc = 0; fpsN = 0; }
        }

        void SetPaused(bool on)
        {
            paused = on; Time.timeScale = on ? 0 : 1; pausePanel.gameObject.SetActive(on);
            if (on) btnLayout.gameObject.SetActive(pc.touch != null && pc.touch.Active);
        }

        /// <summary>Esc: pause / resume. Not while an end screen is up. Returns true while paused (the other screens wait).</summary>
        bool UpdatePause()
        {
            if (settings.Open) { settings.Tick(); return true; }
            if (pc.touch != null && pc.touch.Editing) return true;   // the layout editor holds the screen (its HAZIR ends it)
            var kb = Keyboard.current; bool press = Pressed(out var at);
            bool endScreen = winShown || (md != null && md.Runner != null && md.Runner.IsFailed) || (pc != null && pc.Motor.Dead && md != null && md.DeadTime > 1.1f);
            if (!paused)
            {
                if (!endScreen && kb != null && kb.escapeKey.wasPressedThisFrame) SetPaused(true);
                return false;
            }
            if ((kb != null && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || (press && Hit(btnResume, at))) SetPaused(false);
            else if (press && Hit(btnSettings, at)) settings.Show();
            else if (press && btnLayout.gameObject.activeInHierarchy && Hit(btnLayout, at)) { paused = false; pausePanel.gameObject.SetActive(false); pc.touch.BeginEdit(); }
            else if (press && Hit(btnMenu, at)) { Time.timeScale = 1; SceneManager.LoadScene(GameFlow.BootScene); }
            return paused;
        }

        void UpdateClockAndFail()
        {
            if (md == null || md.Runner == null || clockText == null) return;
            var tm = md.Runner.Timer; bool showClock = tm != null && !winShown && !md.Runner.IsFailed;
            if (clockText.gameObject.activeSelf != showClock) clockText.gameObject.SetActive(showClock);
            if (showClock)
            {
                int s = Mathf.CeilToInt((float)tm.Value);
                clockText.text = $"VAXT  {s / 60}:{s % 60:00}";
                clockText.color = s < 30 ? Color.Lerp(new Color(1, .3f, .27f), Color.white, .5f + .5f * Mathf.Sin(Time.time * 8)) : Color.white;
                for (int i = 0; i < feed.Count; i++) feed[i].rectTransform.anchoredPosition = new Vector2(-26, -58 - i * 26);   // the feed under the clock
            }
            else for (int i = 0; i < feed.Count; i++) feed[i].rectTransform.anchoredPosition = new Vector2(-26, -26 - i * 26);
            bool failed = md.Runner.IsFailed && !winShown;
            if (failPanel.gameObject.activeSelf != failed)
            {
                failPanel.gameObject.SetActive(failed);
                if (failed) { failText.text = md.FailText ?? ""; deadPanel.gameObject.SetActive(false); }
            }
            if (!failed) return;
            var kb = Keyboard.current; bool press = Pressed(out var at);
            if ((kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || (press && Hit(btnRetry, at))) md.Retry();
            else if ((press && Hit(btnRestart2, at)) || (kb != null && kb.rKey.wasPressedThisFrame)) Restart();
        }

        void UpdatePrompt()
        {
            if (promptText == null || md == null) return;
            string p = winShown ? null : md.PromptText;
            bool on = p != null && !pc.Motor.Dead;
            if (promptText.gameObject.activeSelf != on) { promptText.gameObject.SetActive(on); promptBg.gameObject.SetActive(on); promptBar.gameObject.SetActive(on); }
            if (!on) return;
            bool press = md.PromptProgress < 0;   // a press (a crate, a note), not a hold
            promptText.text = press ? $"<color=#ffd54a>[F]</color> {p}" : $"<color=#ffd54a>[F]</color> basıb saxla — {p}";
            if (promptBar.gameObject.activeSelf == press) { promptBar.gameObject.SetActive(!press); promptBg.gameObject.SetActive(!press); }
            promptBar.rectTransform.sizeDelta = new Vector2(200 * Mathf.Clamp01(md.PromptProgress), 7);
        }

        /// <summary>A tap / click / key this frame: its screen point (and true) or false.</summary>
        static bool Pressed(out Vector2 at)
        {
            at = default;
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) { at = ts.primaryTouch.position.ReadValue(); return true; }
            var ms = Mouse.current;
            if (ms != null && ms.leftButton.wasPressedThisFrame) { at = ms.position.ReadValue(); return true; }
            return false;
        }
        static bool Hit(RectTransform r, Vector2 at) => RectTransformUtility.RectangleContainsScreenPoint(r, at, null);

        static void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().path);

        void UpdateScreens(PlayerMotor m)
        {
            if (deadPanel == null) return;
            UpdateFps();
            bool deadUi = pc.Motor.Dead && md != null && md.DeadTime > 1.1f;
            UpdateCursor(paused || BagOpen || winShown || deadUi || (md != null && md.Runner != null && md.Runner.IsFailed));
            if (UpdatePause()) return;
            if (UpdateBag()) return;
            UpdatePrompt(); UpdateClockAndFail();
            var kb = Keyboard.current; bool press = Pressed(out var at);
            // ---- death
            bool showDead = m.Dead && md != null && md.DeadTime > 1.1f && !winShown && !(md.Runner != null && md.Runner.IsFailed);
            if (deadPanel.gameObject.activeSelf != showDead) deadPanel.gameObject.SetActive(showDead);
            if (showDead)
            {
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) md.Respawn();
                else if (press && Hit(btnContinue, at)) md.Respawn();
                else if (press && Hit(btnRestart, at)) Restart();
                else if (kb != null && kb.rKey.wasPressedThisFrame) Restart();
            }
            // ---- victory
            if (md != null && md.Runner != null && md.Runner.Victory && !winShown && !KillCam.Active) ShowWin();
            if (!winShown) return;
            winT += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(winT / .8f);
            winPanel.localScale = Vector3.one * Mathf.Lerp(.96f, 1, a); winGroup.alpha = a;
            if (winT > 1f && ((kb != null && (kb.enterKey.wasPressedThisFrame)) || (press && Hit(btnAgain, at)))) Restart();
        }

        void ShowWin()
        {
            winShown = true; winT = 0;
            var v = md.Runner.Map["victory"] as Newtonsoft.Json.Linq.JObject;
            string diff = md.Difficulty;
            int secs = Mathf.RoundToInt((float)md.Elapsed);
            int score = Economy.VictoryScore(md.Score, secs, diff, 1);
            int coins = Economy.WinCoins(diff, 1) + md.Kills * Economy.KillCoins(diff);
            int xp = Economy.Xp(score, 0.1, false);
            Result = new MissionResult { Score = score, Kills = md.Kills, Heads = md.Heads, Seconds = secs, Coins = coins, Xp = xp };
            winEyebrow.text = Up((string)v?["eyebrow"] ?? "");
            winTitle.text = (string)v?["title"] ?? "QƏLƏBƏ";
            winText.text = (string)v?["text"] ?? "";
            winStats.text = $"XAL\n<color=#ffffff><size=30><b>{score}</b></size></color>\nÖLDÜRÜLƏN  <b>{md.Kills}</b>\nBAŞDAN  <b>{md.Heads}</b>\nVAXT  <b>{secs / 60}:{secs % 60:00}</b>";
            string mapId = md.Map != null && md.Map.info != null ? md.Map.info.id : null;
            var aw = Profile.AwardWin(Result, mapId, md.missionId);
            int dayBonus = DailyProfile.OnWin(Result, mapId, (md.missionId ?? "main").Split('@')[0], "normal", md.Runner != null ? md.Runner.Silent : 0, DailyProfile.Pool);
            winPay.text = $"+{coins + aw.RankCoins + dayBonus} COIN\n+{xp} XP" + (dayBonus > 0 ? $"\n<size=16>GÜNÜN MİSSİYASI +{dayBonus}</size>" : "");
            winRank.text = aw.NewRank != null ? $"YENİ RÜTBƏ: <color=#ffd54a>{aw.NewRank}</color>" + (string.IsNullOrEmpty(aw.Reward) ? "" : $"   ·   {aw.Reward}")
                : $"RÜTBƏ: {Profile.RankName}" + (Profile.XpToNext > 0 ? $"   ·   növbətiyə {Profile.XpToNext} XP" : "");
            deadPanel.gameObject.SetActive(false);
            winPanel.SetAsLastSibling(); winPanel.gameObject.SetActive(true);
        }
    }
}
