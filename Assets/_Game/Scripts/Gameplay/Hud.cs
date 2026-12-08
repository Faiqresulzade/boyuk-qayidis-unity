// T6.7 / E8 — the HUD as the old game drew it (workspace/hud, the "clean" layout), built at run time in uGUI on the
// view-model camera's layer (as the touch controls, so frames and videos show it):
//   top left   the minimap (heading up, enemies red within 170 m, the objective on the rim) and the stage block: map · n / N,
//              the stage title, its objective · enemies left · distance
//   top centre the compass (the cardinal behind · the bearing · the cardinal ahead) and the radio / hint line
//   right      the kill feed
//   world      the objective diamond with its distance
//   centre     the crosshair (third person; first person until aiming), the banner and the toast
//   bottom     health (+ armour) left, weapon slots centre, the weapon and its magazine / reserve right (left of the touch
//              buttons on a phone); a red vignette when hit and when low; "ŞƏHİD OLDUN" when dead
// Reads the PlayerController, the MissionDirector (when the map has a mission) and Soldier.All; writes nothing.
using System.Collections.Generic;
using BQ.Core.Player;
using UnityEngine;
using UnityEngine.UI;

namespace BQ.Gameplay
{
    [DefaultExecutionOrder(200)]
    public sealed partial class Hud : MonoBehaviour
    {
        public const float MapRange = 170f;                       // E8: the enemy marks
        const float MapSize = 150, MapHalf = MapSize / 2 - 4;
        static readonly Color Gold = new Color(1f, .835f, .29f), Ink = new Color(.07f, .09f, .1f, .55f), Sky = new Color(.56f, .82f, 1f);

        PlayerController pc; MissionDirector md;
        Canvas canvas; RectTransform root; Font font;
        Text stageLine, titleLine, objLine, compass, hint, banner, bannerSub, toast, health, ammoName, ammoNum, extras, dead;
        readonly List<Text> feed = new List<Text>(), slots = new List<Text>();
        Image healthFill, armorFill, vignette, marker; Text markerDist;
        RectTransform ammoBox, mapRoot, mapWorld, objOnMap; readonly List<Image> dots = new List<Image>(); RectTransform[] ticks;
        RectTransform slotMark;
        static Sprite sq, circle, diamond, arrow, glow;
        string lastStage, lastHealth, lastAmmo, lastExtras; int lastSlot = -1;

        void Start()
        {
            pc = GetComponentInParent<PlayerController>();
            if (pc == null) { enabled = false; return; }
            Time.timeScale = 1;   // a pause from the last scene must not carry over
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
        }

        /// <summary>For frames rendered into a texture (the lab, the tour) the HUD is drawn by that camera (null = back to overlay).</summary>
        public void UseCamera(Camera cam)
        {
            if (canvas == null) return;
            if (cam == null) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; return; }
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
        }

        // ------------------------------------------------------------------------------------------------ sprites
        static Texture2D Tex(int n, System.Func<float, float, Color> f)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, f((x + .5f) / n * 2 - 1, (y + .5f) / n * 2 - 1));
            t.Apply(); return t;
        }
        static Sprite Spr(Texture2D t) => Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100);
        static void Sprites()
        {
            if (sq != null) return;
            sq = Spr(Tex(4, (x, y) => Color.white));
            circle = Spr(Tex(64, (x, y) => new Color(1, 1, 1, Mathf.Clamp01((1 - Mathf.Sqrt(x * x + y * y)) * 24))));
            diamond = Spr(Tex(64, (x, y) =>
            {
                float d = Mathf.Abs(x) + Mathf.Abs(y), edge = Mathf.Clamp01((.98f - d) * 22), inner = Mathf.Clamp01((.62f - d) * 22);
                return new Color(Mathf.Lerp(.12f, 1, inner), Mathf.Lerp(.1f, .84f, inner), Mathf.Lerp(.05f, .29f, inner), edge);
            }));
            arrow = Spr(Tex(64, (x, y) =>
            {   // a triangle pointing up, base at the bottom
                float h = (y + 1) / 2, w = (1 - h) * .9f;
                return new Color(1, 1, 1, Mathf.Clamp01((w - Mathf.Abs(x)) * 20) * Mathf.Clamp01((1 - h) * 20) * Mathf.Clamp01(h * 30));
            }));
            glow = Spr(Tex(128, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); return new Color(1, 1, 1, Mathf.Clamp01(Mathf.Pow(Mathf.Clamp01((r - .35f) / .65f), 2f))); }));
        }

        // ------------------------------------------------------------------------------------------------ builders
        RectTransform Rt(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var o = new GameObject(name, typeof(RectTransform)); o.layer = TouchControls.UiLayer; o.transform.SetParent(parent, false);
            var r = (RectTransform)o.transform; r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        Image Img(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color c, Sprite s = null)
        {
            var r = Rt(name, parent, anchor, pivot, pos, size); var i = r.gameObject.AddComponent<Image>();
            i.sprite = s ?? sq; i.color = c; i.raycastTarget = false; return i;
        }
        Text Txt(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fs, TextAnchor al, Color c, FontStyle st = FontStyle.Normal, bool shadow = true)
        {
            var r = Rt(name, parent, anchor, pivot, pos, size); var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = fs; t.alignment = al; t.color = c; t.fontStyle = st; t.raycastTarget = false; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow) { var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .75f); sh.effectDistance = new Vector2(1.5f, -1.5f); }
            return t;
        }

        static readonly Vector2 TL = new Vector2(0, 1), TC = new Vector2(.5f, 1), TR = new Vector2(1, 1), BL = Vector2.zero, BC = new Vector2(.5f, 0), BR = new Vector2(1, 0), CC = new Vector2(.5f, .5f);

        void Build()
        {
            Sprites();
            var go = new GameObject("HudCanvas", typeof(Canvas), typeof(CanvasScaler)); go.layer = TouchControls.UiLayer; go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;   // over the view model; frames into a texture: UseCamera
            var cs = go.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1280, 720); cs.matchWidthOrHeight = .5f;
            root = (RectTransform)go.transform;

            vignette = Img("vignette", root, CC, CC, Vector2.zero, Vector2.zero, new Color(.8f, 0, 0, 0), glow);
            vignette.rectTransform.anchorMin = Vector2.zero; vignette.rectTransform.anchorMax = Vector2.one; vignette.rectTransform.offsetMin = vignette.rectTransform.offsetMax = Vector2.zero;

            // ---- minimap
            mapRoot = Rt("minimap", root, TL, TL, new Vector2(22, -22), new Vector2(MapSize, MapSize));
            Img("bg", mapRoot, CC, CC, Vector2.zero, new Vector2(MapSize, MapSize), new Color(.04f, .06f, .05f, .62f));
            var clip = Rt("clip", mapRoot, CC, CC, Vector2.zero, new Vector2(MapSize - 4, MapSize - 4)); clip.gameObject.AddComponent<RectMask2D>();
            mapWorld = Rt("world", clip, CC, CC, Vector2.zero, Vector2.zero);
            for (int i = -1; i <= 1; i++)   // a faint grid every 85 m (170 m across)
            {
                Img("gv" + i, mapWorld, CC, CC, new Vector2(i * 85 * MapHalf / MapRange, 0), new Vector2(1, 2000), new Color(1, 1, 1, .08f));
                Img("gh" + i, mapWorld, CC, CC, new Vector2(0, i * 85 * MapHalf / MapRange), new Vector2(2000, 1), new Color(1, 1, 1, .08f));
            }
            for (int i = 0; i < 64; i++) { var d = Img("e" + i, mapWorld, CC, CC, Vector2.zero, new Vector2(7, 7), new Color(1, .3f, .27f, 1)); d.gameObject.SetActive(false); dots.Add(d); }
            BuildSquadUi();   // the mates (Hud.Squad.cs)
            var og = Img("obj", clip, CC, CC, Vector2.zero, new Vector2(14, 14), Color.white, diamond); objOnMap = og.rectTransform; og.gameObject.SetActive(false);
            Img("me", clip, CC, CC, Vector2.zero, new Vector2(12, 14), new Color(1, 1, 1, .95f), arrow);
            // the frame
            foreach (var (a, p, s) in new[] { (TL, new Vector2(0, 0), new Vector2(MapSize, 2)), (BL, new Vector2(0, 0), new Vector2(MapSize, 2)), (TL, new Vector2(0, 0), new Vector2(2, MapSize)), (TR, new Vector2(0, 0), new Vector2(2, MapSize)) })
                Img("fr", mapRoot, a, a, p, s, new Color(1, 1, 1, .35f));

            // ---- the stage block
            stageLine = Txt("stage", root, TL, TL, new Vector2(190, -20), new Vector2(520, 20), 15, TextAnchor.UpperLeft, Gold, FontStyle.Bold);
            titleLine = Txt("title", root, TL, TL, new Vector2(190, -40), new Vector2(520, 38), 30, TextAnchor.UpperLeft, Color.white, FontStyle.Bold);
            objLine = Txt("obj", root, TL, TL, new Vector2(190, -80), new Vector2(560, 26), 17, TextAnchor.UpperLeft, new Color(1, 1, 1, .95f));

            // ---- compass, hint, banner, toast
            compass = Txt("compass", root, TC, TC, new Vector2(0, -18), new Vector2(360, 30), 20, TextAnchor.UpperCenter, Color.white, FontStyle.Bold);
            hint = Txt("hint", root, TC, TC, new Vector2(0, -116), new Vector2(620, 60), 18, TextAnchor.UpperCenter, Color.white);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            banner = Txt("banner", root, TC, TC, new Vector2(0, -190), new Vector2(900, 60), 46, TextAnchor.UpperCenter, Color.white, FontStyle.Bold);
            bannerSub = Txt("bannerSub", root, TC, TC, new Vector2(0, -248), new Vector2(800, 60), 22, TextAnchor.UpperCenter, new Color(1, 1, 1, .92f));
            bannerSub.horizontalOverflow = HorizontalWrapMode.Wrap;
            toast = Txt("toast", root, TC, TC, new Vector2(0, -300), new Vector2(800, 30), 20, TextAnchor.UpperCenter, Gold, FontStyle.Bold);

            // ---- kill feed
            for (int i = 0; i < 4; i++) feed.Add(Txt("feed" + i, root, TR, TR, new Vector2(-26, -26 - i * 26), new Vector2(460, 26), 18, TextAnchor.UpperRight, Color.white));

            // ---- crosshair
            ticks = new RectTransform[4];
            var cross = Rt("cross", root, CC, CC, Vector2.zero, Vector2.zero);
            for (int i = 0; i < 4; i++)
            {
                bool h = i < 2; var img = Img("t" + i, cross, CC, CC, Vector2.zero, h ? new Vector2(9, 2) : new Vector2(2, 9), new Color(1, 1, 1, .9f));
                var sh = img.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .7f); sh.effectDistance = new Vector2(1, -1);
                ticks[i] = img.rectTransform;
            }
            Img("dot", cross, CC, CC, Vector2.zero, new Vector2(3, 3), new Color(1, 1, 1, .9f), circle);

            // ---- the objective in the world
            for (int i = 0; i < 24; i++) { var rv = Img("rev" + i, root, CC, CC, Vector2.zero, new Vector2(16, 16), new Color(1f, .25f, .2f, .95f), diamond); rv.gameObject.SetActive(false); revs.Add(rv); }
            marker = Img("marker", root, CC, CC, Vector2.zero, new Vector2(26, 26), Color.white, diamond); marker.gameObject.SetActive(false);
            markerDist = Txt("dist", marker.transform, CC, CC, new Vector2(0, -26), new Vector2(120, 24), 19, TextAnchor.UpperCenter, Color.white, FontStyle.Bold);

            // ---- health
            health = Txt("health", root, BL, BL, new Vector2(46, 40), new Vector2(400, 26), 19, TextAnchor.LowerLeft, Color.white, FontStyle.Bold);
            Img("hbg", root, BL, BL, new Vector2(48, 24), new Vector2(300, 7), new Color(1, 1, 1, .22f));
            healthFill = Img("hfill", root, BL, BL, new Vector2(48, 24), new Vector2(300, 7), Color.white);
            healthFill.rectTransform.pivot = new Vector2(0, 0);
            armorFill = Img("afill", root, BL, BL, new Vector2(48, 17), new Vector2(300, 3), Sky);
            armorFill.rectTransform.pivot = new Vector2(0, 0);

            // ---- the weapon
            ammoBox = Rt("ammo", root, BR, BR, new Vector2(-40, 34), new Vector2(300, 110));
            ammoName = Txt("aname", ammoBox, BR, BR, new Vector2(0, 80), new Vector2(300, 22), 16, TextAnchor.LowerRight, new Color(1, 1, 1, .85f), FontStyle.Bold);
            ammoNum = Txt("anum", ammoBox, BR, BR, new Vector2(0, 22), new Vector2(300, 64), 28, TextAnchor.LowerRight, Color.white);
            extras = Txt("extras", ammoBox, BR, BR, new Vector2(0, 0), new Vector2(300, 20), 14, TextAnchor.LowerRight, new Color(1, 1, 1, .75f));

            // ---- the kill streak chip (from 2 kills: the count and the next reward)
            streakChip = Txt("streak", root, BC, BC, new Vector2(0, 58), new Vector2(360, 22), 16, TextAnchor.LowerCenter, new Color(1f, .84f, .3f), FontStyle.Bold);
            // ---- the weapon slots
            int n = pc.Gun.Guns.Length;
            slotMark = Img("slotMark", root, BC, BC, new Vector2(0, 20), new Vector2(110, 3), Gold).rectTransform;
            for (int i = 0; i < n; i++) slots.Add(Txt("slot" + i, root, BC, BC, new Vector2((i - (n - 1) / 2f) * 118, 26), new Vector2(116, 24), 16, TextAnchor.LowerCenter, Color.white, FontStyle.Bold));

            dead = Txt("dead", root, CC, CC, new Vector2(0, 20), new Vector2(800, 80), 54, TextAnchor.MiddleCenter, new Color(1, .35f, .3f), FontStyle.Bold);
            dead.gameObject.SetActive(false);
            BuildScreens();
            md = FindAnyObjectByType<MissionDirector>(); if (md != null) md.hasHud = true;
        }

        // ------------------------------------------------------------------------------------------------ per frame
        static string Up(string s) => s.Replace("i", "İ").ToUpperInvariant();   // "füzuli" → "FÜZULİ" (the invariant culture would give I)
        static string Short(GunDef g) => g.Id == "pistol" ? "PM" : g.Id == "rpg" ? "RPG-7" : g.Id == "sam" ? "İqla" : g.Name.Length > 11 ? g.Name.Substring(0, 11) : g.Name;
        static string Card(float deg) => deg < 45 || deg >= 315 ? "ŞM" : deg < 135 ? "ŞQ" : deg < 225 ? "CN" : "QB";
        static readonly string[] Cardinals = { "ŞM", "ŞQ", "CN", "QB" };

        void LateUpdate()
        {
            if (root == null || pc == null || !pc.Spawned) return;
            if (canvas != null && canvas.enabled == KillCam.Active) canvas.enabled = !KillCam.Active;   // the final-kill camera shows the world alone
            if (md == null) { md = FindAnyObjectByType<MissionDirector>(); if (md != null) md.hasHud = true; }
            var m = pc.Motor; var g = pc.Gun; var cam = pc.cam; if (cam == null) return;
            float heading = (cam.transform.eulerAngles.y % 360 + 360) % 360;   // Unity +Z = the old north, yaw clockwise

            // compass: the cardinal behind · the bearing · the cardinal ahead
            int back = Mathf.FloorToInt(heading / 90f) % 4, next = (back + 1) % 4;
            compass.text = $"<color=#cfd8df>{Cardinals[back]}</color>   <color=#ffffff>|</color>   <color=#ffd54a>{Mathf.RoundToInt(heading) % 360}°</color>   <color=#ffffff>|</color>   <color=#cfd8df>{Cardinals[next]}</color>";

            // stage block + hint + banner + toast + feed
            if (md != null && md.Runner != null)
            {
                var r = md.Runner; var st = r.Stage;
                string head = $"{(md.Map != null && md.Map.info != null ? Up(md.Map.info.nameAz) : "")} · {r.StageIdx + 1}/{r.Total}";
                if (r.Victory) head = (md.Map != null && md.Map.info != null ? Up(md.Map.info.nameAz) : "") + " · TAMAMLANDI";
                string title = Up((string)st["title"] ?? "");
                int left = md.StageRemaining(); var sp = r.StagePoint(); float dist = -1;
                if (sp != null && !r.Victory) { var w = MapRuntime.ToUnity(sp[0], 0, sp[1]); var p = pc.transform.position; dist = new Vector2(w.x - p.x, w.z - p.z).magnitude; }
                string obj = r.Victory ? "" : r.Objective;
                if (left >= 0) obj += $"  ·  qalan {left}";
                if (dist >= 0) obj += $"  ·  {Mathf.RoundToInt(dist)} m";
                string key = head + title + obj; if (key != lastStage) { stageLine.text = head; titleLine.text = r.Victory ? "" : title; objLine.text = obj; lastStage = key; }
                // the radio line types itself out (~55 letters a second) after a crackle of static
                string h = BQ.Core.Loc.T(md.HintText);   // (typed out letter by letter: put into the language before, not on screen)
                if (md.HintSeq != hintSeq) { hintSeq = md.HintSeq; hintType = 0; if (h != null && pc.sound != null) pc.sound.Oe("radioStatic"); }
                hintType += Time.unscaledDeltaTime * 55f;
                hint.text = h == null ? "" : md.HintIsStatus ? h : $"<color=#8fd0ff>Qərargah:</color> {h.Substring(0, Mathf.Min(h.Length, (int)hintType))}";
                banner.text = md.BannerText ?? ""; bannerSub.text = md.BannerSubText ?? ""; toast.text = md.ToastText ?? "";
                var fd = md.Feed;
                for (int i = 0; i < feed.Count; i++)
                {
                    if (i >= fd.Count) { feed[i].text = ""; continue; }
                    string t = fd[i].text; int k = t.LastIndexOf("  +"); feed[i].text = k > 0 ? $"<color=#ffd54a>{t.Substring(k + 2)}</color> {t.Substring(0, k)}" : t;
                    feed[i].color = new Color(1, 1, 1, Mathf.Clamp01(fd[i].t * 2));
                }
                Marker(cam, sp, dist); Reveals(cam); SquadMarks(cam);
                MiniMap(heading, sp);
            }
            else { MiniMap(heading, null); marker.gameObject.SetActive(false); }

            // health + armour
            float hp01 = Mathf.Clamp01((float)(m.Health / m.MaxHealth));
            int hpN = Mathf.CeilToInt((float)m.Health);
            var ar = m.Armor; float ar01 = ar != null ? Mathf.Clamp01((float)((ar.HelmetLeft + ar.VestLeft) / (Armor.HelmetDur[Mathf.Clamp(ar.Helmet, 0, 3)] + Armor.VestDur[Mathf.Clamp(ar.Vest, 0, 3)] + 1e-6))) : 0;
            string hs = hpN + "/" + Mathf.RoundToInt(ar01 * 100); if (hs != lastHealth) { health.text = ar01 > .01f ? $"CAN {hpN}    <color=#8fd0ff>ZİRƏH {Mathf.RoundToInt(ar01 * 100)}</color>" : $"CAN {hpN}"; lastHealth = hs; }
            healthFill.rectTransform.sizeDelta = new Vector2(300 * hp01, 7); healthFill.color = hp01 < .3f ? Color.Lerp(new Color(1, .3f, .27f), Color.white, .5f + .5f * Mathf.Sin(Time.time * 7)) : Color.white;
            armorFill.rectTransform.sizeDelta = new Vector2(300 * ar01, 3);

            // weapon, magazine, reserve, grenades, medkits
            var gd = g.Gun; var am = g.Am; bool rl = g.ReloadT > 0; bool proj = gd.Projectile;
            string a = gd.Id + am.Mag + "/" + am.Reserve + rl + g.Wi; if (a != lastAmmo)
            {
                ammoName.text = Short(gd);
                string mag = rl ? "<color=#ffd54a>···</color>" : am.Mag == 0 ? $"<color=#ff5a4f>{am.Mag}</color>" : am.Mag.ToString();
                ammoNum.text = $"<size=64><b>{mag}</b></size> <size=26>/ {am.Reserve}</size>"; lastAmmo = a;
            }
            string ex = $"QUMBARA {pc.Nades.Frags}   ·   APTEK {pc.medkits}"; if (ex != lastExtras) { extras.text = ex; lastExtras = ex; }
            bool touch = pc.touch != null && pc.touch.isActiveAndEnabled;
            ammoBox.anchoredPosition = Vector2.Lerp(ammoBox.anchoredPosition, new Vector2(touch ? -470 : -40, touch ? 80 : 34), .25f);
            if (md != null)
            {
                int sn = md.Streak.CurrentFor(md.Deaths); var nx = md.Streak.Next;
                string st = sn < 2 ? "" : $"SERİYA {sn}" + (nx != null ? $"  ·  {nx.Value.name} {nx.Value.at - sn}" : "") + (md.Streak.UavT > 0 ? $"  ·  PUA {Mathf.CeilToInt((float)md.Streak.UavT)} san" : "");
                if (streakChip.text != st) streakChip.text = st;
            }
            for (int i = 0; i < slots.Count; i++)
            {
                bool empty = g.Guns[i].Projectile && g.Ammo[i].Mag + g.Ammo[i].Reserve <= 0;   // a launcher without a rocket: dimmer, its count
                string more = i == 0 && g.Prim.Count > 1 ? $" <size=12>({g.Pw + 1}/{g.Prim.Count})</size>" : g.Guns[i].Projectile ? $" <size=12>×{g.Ammo[i].Mag + g.Ammo[i].Reserve}</size>" : "";
                slots[i].text = $"{i + 1} · {Short(g.Guns[i])}{more}"; slots[i].color = new Color(1, 1, 1, i == g.Wi && !m.Holstered ? 1 : empty ? .22f : .45f);
            }
            if (g.Wi != lastSlot) { lastSlot = g.Wi; }
            slotMark.anchoredPosition = new Vector2((g.Wi - (slots.Count - 1) / 2f) * 118, 20); slotMark.gameObject.SetActive(!m.Holstered);

            // crosshair: the third person always, the first person until aiming; opens with movement
            bool tps = pc.TpsOn; float cross = tps ? 1 : 1 - Mathf.Clamp01((float)m.AdsT * 2);
            float spread = 7 + Mathf.Min(1f, Mathf.Sqrt((float)(m.Vx * m.Vx + m.Vz * m.Vz)) / 5f) * 6f + (float)g.SpreadHeat * 40f;
            float rad = m.Holstered || m.Dead ? 0 : cross;
            for (int i = 0; i < 4; i++) { ticks[i].anchoredPosition = (i == 0 ? Vector2.left : i == 1 ? Vector2.right : i == 2 ? Vector2.up : Vector2.down) * spread; ticks[i].GetComponent<Image>().color = new Color(1, 1, 1, .9f * rad); }

            // vignette: hit flash + low health
            float since = (float)(m.Time - m.LastDmg); float flash = Mathf.Clamp01(1 - since / .7f) * .75f, low = hp01 < .3f && !m.Dead ? (.18f + .14f * Mathf.Sin(Time.time * 6)) : 0;
            vignette.color = new Color(.85f, 0, 0, Mathf.Max(flash, low, m.Dead ? .55f : 0));
            dead.gameObject.SetActive(m.Dead && !winShown); if (m.Dead) dead.text = "ŞƏHİD OLDUN";
            UpdateScreens(m);
        }

        readonly List<Image> revs = new List<Image>();
        int hintSeq = -1; float hintType; Text streakChip;
        /// <summary>The recon stage's marks: a red diamond over each marked soldier still alive (the old revealGroups).</summary>
        void Reveals(Camera cam)
        {
            int n = 0;
            if (md != null && md.Runner != null && (md.Runner.RevealT > 0 || md.Streak.UavT > 0))
                foreach (var so in Soldier.All)
                {
                    if (n >= revs.Count) break;
                    if (so == null || !md.IsRevealed(so)) continue;
                    var sc = cam.WorldToScreenPoint(so.transform.position + Vector3.up * 2.3f);
                    if (sc.z <= 0.2f || sc.x < 20 || sc.x > Screen.width - 20 || sc.y < 60 || sc.y > Screen.height - 20) continue;
                    var im = revs[n++]; im.gameObject.SetActive(true);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sc, canvas.worldCamera, out var lp);
                    im.rectTransform.anchoredPosition = lp;
                }
            for (; n < revs.Count; n++) if (revs[n].gameObject.activeSelf) revs[n].gameObject.SetActive(false);
        }

        /// <summary>The objective diamond over the spot (in front of the camera) with its distance.</summary>
        void Marker(Camera cam, double[] sp, float dist)
        {
            if (sp == null || dist < 0) { marker.gameObject.SetActive(false); return; }
            var w = MapRuntime.ToUnity(sp[0], 0, sp[1]); w.y = pc.transform.position.y + 1.6f;
            var sc = cam.WorldToScreenPoint(w);
            if (sc.z <= 0.2f || sc.x < 30 || sc.x > Screen.width - 30 || sc.y < 100 || sc.y > Screen.height - 60) { marker.gameObject.SetActive(false); return; }
            marker.gameObject.SetActive(true);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sc, canvas.worldCamera, out var lp);
            marker.rectTransform.anchoredPosition = lp; markerDist.text = Mathf.RoundToInt(dist) + " m";
        }

        void MiniMap(float heading, double[] sp)
        {
            mapWorld.localRotation = Quaternion.Euler(0, 0, heading);   // the heading up: turn the map the other way round
            float k = MapHalf / MapRange; var pp = pc.transform.position; int di = 0;
            foreach (var so in Soldier.All)
            {
                if (so == null || !so.gameObject.activeInHierarchy || so.Dead) continue;
                float dx = so.transform.position.x - pp.x, dz = so.transform.position.z - pp.z;
                if (dx * dx + dz * dz > MapRange * MapRange) continue;
                if (di >= dots.Count) break;
                var d = dots[di++]; d.gameObject.SetActive(true); d.rectTransform.anchoredPosition = new Vector2(dx, dz) * k;
                d.rectTransform.localRotation = Quaternion.Euler(0, 0, -heading);
            }
            for (; di < dots.Count; di++) if (dots[di].gameObject.activeSelf) dots[di].gameObject.SetActive(false);
            SquadMap(heading, k, pp);
            if (sp == null) { objOnMap.gameObject.SetActive(false); return; }
            var w = MapRuntime.ToUnity(sp[0], 0, sp[1]); var v = new Vector2(w.x - pp.x, w.z - pp.z) * k;
            float mx = Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y)); if (mx > MapHalf - 5) v *= (MapHalf - 5) / mx;
            objOnMap.gameObject.SetActive(true);
            objOnMap.anchoredPosition = Quaternion.Euler(0, 0, heading) * v;
        }
    }
}
