// T5.4 / C1 — the squad size on the brief (the old #squad row, __sqN / __sqUI): 2 or 4 free (bq_squadn, kept), 6 / 8 / 10 opened by a
// rewarded ad for this map only (the old __sqPaid, "Bu missiya üçün açıldı"). The ad SDK is not in yet (T12.x): in the editor and
// development builds the wide squads open without one (a stand-in for the ad), in a release build they say "Reklam hazır deyil"
// as the old web build did.
using System.Collections.Generic;
using BQ.Core;
using UnityEngine;
using UnityEngine.UI;
using static BQ.Gameplay.Ui;

namespace BQ.Gameplay
{
    public sealed partial class GameFlow
    {
        public const string KSquadN = "bq_squadn";
        static readonly int[] SquadOpts = { 2, 4, 6, 8, 10 };
        /// <summary>The wide squad opened for one map (the old __sqPaid {key, n}).</summary>
        public static int PaidN; public static string PaidKey;

        /// <summary>__sqN for a map: the opened 6 / 8 / 10 for this map, else the kept 2 or 4.</summary>
        public static int SquadN(string mapId) => Difficulty.SquadSize(PlayerPrefs.GetInt(KSquadN, 4), PaidKey != null && PaidKey == mapId ? PaidN : 0);

        static bool AdStandIn => Application.isEditor || Debug.isDebugBuild;

        readonly List<(int n, RectTransform rt, Image bg, Text tx)> sqBtns = new List<(int, RectTransform, Image, Text)>();
        Text sqMsg, sqHead; float sqMsgT;

        void BuildSquad()
        {
            sqHead = Txt("sqh", mission, TL, TL, Vector2.zero, new Vector2(380, 22), 15, TextAnchor.LowerLeft, Gold, FontStyle.Bold); sqHead.text = "DƏSTƏ";
            for (int i = 0; i < SquadOpts.Length; i++)
            {
                int n = SquadOpts[i];
                var rt = Button("sq" + n, mission, TL, new Vector2(i * 78, 0), new Vector2(68, 36), n.ToString(), false, out var bg, 16);
                var tx = rt.GetComponentInChildren<Text>();
                sqBtns.Add((n, rt, bg, tx));
            }
            sqMsg = Txt("sqm", mission, TL, TL, Vector2.zero, new Vector2(380, 20), 14, TextAnchor.UpperLeft, new Color(1, 1, 1, .7f));
        }

        /// <summary>The squad row right under the brief's mission list (n missions), so a short screen keeps it above BAŞLA.</summary>
        void PlaceSquad(int n)
        {
            float y = -32 - n * MissionStep - 4;
            sqHead.rectTransform.anchoredPosition = new Vector2(0, y);
            foreach (var b in sqBtns) b.rt.anchoredPosition = new Vector2(b.rt.anchoredPosition.x, y - 22);
            sqMsg.rectTransform.anchoredPosition = new Vector2(0, y - 60);
        }

        /// <summary>The squad row for the brief's map: hidden on the vehicle maps (none of them are in the catalog yet) and the sniper
        /// variant; the chosen size lit, 6 / 8 / 10 marked REK until opened (✓).</summary>
        void HiliteSquad()
        {
            if (cur == null || sqBtns.Count == 0) return;
            bool sniper = mbtns.Count > 0 && mbtns[msel].mi != null && mbtns[msel].mi.id.EndsWith("@sniper");
            foreach (var b in sqBtns) b.rt.gameObject.SetActive(!sniper);
            int N = SquadN(cur.id); bool paid = PaidKey == cur.id && PaidN > 4;
            foreach (var b in sqBtns)
            {
                b.bg.color = b.n == N ? new Color(1f, .835f, .29f, .35f) : new Color(1, 1, 1, .12f);
                b.tx.text = b.n <= 4 ? b.n.ToString() : b.n + (paid ? " ✓" : " REK");
            }
            if (sniper) SquadMsg("Snayper variantı: yalnız bir yoldaş");
        }

        void SquadMsg(string m) { if (sqMsg == null) return; sqMsg.text = m ?? ""; sqMsgT = 4; }

        void TickSquadMsg(float dt) { if (sqMsgT > 0 && (sqMsgT -= dt) <= 0 && sqMsg != null) sqMsg.text = ""; }

        /// <summary>A press on the squad row (the old #squad click handler).</summary>
        bool SquadInput(Vector2 at)
        {
            foreach (var b in sqBtns)
            {
                if (!Hit(b.rt, at)) continue;
                PickSquad(b.n); return true;
            }
            return false;
        }

        /// <summary>2 / 4: kept (and the opened wide one dropped); 6 / 8 / 10: opened for this map by the ad (the stand-in here).</summary>
        public void PickSquad(int n)
        {
            if (cur == null) return;
            if (n <= 4) { PlayerPrefs.SetInt(KSquadN, n); PlayerPrefs.Save(); PaidN = 0; SquadMsg(""); HiliteSquad(); return; }
            if (PaidKey == cur.id && PaidN > 4) { PaidN = n; HiliteSquad(); return; }
            if (!AdStandIn) { SquadMsg("Reklam hazır deyil"); return; }
            PaidKey = cur.id; PaidN = n; SquadMsg("Bu missiya üçün açıldı"); HiliteSquad();
        }
    }
}
