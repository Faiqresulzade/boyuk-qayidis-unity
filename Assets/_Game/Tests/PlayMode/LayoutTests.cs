// K4 — "Düymələrin yeri": a moved button keeps its place after the scene is loaded again, SIFIRLA puts it back; the editor holds
// the game still. The player's own saved layout is kept aside and put back.
using System.Collections;
using System.IO;
using BQ.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BQ.Tests
{
    public class LayoutTests
    {
        string saved; bool had;
        [SetUp] public void Keep() { had = PlayerPrefs.HasKey(TouchControls.KLayout); saved = PlayerPrefs.GetString(TouchControls.KLayout, ""); PlayerPrefs.DeleteKey(TouchControls.KLayout); }
        [TearDown] public void Back() { if (had) PlayerPrefs.SetString(TouchControls.KLayout, saved); else PlayerPrefs.DeleteKey(TouchControls.KLayout); Time.timeScale = 1; }

        IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Game/Maps/fuzuli/fuzuli.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            yield return null; yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator MovedButton_KeepsItsPlace_ResetPutsItBack()
        {
            if (!File.Exists("Assets/_Game/Maps/fuzuli/fuzuli.unity")) Assert.Ignore("səhnə yoxdur");
            yield return Load();
            var tc = Object.FindAnyObjectByType<PlayerController>().touch; tc.Show(); yield return null;
            var def = tc.Pos("fire");
            tc.BeginEdit(); Assert.IsTrue(tc.Editing); Assert.AreEqual(0f, Time.timeScale);
            tc.Move("fire", def.x + 60, def.y + 40); var moved = tc.Pos("fire");
            Assert.AreNotEqual(def, moved);
            tc.EndEdit(true); Assert.IsFalse(tc.Editing); Assert.AreEqual(1f, Time.timeScale);
            StringAssert.Contains("fire:", PlayerPrefs.GetString(TouchControls.KLayout, ""));

            yield return Load();
            tc = Object.FindAnyObjectByType<PlayerController>().touch; tc.Show(); yield return null;
            Assert.AreEqual(moved, tc.Pos("fire"), "yer saxlanmadı");
            tc.ResetLayout(); Assert.AreEqual(def, tc.Pos("fire")); Assert.IsFalse(PlayerPrefs.HasKey(TouchControls.KLayout));
        }
    }
}
