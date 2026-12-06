// Small uGUI builders shared by the menu screens (GameFlow): rect, image, text, button — on a Screen Space Overlay canvas
// scaled to a 1280 × 720 reference. (The HUD keeps its own copies; it was written first.)
using UnityEngine;
using UnityEngine.UI;

namespace BQ.Gameplay
{
    public static class Ui
    {
        public static readonly Color Gold = new Color(1f, .835f, .29f), Ink = new Color(.05f, .07f, .06f, .86f), Panel = new Color(1, 1, 1, .09f);
        public static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(.5f, 1), TR = Vector2.one, BL = Vector2.zero, BC = new Vector2(.5f, 0), BR = new Vector2(1, 0), CC = new Vector2(.5f, .5f);
        static Font font; static Sprite sq;
        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        public static Sprite Square => sq != null ? sq : (sq = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f)));

        public static Canvas Canvas(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler)); go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 50;
            var cs = go.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = .5f;
            return c;
        }

        public static RectTransform Rt(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var o = new GameObject(name, typeof(RectTransform)); o.transform.SetParent(parent, false);
            var r = (RectTransform)o.transform; r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }

        public static Image Img(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color c)
        {
            var r = Rt(name, parent, anchor, pivot, pos, size); var i = r.gameObject.AddComponent<Image>(); i.sprite = Square; i.color = c; i.raycastTarget = false; return i;
        }

        public static Text Txt(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fs, TextAnchor al, Color c, FontStyle st = FontStyle.Normal, bool wrap = false)
        {
            var r = Rt(name, parent, anchor, pivot, pos, size); var t = r.gameObject.AddComponent<Text>();
            t.font = Font; t.fontSize = fs; t.alignment = al; t.color = c; t.fontStyle = st; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>A button: a filled rect with a centred label; the caller hit-tests it (Hit) — no EventSystem needed.</summary>
        public static RectTransform Button(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, bool primary, out Image bg, int fs = 20)
        {
            bg = Img(name, parent, anchor, anchor, pos, size, primary ? new Color(1f, .835f, .29f, .95f) : new Color(1, 1, 1, .16f));
            var t = Txt("l", bg.transform, CC, CC, Vector2.zero, size, fs, TextAnchor.MiddleCenter, primary ? new Color(.1f, .1f, .08f) : Color.white, FontStyle.Bold);
            t.text = label; return bg.rectTransform;
        }

        public static bool Hit(RectTransform r, Vector2 screenPoint) => r != null && r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, screenPoint, null);
    }
}
