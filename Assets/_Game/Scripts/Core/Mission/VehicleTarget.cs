// T6.2 — the vehicles a `destroy` stage names (stage "targets": ["qrad1", …] → the mission's "veh" list gives the ids in
// order, "vehicles" the records), engine-free: hit points, size, the explosives the player plants ([F] 2.5 s within half the
// vehicle's length + 1.6 m, 5 s fuse, 5000 damage — the old plant() / updateCharges()), and the old explosion's share for
// vehicles: vdmg · (1 − d / R), d from the vehicle's edge (vdmg: 260 soft, 90 BTR / Grad, 40 others).
using System;

namespace BQ.Core.Mission
{
    public sealed class VehicleTarget
    {
        public string Id, Key, Type, Name;     // Id = "v23", Key = "qrad1"
        public double X, Y, Z, Yaw, MaxHp, Hp;
        public double HalfW = 1.3, HalfD = 3.6;   // metres (the box the plant range and the visual use)
        public bool Static, Charged;
        public bool Dead => Hp <= 0;
        public event Action<VehicleTarget> Died;

        /// <summary>The size by type (the old info.hw / hd are in the vehicle table; these are the trucks' / tanks' bodies).</summary>
        public static void SizeOf(string type, out double hw, out double hd)
        {
            switch (type)
            {
                case "grad": hw = 1.4; hd = 3.8; break;      // an urals-chassis rocket launcher
                case "tank": hw = 1.7; hd = 3.8; break;
                case "btr": hw = 1.5; hd = 3.5; break;
                default: hw = 1.3; hd = 3.2; break;
            }
        }

        /// <summary>The plant's reach: half the longer side + 1.6 m (the old o(…, max(hw, hd) / 2 + 1.6) with hw / hd full sizes).</summary>
        public double PlantRange => Math.Max(HalfW, HalfD) + 1.6;

        public void Damage(double amount)
        {
            if (Dead || amount <= 0) return;
            Hp -= amount;
            if (Hp <= 0) { Hp = 0; Died?.Invoke(this); }
        }

        /// <summary>An explosion at (x, z) of radius <paramref name="r"/>: vdmg · (1 − d / r), d from the body's edge.</summary>
        public void Blast(double x, double z, double r, double? vdmg = null)
        {
            if (Dead) return;
            double d = Math.Max(0, Math.Sqrt((X - x) * (X - x) + (Z - z) * (Z - z)) - Math.Min(HalfW, HalfD));
            if (d > r) return;
            double f = vdmg ?? (Type == "btr" || Type == "grad" ? 90 : 40);
            Damage(f * (1 - d / r));
        }
    }

    /// <summary>The explosive on a vehicle: beeps, goes off after <see cref="Fuse"/> s.</summary>
    public sealed class Charge
    {
        public const double Fuse = 5, PlantTime = 2.5, Damage = 5000, BlastRadius = 7, BlastHurtPlayer = 130;
        public VehicleTarget V; public double T = Fuse, Beep;
        public bool Armed => T > 0;
    }
}
