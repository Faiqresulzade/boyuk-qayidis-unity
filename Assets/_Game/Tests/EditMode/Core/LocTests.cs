// T9.8 — the language table (Resources/Lang/en.json: the old game's az → en pairs + the new lines) through BQ.Core.Loc:
// whole texts, the menu's upper case, numbers and names in templates, rich-text tags, " · " parts, the map data's texts, and
// Azerbaijani left as it is when the language is az or a text is unknown.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BQ.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class LocTests
    {
        /// <summary>A path from the repo root (TestData.Root is data/export).</summary>
        static string Repo(string rel) => Path.Combine(TestData.Root, "..", "..", rel);

        [OneTimeSetUp]
        public void Load()
        {
            var o = JObject.Parse(File.ReadAllText(Repo("Assets/_Game/Resources/Lang/en.json")));
            Loc.Clear(); Loc.Load(o.Properties().Select(p => new KeyValuePair<string, string>(p.Name, (string)p.Value)));
        }
        [TearDown] public void Back() => Loc.Set("az");

        [Test]
        public void Az_LeavesEverything()
        {
            Loc.Set("az");
            Assert.AreEqual("PARAMETRLƏR", Loc.T("PARAMETRLƏR"));
            Assert.AreEqual("Kamera", Loc.T("Kamera"));
        }

        [Test]
        public void En_Whole_Upper_Templates_Tags_Parts()
        {
            Loc.Set("en");
            Assert.Greater(Loc.Count, 3000);
            Assert.AreEqual("Camera", Loc.T("Kamera"));                          // the old table
            Assert.AreEqual("SETTINGS", Loc.T("PARAMETRLƏR"));                   // a new line
            Assert.AreEqual("On", Loc.T("Açıq"));
            Assert.AreEqual("STAGE 2 / 6", Loc.T("MƏRHƏLƏ 2 / 6"));              // numbers
            Assert.AreEqual("Ramil has fallen. Rest in peace.", Loc.T("Ramil şəhid oldu. Allah rəhmət eləsin."));   // a leading name
            Assert.AreEqual("Kamran: I'm hit! Still fighting!", Loc.T("Kamran: Yaralandım! Döyüşü davam etdirirəm!"));
            Assert.AreEqual("Squad: moving to attack — 42 m ahead!", Loc.T("Dəstə: Hücuma keçirik — 42 m irəli!"));
            Assert.AreEqual("<color=#8fd0ff>HQ:</color> No medkits left", Loc.T("<color=#8fd0ff>Qərargah:</color> Tibbi çanta qalmayıb"));   // tags kept
            Assert.AreEqual("ARTILLERY · COORDINATES · DISTANCE 61 m · STRIKES: 1", Loc.T("ARTİLLERİYA · KOORDİNAT · MƏSAFƏ 61 m · ZƏRBƏ: 1"));
            Assert.AreEqual("SCORE\n1200", Loc.T("XAL\n1200"));
            Assert.AreEqual("  FIRE  ", Loc.T("  ATƏŞ  "));                        // the spaces around kept
            Assert.AreEqual("Bu mətn cədvəldə yoxdur", Loc.T("Bu mətn cədvəldə yoxdur"));   // unknown: as it is
            Assert.AreEqual("Win 1 mission(s)  0/1  +150", Loc.T("1 missiya qazan  0/1  +150"));   // the daily rows (two-space parts)
            Assert.AreEqual("[F] hold — revive: Elvin (41 s)", Loc.T("[F] saxla — qaldır: Elvin (41 s)"));
        }

        [Test]
        public void En_TheMapData()
        {
            Loc.Set("en");
            var def = JObject.Parse(File.ReadAllText(Repo("Assets/_Game/Maps/fuzuli/Data/def_az.json")));
            string brief = (string)def["brief"];
            Assert.IsFalse(string.IsNullOrEmpty(brief));
            string en = Loc.T(brief);
            Assert.AreNotEqual(brief, en, "Füzulinin brifinqi tərcümə olunmadı");
            int facts = 0, done = 0;
            foreach (var f in (JArray)def["facts"]) { facts++; if (Loc.T("•  " + (string)f) != "•  " + (string)f) done++; }   // as the brief lists them
            Assert.AreEqual(facts, done, "faktlar");
        }
    }
}
