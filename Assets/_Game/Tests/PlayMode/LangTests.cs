// T9.8 — the language in the menu: Settings → Dil → English turns the menu English at once (and the settings panel itself), the
// choice is kept (bq.lang) and the menu comes back English after the scene loads again; Azerbaijani brings the source texts back.
using System.Collections;
using System.IO;
using System.Linq;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BQ.Tests
{
    public class LangTests
    {
        string kept; bool had;
        [SetUp] public void Keep() { had = PlayerPrefs.HasKey(LocRuntime.KLang); kept = PlayerPrefs.GetString(LocRuntime.KLang, LocRuntime.DeviceLang()); }
        [TearDown] public void Back() { LocRuntime.SetLang(kept); if (!had) PlayerPrefs.DeleteKey(LocRuntime.KLang); }

        static bool Shows(string s) => Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Any(t => t.text == s);

        static IEnumerator Boot()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Game/Scenes/Boot.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null; yield return null; yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Menu_SwitchesToEnglish_Kept_AndBack()
        {
#if !UNITY_EDITOR
            Assert.Ignore("yalnız redaktorda"); yield break;
#endif
            if (!File.Exists("Assets/_Game/Scenes/Boot.unity")) Assert.Ignore("Boot yoxdur");
            LocRuntime.SetLang("az");
            yield return Boot();
            Assert.IsTrue(Shows("XƏRİTƏ SEÇ"), "az menyu yoxdur");
            LocRuntime.SetLang("en");
            yield return null; yield return null;
            Assert.IsTrue(Shows("CHOOSE A MAP"), "menyu ingiliscəyə keçmədi");
            Assert.IsTrue(Shows("SETTINGS"), "PARAMETRLƏR düyməsi");
            Assert.IsFalse(Shows("XƏRİTƏ SEÇ"));
            ScreenCapture.CaptureScreenshot("Temp/menu_en.png");
            Assert.AreEqual("en", PlayerPrefs.GetString(LocRuntime.KLang));

            yield return Boot();   // kept
            Assert.IsTrue(Shows("CHOOSE A MAP"), "dil yadda qalmadı");
            // the brief of Füzuli: its name, brief and facts from the old game's English
            var gf = Object.FindAnyObjectByType<GameFlow>();
            var map = gf.catalog.maps.Find(m => m != null && m.id == "fuzuli");
            typeof(GameFlow).GetMethod("OpenBrief", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(gf, new object[] { map });
            yield return null; yield return null;
            Assert.IsTrue(Shows("Fuzuli"), "xəritə adı"); Assert.IsTrue(Shows("START"), "BAŞLA");
            ScreenCapture.CaptureScreenshot("Temp/brief_en.png");
            yield return null;

            LocRuntime.SetLang("az");
            yield return null; yield return null;
            Assert.IsTrue(Shows("BAŞLA") && Shows("Füzuli"), "az-a qayıtmadı");   // (the brief is open)
            Assert.IsFalse(Shows("START"));
        }
    }
}
