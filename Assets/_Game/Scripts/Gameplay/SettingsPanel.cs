// K5 — the settings screen, one panel for the main menu and the pause menu: rows with ◄ value ► (tap the left half to lower /
// switch, the right half to raise / switch; ← → on the keyboard, ↑ ↓ to move, Esc / Enter / the button to close). Every change
// is saved (GameSettings) and applied at once (PlayerController.ApplySettings in a mission).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static BQ.Gameplay.Ui;

namespace BQ.Gameplay
{
    public sealed class SettingsPanel
    {
        sealed class Row { public string label; public Func<string> value; public Action<int> change; public RectTransform rt; public Image bg; public Text txt; }
        readonly List<Row> rows = new List<Row>();
        RectTransform root, btnClose; int sel; readonly Action onChanged; readonly bool inMission;
        public bool Open { get; private set; }

        public SettingsPanel(Transform parent, bool inMission, Action onChanged)
        {
            this.onChanged = onChanged; this.inMission = inMission;
            root = Rt("settings", parent, CC, CC, Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            Img("dim", root, CC, CC, Vector2.zero, new Vector2(4000, 4000), new Color(.04f, .05f, .045f, inMission ? .92f : 1f));
            Img("band", root, TL, TL, Vector2.zero, new Vector2(4000, 5), Gold);
            Txt("title", root, TC, TC, new Vector2(0, -56), new Vector2(800, 60), 44, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold).text = "PARAMETRLƏR";

            Add("Kamera", () => GameSettings.ThirdPerson ? "Üçüncü şəxs" : "Birinci şəxs", d => GameSettings.ThirdPerson = !GameSettings.ThirdPerson);
            Add("Həssaslıq", () => GameSettings.Sens.ToString("0.0"), d => GameSettings.Sens = Mathf.Round((GameSettings.Sens + d * .1f) * 10) / 10f);
            Add("Nişan həssaslığı", () => GameSettings.SensAds.ToString("0.00"), d => GameSettings.SensAds = Mathf.Round((GameSettings.SensAds + d * .05f) * 20) / 20f);
            Add("Y oxunu çevir", () => GameSettings.InvertY ? "Açıq" : "Bağlı", d => GameSettings.InvertY = !GameSettings.InvertY);
            Add("Səs", () => Mathf.RoundToInt(GameSettings.Volume * 100) + " %", d => GameSettings.Volume = Mathf.Round((GameSettings.Volume + d * .1f) * 10) / 10f);
            Add("Keyfiyyət", () => QualityName(), d => { int n = QualitySettings.names.Length; int q = GameSettings.Quality < 0 ? QualitySettings.GetQualityLevel() : GameSettings.Quality; GameSettings.Quality = Mathf.Clamp(q + d, 0, n - 1); });
            Add("FPS göstər", () => GameSettings.ShowFps ? "Açıq" : "Bağlı", d => GameSettings.ShowFps = !GameSettings.ShowFps);
            Add("Avto-atəş (toxunma)", () => GameSettings.AutoFire ? "Açıq" : "Bağlı", d => GameSettings.AutoFire = !GameSettings.AutoFire);
            Add("Giroskop", () => GameSettings.GyroNames[GameSettings.Gyro], d => GameSettings.Gyro += d);
            Add("Dil", () => BQ.Core.Loc.En ? "English" : "Azərbaycanca", d => LocRuntime.SetLang(BQ.Core.Loc.En ? "az" : "en"));
            Add("Giroskop həssaslığı", () => GameSettings.SensGyro.ToString("0.0"), d => GameSettings.SensGyro = Mathf.Round((GameSettings.SensGyro + d * .1f) * 10) / 10f);

            btnClose = Button("close", root, BC, new Vector2(0, 60), new Vector2(320, 54), "BAĞLA", true, out _);
            Txt("hint", root, BC, BC, new Vector2(0, 24), new Vector2(900, 22), 15, TextAnchor.MiddleCenter, new Color(1, 1, 1, .5f)).text = "↑ ↓  sətir  ·  ← →  dəyiş  ·  Esc";
            root.gameObject.SetActive(false);
        }

        static string QualityName()
        {
            var n = QualitySettings.names; int q = GameSettings.Quality < 0 ? QualitySettings.GetQualityLevel() : GameSettings.Quality;
            return n.Length == 0 ? "—" : n[Mathf.Clamp(q, 0, n.Length - 1)];
        }

        void Add(string label, Func<string> value, Action<int> change)
        {
            int i = rows.Count;
            var bg = Img("row" + i, root, TC, TC, new Vector2(0, -108 - i * 47), new Vector2(640, 40), new Color(1, 1, 1, .08f));   // eleven rows above BAĞLA (1280×720)
            Txt("l", bg.transform, CC, CC, new Vector2(-150, 0), new Vector2(300, 40), 18, TextAnchor.MiddleLeft, new Color(1, 1, 1, .85f), FontStyle.Bold).text = label;
            var v = Txt("v", bg.transform, CC, CC, new Vector2(170, 0), new Vector2(300, 40), 20, TextAnchor.MiddleRight, Gold, FontStyle.Bold);
            rows.Add(new Row { label = label, value = value, change = change, rt = bg.rectTransform, bg = bg, txt = v });
        }

        public void Show() { Open = true; root.gameObject.SetActive(true); sel = 0; Refresh(); }
        public void Hide() { Open = false; root.gameObject.SetActive(false); GameSettings.Save(); }

        void Refresh()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].txt.text = "◄  " + rows[i].value() + "  ►";
                rows[i].bg.color = i == sel ? new Color(1f, .835f, .29f, .2f) : new Color(1, 1, 1, .08f);
            }
        }

        void Change(int row, int dir) { rows[row].change(dir); GameSettings.Apply(); onChanged?.Invoke(); Refresh(); }

        /// <summary>One frame of input while open (unscaled: the pause stops the clock). Returns true when closed this frame.</summary>
        public bool Tick()
        {
            if (!Open) return false;
            var kb = Keyboard.current; Vector2 at = default; bool press = false;
            var ts = Touchscreen.current; var ms = Mouse.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) { at = ts.primaryTouch.position.ReadValue(); press = true; }
            else if (ms != null && ms.leftButton.wasPressedThisFrame) { at = ms.position.ReadValue(); press = true; }
            if (kb != null)
            {
                if (kb.downArrowKey.wasPressedThisFrame) { sel = (sel + 1) % rows.Count; Refresh(); }
                if (kb.upArrowKey.wasPressedThisFrame) { sel = (sel + rows.Count - 1) % rows.Count; Refresh(); }
                if (kb.leftArrowKey.wasPressedThisFrame) Change(sel, -1);
                if (kb.rightArrowKey.wasPressedThisFrame) Change(sel, 1);
                if (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) { Hide(); return true; }
            }
            if (!press) return false;
            if (Hit(btnClose, at)) { Hide(); return true; }
            for (int i = 0; i < rows.Count; i++)
                if (Hit(rows[i].rt, at))
                {
                    sel = i;
                    var c = new Vector3[4]; rows[i].rt.GetWorldCorners(c);
                    Change(i, at.x < (c[0].x + c[2].x) / 2 ? -1 : 1);
                }
            return false;
        }
    }
}
