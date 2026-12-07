// T9.3 — the menu's daily panel (bottom left): the streak (AL), today's three tasks with their progress (AL when done), the
// mission of the day (+300), the crate's clock (AÇ when ready). State and rules: DailyProfile over BQ.Core.Daily.
using System.Collections.Generic;
using System.Linq;
using BQ.Data;
using UnityEngine;
using UnityEngine.UI;
using static BQ.Gameplay.Ui;

namespace BQ.Gameplay
{
    public sealed partial class GameFlow
    {
        RectTransform daily, bStreak, bCrate; Text dStreak, dMission, dCrate; readonly Text[] dTask = new Text[3]; readonly RectTransform[] bTask = new RectTransform[3];
        List<string> dIds = new List<string>(); float dTick;

        void BuildDaily()
        {
            // the pool of the day: the maps in order, their playable missions (no endless, no variants)
            DailyProfile.Pool = new List<(string, string)>();
            foreach (var m in catalog.maps.Where(m => m != null).OrderBy(m => m.order))
                foreach (var mi in m.missions ?? new List<MissionInfo>())
                    if (mi.id != "endless" && !mi.id.Contains("@") && mi.json != null && BQ.Core.Mission.MissionRunner.Supports(JObjectOf(mi))) DailyProfile.Pool.Add((m.id, mi.id));

            // (the menu's 1280×720 reference: the cards end ~270 above the bottom, the panel stays under them)
            daily = Rt("daily", menu, BL, BL, new Vector2(36, 42), new Vector2(560, 200));
            Img("bg", daily, CC, CC, Vector2.zero, new Vector2(560, 200), new Color(1, 1, 1, .06f));
            Img("top", daily, TC, TC, Vector2.zero, new Vector2(560, 3), Gold);
            Txt("h", daily, TL, TL, new Vector2(12, -9), new Vector2(300, 18), 14, TextAnchor.UpperLeft, Gold, FontStyle.Bold).text = "GÜNDƏLİK";
            dStreak = Txt("streak", daily, TL, TL, new Vector2(12, -32), new Vector2(440, 18), 14, TextAnchor.UpperLeft, Color.white);
            bStreak = Button("bStreak", daily, TR, new Vector2(-46, -40), new Vector2(76, 22), "AL", true, out _, 13);
            for (int i = 0; i < 3; i++)
            {
                dTask[i] = Txt("task" + i, daily, TL, TL, new Vector2(12, -58 - i * 24), new Vector2(440, 18), 13, TextAnchor.UpperLeft, new Color(1, 1, 1, .9f));
                bTask[i] = Button("bTask" + i, daily, TR, new Vector2(-46, -66 - i * 24), new Vector2(76, 20), "AL", true, out _, 12);
            }
            dMission = Txt("mission", daily, TL, TL, new Vector2(12, -136), new Vector2(536, 18), 13, TextAnchor.UpperLeft, new Color(.6f, .85f, 1f));
            dCrate = Txt("crate", daily, TL, TL, new Vector2(12, -162), new Vector2(440, 18), 13, TextAnchor.UpperLeft, new Color(1, 1, 1, .8f));
            bCrate = Button("bCrate", daily, TR, new Vector2(-46, -170), new Vector2(76, 20), "AÇ", true, out _, 12);
            RefreshDaily();
        }

        static Newtonsoft.Json.Linq.JObject JObjectOf(MissionInfo mi) { try { return Newtonsoft.Json.Linq.JObject.Parse(mi.json.text); } catch { return new Newtonsoft.Json.Linq.JObject(); } }

        string MapName(string id) { var m = catalog.maps.FirstOrDefault(x => x != null && x.id == id); return m != null ? m.nameAz : id; }

        void RefreshDaily()
        {
            if (daily == null) return;
            var s = DailyProfile.Streak;
            dStreak.text = s.Can ? $"Seriya: gün {s.Day} / 7 — <color=#ffd54a>+{BQ.Core.Daily.StreakCoins(s)} coin</color>" + (s.Gap >= 3 && s.Gap < 99 ? " (qayıdış bonusu)" : "")
                                 : $"Seriya: gün {s.Day} / 7 — bu gün alındı";
            bStreak.gameObject.SetActive(s.Can);
            dIds = DailyProfile.Tasks;
            for (int i = 0; i < 3; i++)
            {
                if (i >= dIds.Count) { dTask[i].text = ""; bTask[i].gameObject.SetActive(false); continue; }
                var id = dIds[i]; var def = BQ.Core.Daily.Task(id); int p = DailyProfile.Progress(id); bool cl = DailyProfile.Claimed(id);
                dTask[i].text = $"{(cl ? "<color=#8fd07a>✔</color>" : "•")}  {DailyProfile.TaskName(id)}  <color=#ffffffaa>{p}/{def.N}</color>  <color=#ffd54a>+{def.Coins}</color>";
                bTask[i].gameObject.SetActive(DailyProfile.CanClaim(id));
            }
            var dm = DailyProfile.Mission(DailyProfile.Pool);
            if (dm == null) dMission.text = "";
            else
            {
                var m = catalog.maps.FirstOrDefault(x => x != null && x.id == dm.Value.map); var mi = m?.missions?.FirstOrDefault(q => q.id == dm.Value.mid);
                dMission.text = $"Günün missiyası: {MapName(dm.Value.map)} · {(mi != null ? MissionTitle(mi) : dm.Value.mid)}  " + (DailyProfile.MissionDoneToday ? "<color=#8fd07a>✔ keçildi</color>" : "<color=#ffd54a>+300</color>");
            }
            if (!DailyProfile.HasCrate) { dCrate.text = "Sandıq: missiya qazan — sandıq gələcək"; bCrate.gameObject.SetActive(false); }
            else
            {
                var left = DailyProfile.CrateLeft; bool ready = left <= System.TimeSpan.Zero;
                dCrate.text = ready ? "Sandıq hazırdır!" : $"Sandıq: {(int)left.TotalHours} s {left.Minutes:00} dəq {left.Seconds:00} san";
                bCrate.gameObject.SetActive(ready);
            }
        }

        void RefreshProfile() => profile.text = $"COIN {Profile.Coins}    ·    {Up(Profile.RankName)}    ·    XP {Profile.Xp}" + (Profile.XpToNext > 0 ? $" / {Profile.Xp + Profile.XpToNext}" : "");

        /// <summary>The panel's clicks (true if one was taken) and the crate's clock.</summary>
        bool DailyInput(bool press, Vector2 at)
        {
            if (daily == null) return false;
            dTick -= Time.unscaledDeltaTime; if (dTick <= 0) { dTick = 1; if (DailyProfile.HasCrate) RefreshDaily(); }
            if (!press) return false;
            int got = 0;
            if (Hit(bStreak, at)) got = DailyProfile.ClaimStreak();
            else if (Hit(bCrate, at)) got = DailyProfile.OpenCrate();
            else for (int i = 0; i < 3 && i < dIds.Count; i++) if (Hit(bTask[i], at)) { got = DailyProfile.Claim(dIds[i]); break; }
            if (got <= 0) return false;
            RefreshDaily(); RefreshProfile();
            Debug.Log($"[BQ-DAILY] +{got} coin");
            return true;
        }
    }
}
