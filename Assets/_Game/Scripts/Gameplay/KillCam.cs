// The final-kill camera (old 2.9.4 __kcMaybe): when a kill clears the mission's last stage, time slows to 1/5 for 2 s (real time)
// and a camera circles the fallen enemy from a side it can see him from; one frame of it is kept (persistentDataPath/son_vurus.png)
// for the victory screen's share (the share itself comes with the native share, Faz 12). The win screen waits for it.
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class KillCam : MonoBehaviour
    {
        public static bool Active { get; private set; }
        public static string LastShot { get; private set; }
        Camera cam; Vector3 at; float a0, t; bool shot;

        /// <summary>Starts the slow circle around the point (the enemy's chest), the view from the player's side turned by .9 rad.</summary>
        public static void Play(Vector3 enemy, Vector3 player, BoxWorldProbe probe = null)
        {
            if (Active) return;
            var go = new GameObject("KillCam"); var k = go.AddComponent<KillCam>();
            k.at = enemy + Vector3.up * .8f;
            var d = player - enemy; k.a0 = Mathf.Atan2(d.x, d.z) + .9f;
            if (probe != null) k.a0 = probe(k.at, k.a0);
            k.cam = go.AddComponent<Camera>(); k.cam.fieldOfView = 42; k.cam.nearClipPlane = .1f; k.cam.farClipPlane = 1200; k.cam.depth = 50;
            Active = true; Time.timeScale = .2f; k.Place();
        }

        /// <summary>Picks a side the camera can see the enemy from (the old one-ray-per-candidate test).</summary>
        public delegate float BoxWorldProbe(Vector3 target, float a0);

        void Place()
        {
            float a = a0 + t * .35f, r = 4.2f;
            cam.transform.position = at + new Vector3(Mathf.Sin(a) * r, 1.3f, Mathf.Cos(a) * r);
            cam.transform.LookAt(at);
        }

        void Update()
        {
            t += Time.unscaledDeltaTime; Place();
            if (!shot && t > .6f)
            {
                shot = true; LastShot = System.IO.Path.Combine(Application.persistentDataPath, "son_vurus.png");
                try { ScreenCapture.CaptureScreenshot(LastShot); } catch { LastShot = null; }
            }
            if (t >= 2f) { if (Time.timeScale > 0) Time.timeScale = 1; Active = false; Destroy(gameObject); }
        }

        void OnDestroy() { if (Active) { Active = false; if (Time.timeScale > 0) Time.timeScale = 1; } }

        void OnGUI()
        {
            var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * .05f), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            st.normal.textColor = new Color(1f, .84f, .3f);
            GUI.Label(new Rect(0, Screen.height * .12f, Screen.width, Screen.height * .08f), "SON VURUŞ", st);
            GUI.color = new Color(0, 0, 0, .85f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height * .07f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height * .93f, Screen.width, Screen.height * .07f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
