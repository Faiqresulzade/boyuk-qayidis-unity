// C4 — the player's squad on the HUD (the old bqx minimap dots and the ✚ over a downed mate): green dots for the mates standing,
// a red ✚ for one who is down (with the seconds he has left), and over him in the world a red ✚ with the distance and his name.
using BQ.Core.Ai;
using UnityEngine;
using UnityEngine.UI;

namespace BQ.Gameplay
{
    public sealed partial class Hud
    {
        readonly System.Collections.Generic.List<Image> mateDots = new System.Collections.Generic.List<Image>();
        readonly System.Collections.Generic.List<Text> mateDown = new System.Collections.Generic.List<Text>(), downMarks = new System.Collections.Generic.List<Text>();

        void BuildSquadUi()
        {
            for (int i = 0; i < PlayerSquad.Names.Length; i++)
            {
                var d = Img("m" + i, mapWorld, CC, CC, Vector2.zero, new Vector2(7, 7), new Color(.45f, .95f, .5f, 1), circle); d.gameObject.SetActive(false); mateDots.Add(d);
                var x = Txt("mx" + i, mapWorld, CC, CC, Vector2.zero, new Vector2(18, 18), 16, TextAnchor.MiddleCenter, new Color(1f, .3f, .25f), FontStyle.Bold);
                x.text = "✚"; x.gameObject.SetActive(false); mateDown.Add(x);
                var w = Txt("dm" + i, root, CC, CC, Vector2.zero, new Vector2(200, 56), 26, TextAnchor.UpperCenter, new Color(1f, .3f, .25f), FontStyle.Bold);
                w.gameObject.SetActive(false); downMarks.Add(w);
            }
        }

        static PlayerSquad Mates => SquadLayer.Current != null ? SquadLayer.Current.Squad : null;

        /// <summary>The mates on the minimap (heading up, the same scale as the enemies).</summary>
        void SquadMap(float heading, float k, Vector3 pp)
        {
            var sq = Mates; int n = sq != null ? sq.M.Count : 0;
            for (int i = 0; i < mateDots.Count; i++)
            {
                bool show = i < n && !sq.M[i].Gone, down = show && sq.M[i].Down;
                Vector2 at = Vector2.zero;
                if (show)
                {
                    var p = MapRuntime.ToUnity(sq.M[i].X, 0, sq.M[i].Z); at = new Vector2(p.x - pp.x, p.z - pp.z);
                    if (at.sqrMagnitude > MapRange * MapRange) at = at.normalized * MapRange;   // on the rim when far
                    at *= k;
                }
                Set(mateDots[i].gameObject, show && !down); Set(mateDown[i].gameObject, down);
                if (show && !down) { mateDots[i].rectTransform.anchoredPosition = at; }
                if (down) { mateDown[i].rectTransform.anchoredPosition = at; mateDown[i].rectTransform.localRotation = Quaternion.Euler(0, 0, -heading); }
            }
        }

        /// <summary>A red ✚ over each downed mate in front of the camera: his name and the metres to him, the seconds he has left.</summary>
        void SquadMarks(Camera cam)
        {
            var sq = Mates; int n = sq != null ? sq.M.Count : 0;
            for (int i = 0; i < downMarks.Count; i++)
            {
                var t = downMarks[i];
                if (i >= n || !sq.M[i].Down || sq.M[i].Gone || cam == null) { Set(t.gameObject, false); continue; }
                var a = sq.M[i]; var w = MapRuntime.ToUnity(a.X, a.Y + 1.2, a.Z);
                var sc = cam.WorldToScreenPoint(w);
                if (sc.z <= .2f || sc.x < 20 || sc.x > Screen.width - 20 || sc.y < 60 || sc.y > Screen.height - 20) { Set(t.gameObject, false); continue; }
                Set(t.gameObject, true);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sc, canvas.worldCamera, out var lp);
                t.rectTransform.anchoredPosition = lp;
                float d = Vector3.Distance(pc.transform.position, w);
                t.text = $"✚\n<size=15>{a.Name} · {Mathf.RoundToInt(d)} m · {BQ.Core.Revive.BleedSecondsLeft((float)a.DeathT)} s</size>";
            }
        }

        static void Set(GameObject g, bool on) { if (g.activeSelf != on) g.SetActive(on); }
    }
}
