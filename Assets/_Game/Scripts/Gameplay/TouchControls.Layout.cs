// K4 — "Düymələrin yeri": the touch buttons moved where the thumbs want them (the old bq_layout). From the pause menu
// (DÜYMƏLƏRİN YERİ): the game holds still, a button follows the finger (or the mouse) while it is dragged, HAZIR keeps the
// places (PlayerPrefs bq.layout: "id:right,bottom;…" in the layout's own units), SIFIRLA puts the defaults back.
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BQ.Gameplay
{
    public sealed partial class TouchControls
    {
        public const string KLayout = "bq.layout";
        public bool Editing { get; private set; }
        RectTransform editBar, editDone, editReset; Btn dragging; Vector2 dragOffset;

        void Place(Btn b) { b.rt.anchoredPosition = new Vector2(-b.right * u, b.bottom * u); }

        /// <summary>The saved places over the defaults (unknown ids are skipped; a broken entry keeps the default).</summary>
        public void LoadLayout()
        {
            foreach (var b in btns) { b.right = b.defRight; b.bottom = b.defBottom; }
            var saved = PlayerPrefs.GetString(KLayout, "");
            foreach (var part in saved.Split(';'))
            {
                var kv = part.Split(':'); if (kv.Length != 2) continue;
                var b = btns.Find(x => x.id == kv[0]); if (b == null) continue;
                var xy = kv[1].Split(',');
                if (xy.Length == 2 && float.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float r) && float.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float bo))
                { b.right = r; b.bottom = bo; }
            }
            foreach (var b in btns) Place(b);
        }

        public void SaveLayout()
        {
            var parts = new List<string>();
            foreach (var b in btns) if (b.right != b.defRight || b.bottom != b.defBottom)
                parts.Add(b.id + ":" + b.right.ToString("0.#", CultureInfo.InvariantCulture) + "," + b.bottom.ToString("0.#", CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(KLayout, string.Join(";", parts)); PlayerPrefs.Save();
        }

        public void ResetLayout() { foreach (var b in btns) { b.right = b.defRight; b.bottom = b.defBottom; Place(b); } PlayerPrefs.DeleteKey(KLayout); }

        /// <summary>Moves a button (layout units from the bottom-right corner), kept on the screen.</summary>
        public void Move(string id, float right, float bottom)
        {
            var b = btns.Find(x => x.id == id); if (b == null) return;
            float maxR = Mathf.Max(0, Screen.width / u - b.size), maxB = Mathf.Max(0, Screen.height / u - b.size);
            b.right = Mathf.Round(Mathf.Clamp(right, 0, maxR)); b.bottom = Mathf.Round(Mathf.Clamp(bottom, 0, maxB)); Place(b);
        }

        public Vector2 Pos(string id) { var b = btns.Find(x => x.id == id); return b == null ? Vector2.zero : new Vector2(b.right, b.bottom); }

        public void BeginEdit()
        {
            if (canvas == null) Build();
            Editing = true; Time.timeScale = 0;
            foreach (var b in btns) { b.finger = -1; b.on = false; if (b.id == "air" || b.id == "rev") b.rt.gameObject.SetActive(true); }   // every button, HAVA and QALDIR too
            if (editBar == null)
            {
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                editBar = NewRect("editBar", canvas.transform, new Vector2(.5f, 1), new Vector2(0, -12 * u), new Vector2(560 * u, 92 * u), new Color(0, 0, 0, .7f));
                Label(editBar, font, "Düyməni barmaqla sürüşdür", new Vector2(0, 24 * u), 15);
                editDone = NewRect("done", editBar, new Vector2(.5f, .5f), new Vector2(-90 * u, -18 * u), new Vector2(150 * u, 36 * u), new Color(1f, .835f, .29f, .95f));
                Label(editDone, font, "HAZIR", Vector2.zero, 15, new Color(.1f, .1f, .08f));
                editReset = NewRect("reset", editBar, new Vector2(.5f, .5f), new Vector2(90 * u, -18 * u), new Vector2(150 * u, 36 * u), new Color(1, 1, 1, .2f));
                Label(editReset, font, "SIFIRLA", Vector2.zero, 15, Color.white);
            }
            editBar.gameObject.SetActive(true);
        }

        public void EndEdit(bool save)
        {
            if (save) SaveLayout(); else LoadLayout();
            Editing = false; dragging = null; Time.timeScale = 1;
            if (editBar != null) editBar.gameObject.SetActive(false);
            foreach (var b in btns) b.img.color = Color.white;
        }

        RectTransform NewRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var o = new GameObject(name, typeof(RectTransform), typeof(Image)); o.layer = UiLayer; o.transform.SetParent(parent, false);
            var r = (RectTransform)o.transform; r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(.5f, anchor.y); r.anchoredPosition = pos; r.sizeDelta = size;
            var i = o.GetComponent<Image>(); i.color = c; i.raycastTarget = false; return r;
        }

        void Label(RectTransform parent, Font font, string text, Vector2 pos, int fs, Color? c = null)
        {
            var o = new GameObject("t", typeof(RectTransform), typeof(Text)); o.layer = UiLayer; o.transform.SetParent(parent, false);
            var r = (RectTransform)o.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; r.anchoredPosition = pos;
            var t = o.GetComponent<Text>(); t.font = font; t.text = text; t.alignment = TextAnchor.MiddleCenter; t.color = c ?? Color.white; t.raycastTarget = false;
            t.fontSize = Mathf.RoundToInt(fs * Mathf.Max(1f, u * .8f));
        }

        void UpdateEdit()
        {
            // one pointer: the first touch, else the mouse (a desktop check of the layout)
            Vector2 p = default; bool down = false, held = false, up = false;
            var ts = Touchscreen.current;
            if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasReleasedThisFrame))
            {
                p = ts.primaryTouch.position.ReadValue();
                down = ts.primaryTouch.press.wasPressedThisFrame; held = ts.primaryTouch.press.isPressed; up = ts.primaryTouch.press.wasReleasedThisFrame;
            }
            else if (Mouse.current != null)
            {
                var ms = Mouse.current; p = ms.position.ReadValue();
                down = ms.leftButton.wasPressedThisFrame; held = ms.leftButton.isPressed; up = ms.leftButton.wasReleasedThisFrame;
            }
            if (down)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(editDone, p, null)) { EndEdit(true); return; }
                if (RectTransformUtility.RectangleContainsScreenPoint(editReset, p, null)) { ResetLayout(); return; }
                var b = Hit(p);
                if (b != null) { dragging = b; dragOffset = new Vector2(Screen.width - (b.right + b.size / 2) * u, (b.bottom + b.size / 2) * u) - p; }
            }
            if (dragging != null && held)
            {
                var c = p + dragOffset;   // the button's centre follows the pointer
                Move(dragging.id, (Screen.width - c.x) / u - dragging.size / 2, c.y / u - dragging.size / 2);
            }
            if (up) dragging = null;
            foreach (var b in btns) b.img.color = b == dragging ? new Color(1, .86f, .5f, 1) : new Color(1, 1, 1, .85f);
        }
    }
}
