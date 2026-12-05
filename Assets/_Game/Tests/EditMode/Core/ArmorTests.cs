// T4.7 — the old helmet / vest rule (n3 + takeDamage): numbers worked by hand from the old table.
using BQ.Core.Player;
using NUnit.Framework;

namespace BQ.Tests
{
    public class ArmorTests
    {
        [Test]
        public void Vest_TakesItsShare_AndWears()
        {
            var m = new PlayerMotor { Armor = new Armor() };
            m.Armor.Equip(1, 2, 1);                               // vest level 2: 40 %, 220 durability
            double hp = m.Health;
            m.TakeDamage(20, "torso");                            // 20 → 12 → × 2 = 24
            Assert.AreEqual(hp - 24, m.Health, 1e-9);
            Assert.AreEqual(220 - 8 * 1.4, m.Armor.VestLeft, 1e-9);
        }

        [Test]
        public void Helmet_Head_Blast_Limbs()
        {
            var a = new Armor(); a.Equip(3, 3, 1);
            Assert.AreEqual(10 * .45, a.Reduce(10, "head", false), 1e-9);       // helmet 55 %
            Assert.AreEqual(10 * (1 - .55 * .5), a.Reduce(10, null, true), 1e-9); // blast: half the vest's cut
            Assert.AreEqual(10, a.Reduce(10, "limb", false), 1e-9);              // arms and legs: nothing
            a.HelmetLeft = 0;
            Assert.AreEqual(10, a.Reduce(10, "head", false), 1e-9);              // worn out
        }

        [Test]
        public void Fall_NoArmour()
        {
            var m = new PlayerMotor { Armor = new Armor() };
            double hp = m.Health; m.TakeDamage(5);
            Assert.AreEqual(hp - 10, m.Health, 1e-9);
            Assert.AreEqual(200, m.Armor.VestLeft, 1e-9);
        }
    }
}
