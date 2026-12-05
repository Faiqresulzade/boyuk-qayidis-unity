// T4.7 — the player's gear, as the old game (fr table, n3()): a helmet and a vest, levels 0–3, each with a durability.
// A hit on the head goes to the helmet, on the torso and every blast to the vest (a blast at half the vest's cut); the
// piece takes away its share (level 1 30 %, 2 40 %, 3 55 %) while it has durability, and loses 1.4 × what it stopped.
// The motor then doubles what is left (the old takeDamage). Level 0 or a worn-out piece stops nothing.
using System;

namespace BQ.Core.Player
{
    public sealed class Armor
    {
        public static readonly double[] HelmetDur = { 0, 80, 150, 230 }, VestDur = { 0, 200, 220, 250 }, Cut = { 0, .3, .4, .55 };
        public static readonly int[] PackCap = { 0, 150, 220, 300 };

        public int Helmet = 1, Vest = 1, Pack = 1;
        public double HelmetLeft = 80, VestLeft = 200;

        /// <summary>New pieces at full durability.</summary>
        public void Equip(int helmet, int vest, int pack)
        {
            Helmet = helmet; Vest = vest; Pack = pack;
            HelmetLeft = HelmetDur[Math.Max(0, Math.Min(3, helmet))]; VestLeft = VestDur[Math.Max(0, Math.Min(3, vest))];
        }

        /// <summary>What reaches the body (before the motor's × 2). part: "head", "torso", other / null; blast: explosions.</summary>
        public double Reduce(double amount, string part, bool blast)
        {
            bool head = !blast && part == "head", vest = blast || part == "torso";
            if (!head && !vest) return amount;
            int lv = head ? Helmet : Vest; double left = head ? HelmetLeft : VestLeft;
            double s = Cut[Math.Max(0, Math.Min(3, lv))] * (blast ? .5 : 1);
            if (s <= 0 || left <= 0) return amount;
            double r = amount * s;
            if (head) HelmetLeft = Math.Max(0, left - r * 1.4); else VestLeft = Math.Max(0, left - r * 1.4);
            return amount - r;
        }
    }
}
