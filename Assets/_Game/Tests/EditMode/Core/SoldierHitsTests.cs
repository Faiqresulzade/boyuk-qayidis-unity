using BQ.Core.Player;
using NUnit.Framework;

namespace BQ.Tests
{
    public class SoldierHitsTests
    {
        [Test]
        public void Head_Body_Legs_AndDistance()
        {
            // a soldier at the origin facing −Z; shots along +X at the head / chest / shin heights
            Assert.AreEqual(0, SoldierHits.Hit(-10, 1.66, -.05, 1, 0, 0, 300, 0, 0, 0, 0, 0, out var t)); Assert.AreEqual(10 - .17, t, 1e-9);
            Assert.AreEqual(1, SoldierHits.Hit(-10, 1.34, 0, 1, 0, 0, 300, 0, 0, 0, 0, 0, out _));
            Assert.AreEqual(4, SoldierHits.Hit(-10, .25, 0, 1, 0, 0, 300, 0, 0, 0, 0, 0, out _));
            Assert.AreEqual(-1, SoldierHits.Hit(-10, 2.2, 0, 1, 0, 0, 300, 0, 0, 0, 0, 0, out _));
            Assert.AreEqual(34 * 3.2, SoldierHits.Damage(34, 0, 20), 1e-9);
            Assert.AreEqual(34 * .75 * .85, SoldierHits.Damage(34, 3, 80), 1e-9);
            Assert.AreEqual(130 * 1.3, SoldierHits.Health(true, true), 1e-9);
        }
    }
}
