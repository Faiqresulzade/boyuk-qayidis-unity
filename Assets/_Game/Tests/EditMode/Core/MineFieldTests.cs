// T6.2 — the old minefield: the same mines as the old buildMinefield (positions taken from the old code's own generator
// run in node on Füzuli's "mina" stage and on an x-axis lane), the spacing / exit clearance, seen / fuse / blast / defuse.
using System;
using System.Linq;
using BQ.Core.Mission;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BQ.Tests
{
    public class MineFieldTests
    {
        static JObject FuzuliStage() => (JObject)((JArray)((JObject)TestData.Json("maps/fuzuli/mission_main.json"))["stages"])[0];

        [Test]
        public void Fuzuli_Mina_SameMinesAsTheOldCode()
        {
            var f = new MineField(FuzuliStage(), 0, 1);
            Assert.AreEqual(44, f.Mines.Count);
            Assert.AreEqual(30.331830494, f.Mines[0].X, 1e-6); Assert.AreEqual(96.093014520, f.Mines[0].Z, 1e-6);
            Assert.AreEqual(35.398773547, f.Mines[1].X, 1e-6); Assert.AreEqual(105.557519101, f.Mines[1].Z, 1e-6);
            Assert.AreEqual(16.743852800, f.Mines[2].X, 1e-6); Assert.AreEqual(129.823980153, f.Mines[2].Z, 1e-6);
            Assert.AreEqual(24.553139908, f.Mines[43].X, 1e-6); Assert.AreEqual(96.499321944, f.Mines[43].Z, 1e-6);
        }

        [Test]
        public void XAxisLane_SameMinesAsTheOldCode()
        {
            var st = JObject.Parse(@"{""zone"":{""x0"":0,""x1"":200,""z0"":-20,""z1"":20},""exit"":{""x"":190,""z"":3,""r"":5},""mines"":30,""axis"":""x""}");
            var f = new MineField(st, 2, 7);
            Assert.AreEqual(30, f.Mines.Count);
            Assert.AreEqual(163.531852700, f.Mines[0].X, 1e-6); Assert.AreEqual(12.551238537, f.Mines[0].Z, 1e-6);
            Assert.AreEqual(199.178570695, f.Mines[1].X, 1e-6); Assert.AreEqual(13.187559505, f.Mines[1].Z, 1e-6);
            Assert.AreEqual(2.781604696, f.Mines[2].X, 1e-6); Assert.AreEqual(1.735005800, f.Mines[2].Z, 1e-6);
            Assert.AreEqual(167.018695967, f.Mines[29].X, 1e-6); Assert.AreEqual(-4.734400618, f.Mines[29].Z, 1e-6);
        }

        [Test]
        public void Spacing_ExitClearance_AndZone()
        {
            var st = FuzuliStage(); var f = new MineField(st, 0, 1);
            var z = st["zone"]; var ex = st["exit"];
            for (int i = 0; i < f.Mines.Count; i++)
            {
                var a = f.Mines[i];
                Assert.That(a.X, Is.InRange((double)z["x0"], (double)z["x1"])); Assert.That(a.Z, Is.InRange((double)z["z0"], (double)z["z1"]));
                Assert.That(Math.Sqrt(Math.Pow(a.X - (double)ex["x"], 2) + Math.Pow(a.Z - (double)ex["z"], 2)), Is.GreaterThanOrEqualTo(MineField.ExitClear));
                for (int j = 0; j < i; j++) Assert.That(Math.Sqrt(Math.Pow(a.X - f.Mines[j].X, 2) + Math.Pow(a.Z - f.Mines[j].Z, 2)), Is.GreaterThanOrEqualTo(MineField.Spacing));
            }
        }

        [Test]
        public void SeenFromFarCrouching_StandingLess()
        {
            var f = new MineField(FuzuliStage(), 0, 1); var m = f.Mines[0]; var seen = new System.Collections.Generic.List<MineField.Mine>(); f.Revealed += seen.Add;
            f.Update(.016, m.X + 4, m.Z, false, true, false); Assert.IsFalse(seen.Contains(m), "4 m standing: not seen");
            f.Update(.016, m.X + 4, m.Z, true, true, false); Assert.IsTrue(seen.Contains(m), "4 m crouching: seen");
            Assert.IsTrue(m.Seen);
        }

        [Test]
        public void StepOn_ClickThenBlastAfterTheFuse()
        {
            var f = new MineField(FuzuliStage(), 0, 1); var m = f.Mines[0]; int click = 0, boom = 0; f.Clicked += _ => click++; f.Exploded += _ => boom++;
            f.Update(.016, m.X + .5, m.Z, false, true, false);
            Assert.AreEqual(1, click); Assert.AreEqual(0, boom);
            for (int i = 0; i < 20; i++) f.Update(.016, m.X + 20, m.Z, false, true, false);   // .32 s
            Assert.AreEqual(0, boom, "the fuse is .4 s");
            for (int i = 0; i < 8; i++) f.Update(.016, m.X + 20, m.Z, false, true, false);
            Assert.AreEqual(1, boom); Assert.IsTrue(m.Gone);
        }

        [Test]
        public void InTheAir_NoClick()
        {
            var f = new MineField(FuzuliStage(), 0, 1); var m = f.Mines[0]; int click = 0; f.Clicked += _ => click++;
            f.Update(.016, m.X + .3, m.Z, false, false, false);
            Assert.AreEqual(0, click, "a jump over it: it needs the ground");
        }

        [Test]
        public void Defuse_HoldFFor2p5Seconds_NearASeenMine()
        {
            var f = new MineField(FuzuliStage(), 0, 1); var m = f.Mines[0]; int defused = 0, score = 0; f.Defused += _ => defused++;
            f.Update(.016, m.X + 1.5, m.Z, true, true, false);   // seen (crouching, 1.5 m)
            Assert.IsTrue(m.Seen);
            for (int i = 0; i < 100; i++) score += f.Update(.016, m.X + 1.5, m.Z, true, true, true);   // 1.6 s
            Assert.AreEqual(0, defused); Assert.Greater(f.DefuseProgress, .5);
            for (int i = 0; i < 70; i++) score += f.Update(.016, m.X + 1.5, m.Z, true, true, true);   // 2.7 s
            Assert.AreEqual(1, defused); Assert.AreEqual(MineField.DefuseScore, score); Assert.IsFalse(m.Armed);
            // a defused mine no longer goes off
            int boom = 0; f.Exploded += _ => boom++;
            for (int i = 0; i < 40; i++) f.Update(.016, m.X, m.Z, false, true, false);
            Assert.AreEqual(0, boom);
        }

        [Test]
        public void ReleasingFResetsTheHold()
        {
            var f = new MineField(FuzuliStage(), 0, 1); var m = f.Mines[0];
            f.Update(.016, m.X + 1.5, m.Z, true, true, false);
            for (int i = 0; i < 80; i++) f.Update(.016, m.X + 1.5, m.Z, true, true, true);
            f.Update(.016, m.X + 1.5, m.Z, true, true, false);
            Assert.AreEqual(0, f.DefuseProgress, 1e-9);
        }
    }
}
