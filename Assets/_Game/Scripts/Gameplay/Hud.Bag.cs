// A5 / T4.8 — the bag (the old bag screen, I / Tab, touch ÇANTA): the player's own pockets on the left (the rounds per gun,
// the grenades, the smoke, the medkits) and "Yaxınlıqda" on the right — the crates and fallen enemies within 3 m (CrateLayer.Nearby),
// each item a row to take on its own (GÖTÜR, as much as fits) or all of one container at once. Items we have no weapon for yet
// (PKM, SVD, 7.62, rockets, sights) are listed greyed. The game holds still while the bag is open.
using System.Collections.Generic;
using BQ.Core.Mission;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BQ.Gameplay
{
    public sealed partial class Hud
    {
        /// <summary>The bag is open (the player's own input is dead meanwhile — PlayerController.ReadDevices).</summary>
        public static bool BagOpen { get; private set; }
        RectTransform bagPanel, bagClose; Text bagOwn, bagEmpty;
        sealed class BagRow { public RectTransform rt, btn; public Crate c; public int item = -1; public bool all; }
        readonly List<BagRow> bagRows = new List<BagRow>();
        RectTransform bagList; CrateLayer crates;
        /// <summary>Lines taken in the last open (the tests read it).</summary>
        public readonly List<string> BagTaken = new List<string>();

        void BuildBag()
        {
            bagPanel = Rt("bag", root, CC, CC, Vector2.zero, new Vector2(980, 560));
            Img("bg", bagPanel, CC, CC, Vector2.zero, new Vector2(980, 560), new Color(.04f, .05f, .04f, .99f));
            Img("top", bagPanel, TC, TC, Vector2.zero, new Vector2(980, 4), new Color(1f, .835f, .29f));
            Txt("h1", bagPanel, TL, TL, new Vector2(28, -18), new Vector2(400, 28), 22, TextAnchor.UpperLeft, new Color(1f, .835f, .29f), FontStyle.Bold).text = "ÇANTA";
            bagOwn = Txt("own", bagPanel, TL, TL, new Vector2(28, -60), new Vector2(380, 400), 19, TextAnchor.UpperLeft, Color.white);
            Txt("h2", bagPanel, TL, TL, new Vector2(440, -18), new Vector2(400, 28), 22, TextAnchor.UpperLeft, new Color(1f, .835f, .29f), FontStyle.Bold).text = "YAXINLIQDA";
            bagList = Rt("list", bagPanel, TL, TL, new Vector2(440, -60), new Vector2(520, 420));
            bagEmpty = Txt("empty", bagList, TL, TL, Vector2.zero, new Vector2(500, 60), 17, TextAnchor.UpperLeft, new Color(1, 1, 1, .55f));
            bagEmpty.text = "Yaxında heç nə yoxdur — sursat qutusuna və ya yıxılmış düşmənə yaxınlaş.";
            bagClose = Button("bagClose", bagPanel, new Vector2(0, -244), new Vector2(260, 46), "BAĞLA", true);
            bagPanel.gameObject.SetActive(false);
        }

        void SetBag(bool on)
        {
            if (bagPanel == null) BuildBag();
            BagOpen = on; bagPanel.gameObject.SetActive(on); Time.timeScale = on ? 0 : 1;
            if (on) { BagTaken.Clear(); FillBag(); }
        }

        /// <summary>Opens / closes the bag (the touch button, the tests).</summary>
        public void ToggleBag() { if (!paused && !winShown && pc != null && !pc.Motor.Dead) SetBag(!BagOpen); }

        void FillBag()
        {
            var g = pc.Gun; var n = pc.Nades;
            var lines = new List<string>();
            for (int i = 0; i < g.Guns.Length; i++) lines.Add($"{g.Guns[i].Name}:  <b>{g.Ammo[i].Mag}</b> / {g.Ammo[i].Reserve}  <color=#ffffff88>(ən çox {g.Guns[i].ReserveMax})</color>");
            lines.Add(""); lines.Add($"Qumbara:  <b>{n.Frags}</b> / {Crate.FragMax}"); lines.Add($"Tüstü qumbarası:  <b>{n.Smokes}</b> / {Crate.SmokeMax}"); lines.Add($"Tibbi çanta:  <b>{pc.medkits}</b>");
            if (DroneStrike.Left > 0 || DroneStrike.ArtyLeft > 0 || DroneStrike.AirLeft > 0) { lines.Add(""); lines.Add($"PUA: {DroneStrike.Left}   ART: {DroneStrike.ArtyLeft}   HAVA: {DroneStrike.AirLeft}"); }
            bagOwn.text = string.Join("\n", lines);

            foreach (var r in bagRows) if (r.rt != null) Destroy(r.rt.gameObject);
            bagRows.Clear();
            if (crates == null) crates = FindAnyObjectByType<CrateLayer>();
            var near = crates != null ? crates.Nearby() : new List<(string, Crate)>();
            bagEmpty.gameObject.SetActive(near.Count == 0);
            float y = 0;
            foreach (var (name, c) in near)
            {
                if (y < -380) break;
                var head = Rt("c", bagList, TL, TL, new Vector2(0, y), new Vector2(520, 30));
                Txt("t", head, TL, TL, Vector2.zero, new Vector2(360, 30), 18, TextAnchor.MiddleLeft, new Color(.6f, .85f, 1f), FontStyle.Bold).text = name;
                var all = Button("all", head, new Vector2(195, 0), new Vector2(130, 26), "HAMISI", false);
                bagRows.Add(new BagRow { rt = head, btn = all, c = c, all = true }); y -= 34;
                for (int i = 0; i < c.Items.Count && y > -400; i++)
                {
                    var (k, cnt, a) = c.Items[i]; bool ok = Crate.Carryable(k, pc.Gun);
                    var row = Rt("i", bagList, TL, TL, new Vector2(16, y), new Vector2(504, 28));
                    Txt("t", row, TL, TL, Vector2.zero, new Vector2(340, 28), 17, TextAnchor.MiddleLeft, ok ? Color.white : new Color(1, 1, 1, .4f)).text = $"{Crate.NameOf(k, a)}  ×{cnt}" + (ok ? "" : "  — silahı yoxdur");
                    RectTransform b = null; if (ok) b = Button("take", row, new Vector2(187, 0), new Vector2(130, 24), "GÖTÜR", true);
                    bagRows.Add(new BagRow { rt = row, btn = b, c = c, item = i }); y -= 30;
                }
                y -= 8;
            }
        }

        /// <summary>One frame of the bag: I / Tab / the touch button open and close it; clicks take. True while it is open.</summary>
        bool UpdateBag()
        {
            var kb = Keyboard.current;
            bool toggle = (kb != null && (kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)) || (pc.touch != null && pc.touch.Active && pc.touch.BagPressed);
            if (!BagOpen)
            {
                if (toggle && !winShown && !pc.Motor.Dead && !DroneStrike.Active && !KillCam.Active) SetBag(true);
                return BagOpen;
            }
            if (toggle || (kb != null && kb.escapeKey.wasPressedThisFrame)) { SetBag(false); return false; }
            if (!Pressed(out var at)) return true;
            if (Hit(bagClose, at)) { SetBag(false); return false; }
            foreach (var r in bagRows)
            {
                if (r.btn == null || !Hit(r.btn, at)) continue;
                Take(r);
                return true;
            }
            return true;
        }

        void Take(BagRow r)
        {
            var got = r.all ? r.c.TakeInto(pc.Gun, pc.Nades, Arsenal.Get) : (r.c.TakeItem(r.item, pc.Gun, pc.Nades, Arsenal.Get) is string s ? new List<string> { s } : new List<string>());
            if (got.Count > 0) { BagTaken.AddRange(got); if (pc.sound != null) pc.sound.Oe("pickup"); if (md != null) md.Toast("Götürüldü", string.Join(" · ", got)); }
            else if (md != null) md.Say("Daha götürə bilmirsən — hər şey doludur", 2);
            FillBag();
        }

        /// <summary>The tests: take the first takeable row of the nearest container (as a click on its GÖTÜR would).</summary>
        public bool BagTakeFirst()
        {
            foreach (var r in bagRows) if (r.btn != null && !r.all) { Take(r); return true; }
            return false;
        }

        void OnDisable() { if (BagOpen) { BagOpen = false; Time.timeScale = 1; } }
    }
}
