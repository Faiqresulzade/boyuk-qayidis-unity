// T4.10 — touch controls as the old game laid them out (#touch, body.touch): a floating stick on the left (where the
// thumb lands, radius 62 u; pushed to the rim = sprint), the rest of the right side drags the view, and the old round
// buttons at the old places (right / bottom in u = clamp(screen height / 400, .8, 1.3) CSS px): fire 94 u, aim 58 u
// (toggle), jump, crouch, prone (toggles), reload, grenade, weapon swap. Raw touches (Input System Touchscreen), own
// hit tests, a canvas drawn by the view-model camera (so frames and videos show it). A layout editor comes later.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BQ.Gameplay
{
    [DefaultExecutionOrder(-60)]
    public sealed partial class TouchControls : MonoBehaviour
    {
        [Tooltip("Show and use the touch controls off phones too (tests, videos)")]
        public bool forceShow;
        public float lookSensitivity = 1f;

        // what the player reads each frame
        public Vector2 Stick { get; private set; }
        public bool StickActive { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool Fire { get; private set; }
        public bool Aim { get; private set; }
        public bool Sprint { get; private set; }
        public bool JumpPressed, CrouchPressed, PronePressed, ReloadPressed, GrenadePressed, SwapPressed;
        /// <summary>The support column (the old bqx row): the drone strike, the artillery, the medkit.</summary>
        public bool DronePressed, ArtPressed, MedPressed, AirPressed, BagPressed, OrderPressed;
        /// <summary>QALDIR held (a downed squad mate within reach; the button shows only then).</summary>
        public bool ReviveHeld;
        public bool Active => forceShow || Touchscreen.current != null && Application.isMobilePlatform;

        sealed class Btn { public string id, label; public float right, bottom, size, defRight, defBottom; public RectTransform rt; public Image img; public int finger = -1; public bool toggle, on; }
        readonly List<Btn> btns = new List<Btn>();
        Canvas canvas; RectTransform stickBase, stickKnob;
        int stickFinger = -1, lookFinger = -1; Vector2 stickOrigin, lookLast;
        float u;
        static Sprite circle;

        void Start()
        {
            if (!Active) { enabled = false; return; }
            Build();
        }

        public const int UiLayer = 5;
        /// <summary>For frames rendered into a texture (the lab, the tour) the buttons are drawn by that camera (null = back to overlay).</summary>
        public void UseCamera(Camera cam)
        {
            if (canvas == null) return;
            if (cam == null) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; return; }
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
        }

        /// <summary>Shows the controls off phones (tests, videos).</summary>
        public void Show() { forceShow = true; if (canvas == null) Build(); enabled = true; }

        static Sprite Circle()
        {
            if (circle != null) return circle;
            const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                float ring = Mathf.Clamp01(1 - Mathf.Abs(d - .96f) * 40f), fill = d < .95f ? Mathf.Lerp(.42f, .24f, d) : 0;
                t.SetPixel(x, y, new Color(Mathf.Lerp(0, 1, ring), Mathf.Lerp(0, 1, ring), Mathf.Lerp(0, 1, ring), Mathf.Max(fill, ring * .6f)));
            }
            t.Apply();
            return circle = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 100);
        }

        void Build()
        {
            float dpr = Mathf.Max(1f, (Screen.dpi > 0 ? Screen.dpi : 160f) / 160f);
            u = Mathf.Clamp(Screen.height / dpr / 400f, .8f, 1.3f) * dpr;
            var go = new GameObject("TouchControls", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            go.layer = UiLayer;
            canvas = go.GetComponent<Canvas>();
            // an overlay canvas: always over the view model (a canvas on the overlay view-model camera was never drawn)
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            void Add(string id, string label, float right, float bottom, float size, bool toggle = false)
            {
                var b = new Btn { id = id, label = label, right = right, bottom = bottom, size = size, toggle = toggle, defRight = right, defBottom = bottom };
                var o = new GameObject("tb-" + id, typeof(RectTransform), typeof(Image)); o.layer = UiLayer;
                o.transform.SetParent(go.transform, false);
                b.rt = (RectTransform)o.transform; b.img = o.GetComponent<Image>(); b.img.sprite = Circle(); b.img.raycastTarget = false;
                b.rt.anchorMin = b.rt.anchorMax = new Vector2(1, 0); b.rt.pivot = new Vector2(1, 0);
                b.rt.anchoredPosition = new Vector2(-right * u, bottom * u); b.rt.sizeDelta = Vector2.one * size * u;
                var tx = new GameObject("t", typeof(RectTransform), typeof(Text)); tx.layer = UiLayer; tx.transform.SetParent(o.transform, false);
                var tt = tx.GetComponent<Text>(); tt.font = font; tt.text = label; tt.alignment = TextAnchor.MiddleCenter; tt.color = new Color(1, 1, 1, .9f);
                tt.fontSize = Mathf.RoundToInt(size * u * .2f); tt.raycastTarget = false;
                var trt = (RectTransform)tx.transform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
                btns.Add(b);
            }
            Add("fire", "ATƏŞ", 122, 84, 94);
            Add("ads", "NİŞAN", 26, 152, 58, true);
            Add("jump", "TULLAN", 30, 80, 56);
            Add("crouch", "ÇÖMƏL", 112, 10, 56, true);
            Add("prone", "UZAN", 30, 10, 56, true);
            Add("reload", "DOLDUR", 240, 20, 46);
            Add("gren", "QUMBARA", 244, 92, 50);
            Add("swap", "SİLAH", 238, 168, 50);
            Add("pua", "PUA", 134, 232, 46);   // the support row (the old bqx: drone, artillery, medkit) over NİŞAN
            Add("art", "ART", 80, 232, 46);
            Add("med", "✚", 26, 232, 46);
            Add("air", "HAVA", 188, 232, 46);   // shown only while an air strike is ready (SetAir)
            Add("bag", "ÇANTA", 26, 286, 46);
            Add("ord", "İZLƏ", 80, 286, 46);    // the squad order (the old bqx-ord: İZLƏ → QAL → HÜC)
            Add("rev", "QALDIR", 134, 286, 46); // shown only by a downed mate (SetRevive), held 3 s
            var sb = new GameObject("stick", typeof(RectTransform), typeof(Image)); sb.layer = UiLayer; sb.transform.SetParent(go.transform, false);
            stickBase = (RectTransform)sb.transform; sb.GetComponent<Image>().sprite = Circle(); sb.GetComponent<Image>().raycastTarget = false;
            stickBase.anchorMin = stickBase.anchorMax = Vector2.zero; stickBase.sizeDelta = Vector2.one * 124 * u;
            var kn = new GameObject("knob", typeof(RectTransform), typeof(Image)); kn.layer = UiLayer; kn.transform.SetParent(sb.transform, false);
            stickKnob = (RectTransform)kn.transform; kn.GetComponent<Image>().sprite = Circle(); kn.GetComponent<Image>().raycastTarget = false;
            stickKnob.sizeDelta = Vector2.one * 52 * u;
            stickBase.anchoredPosition = new Vector2(160 * u, 120 * u);   // its rest place; it jumps to the thumb
            LoadLayout();   // the player's own places ("Düymələrin yeri")
        }

        Btn Hit(Vector2 p)
        {
            foreach (var b in btns)
            {
                if (!b.rt.gameObject.activeSelf) continue;
                var c = new Vector2(Screen.width - (b.right + b.size / 2) * u, (b.bottom + b.size / 2) * u);
                if (Vector2.Distance(p, c) <= b.size * u * .6f) return b;
            }
            return null;
        }

        void Update()
        {
            if (Editing) { UpdateEdit(); return; }
            JumpPressed = CrouchPressed = PronePressed = ReloadPressed = GrenadePressed = SwapPressed = false;
            DronePressed = ArtPressed = MedPressed = AirPressed = BagPressed = OrderPressed = false;
            var ld = Vector2.zero;
            var ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                {
                    var ph = t.phase.ReadValue(); int id = t.touchId.ReadValue(); var pos = t.position.ReadValue();
                    if (ph == UnityEngine.InputSystem.TouchPhase.Began)
                    {
                        var b = Hit(pos);
                        if (b != null)
                        {
                            b.finger = id;
                            if (b.toggle) b.on = !b.on;
                            switch (b.id) { case "jump": JumpPressed = true; break; case "crouch": CrouchPressed = true; break; case "prone": PronePressed = true; break;
                                            case "reload": ReloadPressed = true; break; case "gren": GrenadePressed = true; break; case "swap": SwapPressed = true; break;
                                            case "pua": DronePressed = true; break; case "art": ArtPressed = true; break; case "med": MedPressed = true; break; case "air": AirPressed = true; break; case "bag": BagPressed = true; break; case "ord": OrderPressed = true; break; }
                        }
                        else if (pos.x < Screen.width * .42f && stickFinger < 0) { stickFinger = id; stickOrigin = pos; }
                        else if (lookFinger < 0) { lookFinger = id; lookLast = pos; }
                    }
                    else if (ph == UnityEngine.InputSystem.TouchPhase.Moved || ph == UnityEngine.InputSystem.TouchPhase.Stationary)
                    {
                        if (id == stickFinger) Stick = Vector2.ClampMagnitude((pos - stickOrigin) / (62 * u), 1f);
                        if (id == lookFinger) { ld += (pos - lookLast) / Mathf.Max(1f, u) * lookSensitivity; lookLast = pos; }
                    }
                    else if (ph == UnityEngine.InputSystem.TouchPhase.Ended || ph == UnityEngine.InputSystem.TouchPhase.Canceled)
                    {
                        if (id == stickFinger) { stickFinger = -1; Stick = Vector2.zero; }
                        if (id == lookFinger) lookFinger = -1;
                        foreach (var b in btns) if (b.finger == id) b.finger = -1;
                    }
                }
            LookDelta = new Vector2(ld.x, -ld.y);           // the old dy grows downward
            StickActive = stickFinger >= 0;
            Sprint = StickActive && Stick.magnitude > .95f && Stick.y > .7f;
            Fire = false; Aim = false;
            foreach (var b in btns)
            {
                if (b.id == "fire") Fire = b.finger >= 0;
                if (b.id == "ads") Aim = b.on;
                if (b.id == "rev") ReviveHeld = b.finger >= 0 && b.rt.gameObject.activeSelf;
                b.img.color = b.finger >= 0 || b.on ? new Color(1, .86f, .5f, 1) : b.id == "ord" ? OrderColor(ordKey) : Color.white;
            }
            if (stickBase != null)
            {
                if (StickActive) stickBase.anchoredPosition = stickOrigin;
                stickKnob.anchoredPosition = Stick * 62 * u;
            }
        }

        /// <summary>The HAVA button only while an air strike is ready.</summary>
        public void SetAir(bool ready) { foreach (var b in btns) if (b.id == "air" && b.rt.gameObject.activeSelf != ready) b.rt.gameObject.SetActive(ready); }

        /// <summary>The QALDIR button only while a downed squad mate is within reach.</summary>
        public void SetRevive(bool show) { foreach (var b in btns) if (b.id == "rev" && b.rt.gameObject.activeSelf != show) { b.rt.gameObject.SetActive(show); if (!show) b.finger = -1; } }

        /// <summary>The squad order button's label (İZLƏ / QAL / HÜC) and colour (hold amber, attack red); null hides it.</summary>
        public void SetOrder(string label, string key)
        {
            ordKey = key;
            foreach (var b in btns)
            {
                if (b.id != "ord") continue;
                if (b.rt.gameObject.activeSelf != (label != null)) b.rt.gameObject.SetActive(label != null);   // no squad (the vehicle maps): no button
                if (label == null) continue;
                var tx = b.rt.GetComponentInChildren<Text>(); if (tx != null && tx.text != label) tx.text = label;
            }
        }

        string ordKey = "follow";
        static Color OrderColor(string key) => key == "hold" ? new Color(.75f, .59f, .24f, 1) : key == "attack" ? new Color(.78f, .24f, .18f, 1) : Color.white;

        /// <summary>The crouch / prone toggles' state set from outside (sprint, Space stand-up) so the buttons follow.</summary>
        public void SetToggles(bool crouch, bool prone)
        {
            foreach (var b in btns) { if (b.id == "crouch") b.on = crouch; if (b.id == "prone") b.on = prone; }
        }
    }
}
