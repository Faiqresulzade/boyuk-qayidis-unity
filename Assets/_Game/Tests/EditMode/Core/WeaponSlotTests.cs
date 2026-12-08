// B1 / A6 — the slots: the primary slot's guns (the AK + a PKM / SVD taken from a fallen enemy) cycled by tapping the slot again,
// the shared 7.62 reserve, the launchers' slots (RPG / İqla) usable only with a rocket, and the loot going into them.
using System;
using System.Linq;
using BQ.Core.Mission;
using BQ.Core.Player;
using NUnit.Framework;

namespace BQ.Tests
{
    public class WeaponSlotTests
    {
        static GunDef Pkm() => new GunDef { Id = "rifle", Name = "PKM pulemyotu", MagSize = 100, ReserveMax = 300, Rate = .1, Dmg = 40, Pool = "762", Sound = "mg" };
        static GunDef Svd() => new GunDef { Id = "rifle", Name = "SVD snayper tüfəngi", MagSize = 10, ReserveMax = 60, Rate = .34, Dmg = 100, Auto = false, Pool = "762", Scope = "pso" };
        static GunDef Armory(string id) => id == "pkm" ? Pkm() : id == "svd" ? Svd() : null;

        static Gunner Kit() => new Gunner(GunDef.Ak74m(), GunDef.Pistol(), GunDef.Rpg(), GunDef.Sam());

        [Test]
        public void Launchers_OnlyWithARocket_NextSlotSkipsThem()
        {
            var g = Kit(); var m = new PlayerMotor();
            Assert.AreEqual(1, g.NextSlot()); g.SwitchTo(m, 1); g.SwitchT = 0;
            Assert.AreEqual(0, g.NextSlot(), "no rockets: back to the rifle");
            g.SwitchTo(m, 2); Assert.AreEqual(1, g.Wi, "RPG without a rocket");
            g.Ammo[2].Mag = 1; g.Ammo[2].Reserve = 2;
            Assert.AreEqual(2, g.NextSlot()); g.SwitchTo(m, 2); Assert.AreEqual(2, g.Wi);
        }

        [Test]
        public void Loot_Rockets_762_AndAPkm_IntoThePrimarySlot()
        {
            var g = Kit(); var n = new Grenades();
            var c = new Crate(); c.Items.Add(("rocket", 6, null)); c.Items.Add(("a762", 100, null)); c.Items.Add(("wpn", 1, "pkm")); c.Items.Add(("sam", 1, null));
            Assert.IsFalse(Crate.Carryable("a762", g), "7.62 without a 7.62 gun");
            var got = c.TakeInto(g, n, Armory);
            Assert.AreEqual(1, g.Ammo[2].Mag); Assert.AreEqual(4, g.Ammo[2].Reserve, "RPG: 1 in the tube + 4");
            Assert.AreEqual(1, g.Ammo[3].Mag);
            Assert.AreEqual(2, g.Prim.Count); Assert.AreEqual("PKM pulemyotu", g.Prim[1].g.Name);
            Assert.IsTrue(Crate.Carryable("a762", g));
            Assert.AreEqual(100, g.Pools["762"].Reserve, "the 7.62 in the same go (the weapon taken first)");
            Assert.AreEqual(1, c.Items.Single(i => i.k == "rocket").n, "the rocket that did not fit stays (1 + 4 carried)");
            // the slot tapped again: the PKM with 100 in the belt and the pool's reserve; an SVD shares the pool
            var m = new PlayerMotor();
            Assert.IsTrue(g.CyclePrimary(m)); Assert.AreEqual("PKM pulemyotu", g.Gun.Name); Assert.AreEqual(100, g.Am.Mag); Assert.AreEqual(100, g.Am.Reserve);
            Assert.IsTrue(g.AddPrimary(Svd())); Assert.IsFalse(g.AddPrimary(Pkm()), "the same gun twice");
            g.SwitchT = 0; g.CyclePrimary(m); Assert.AreEqual("SVD snayper tüfəngi", g.Gun.Name);
            g.Am.Reserve -= 30; Assert.AreEqual(70, g.Pools["762"].Reserve, "the SVD draws on the same 7.62");
            g.SwitchT = 0; g.CyclePrimary(m); Assert.AreEqual("AK-74M", g.Gun.Name, "round to the AK");
        }
    }
}
