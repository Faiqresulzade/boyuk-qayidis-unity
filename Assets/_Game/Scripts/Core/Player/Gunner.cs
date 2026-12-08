// T4.4 — the old player's gun handling (2.9.16 updateWeapons() + fire() for hitscan guns), engine-free and exact:
// fire cadence (auto / semi), the spread cone (hip ↔ ADS, heat, moving, airborne, crouch / prone), recoil into the view
// (pitch / yaw kick, recoilP, heat), reload (stages, empty-mag reload ×1.15, auto-reload), weapon switch (0.45 s),
// holster (0.35 s back), the empty click. Random numbers in the old order (IRandom, like Math.random). Rockets, grenades
// and the knife come later (T4.6). Parity vectors: data/export/vectors/player_gun.json (tools/export/vectors_gun.js).
using System;

namespace BQ.Core.Player
{
    /// <summary>[0, 1) like JS Math.random.</summary>
    public interface IRandom { double Next(); }

    public sealed class SysRandom : IRandom
    {
        readonly Random r; public SysRandom(int seed) { r = new Random(seed); }
        public double Next() => r.NextDouble();
    }

    /// <summary>The old game's seeded generator (fn / mulberry32) as an IRandom (tests, replays).</summary>
    public sealed class OldRandom : IRandom
    {
        readonly BQ.Core.Inf.Rng r; public OldRandom(long seed) { r = new BQ.Core.Inf.Rng(seed); }
        public double Next() => r.Next();
    }

    /// <summary>A gun as the old tables give it (Hr / PWS entries) and its handling mods (PWM / attachments).</summary>
    public sealed class GunDef
    {
        public string Id = "rifle", Name = "AK-74M";
        public int MagSize = 30, ReserveMax = 240, Pellets;
        public double Rate = .092, Dmg = 34, Hip = .032, Ads = .0035, Recoil = .013, Reload = 2.3, Zoom = 52, PSpread;
        public int Noise = 90;
        public bool Auto = true, Projectile, Guided;
        /// <summary>A shared ammo pool ("762": PKM, SVD, UP-7.62 …) or null; the armour-piercing share (İstiqlal .6); the sound family ("mg"); the scope ("pso").</summary>
        public string Pool, Sound, Scope; public double Ap;
        public double HipMul = 1, AdsMul = 1, RecoilMul = 1, HeatMul = 1;
        public bool Suppressed;

        public static GunDef Ak74m() => new GunDef();
        /// <summary>The old Hr base list's launchers (projectile: the game flies the rocket, Projectiles).</summary>
        public static GunDef Rpg() => new GunDef { Id = "rpg", Name = "RPG-7 qumbaraatan", MagSize = 1, ReserveMax = 4, Rate = 1, Dmg = 0, Auto = false, Hip = .012, Ads = .003, Recoil = .06, Reload = 2.8, Noise = 110, Zoom = 28, Projectile = true };
        public static GunDef Sam() => new GunDef { Id = "sam", Name = "PZRK «İqla»", MagSize = 1, ReserveMax = 2, Rate = 1, Dmg = 0, Auto = false, Hip = .02, Ads = .004, Recoil = .05, Reload = 3.4, Noise = 100, Zoom = 48, Projectile = true, Guided = true };
        public static GunDef Pistol() => new GunDef { Id = "pistol", Name = "Səsboğuculu tapança", MagSize = 12, ReserveMax = 84, Rate = .16, Dmg = 46, Auto = false,
                                                       Hip = .02, Ads = .006, Recoil = .022, Reload = 1.6, Noise = 9, Zoom = 60 };
    }

    /// <summary>A gun's rounds: its magazine and its reserve — the pool's when it has one (the old shared 7.62).</summary>
    public sealed class Ammo
    {
        public int Mag; int own; public Ammo Pool;
        public int Reserve { get => Pool != null ? Pool.Reserve : own; set { if (Pool != null) Pool.Reserve = value; else own = value; } }
    }

    /// <summary>One hitscan shot: the direction (old axes, unit) and the eye it starts from.</summary>
    public struct Shot { public double Ox, Oy, Oz, Dx, Dy, Dz; public GunDef Gun; }

    public sealed class Gunner
    {
        public GunDef[] Guns; public Ammo[] Ammo; public int Wi;
        /// <summary>A6 — the primary slot's guns (the AK and the picked / bought ones; slot 0 holds one of them, Pw), each with its rounds.</summary>
        public readonly System.Collections.Generic.List<(GunDef g, Ammo a)> Prim = new System.Collections.Generic.List<(GunDef, Ammo)>();
        public int Pw;
        /// <summary>The shared reserves by pool ("762").</summary>
        public readonly System.Collections.Generic.Dictionary<string, Ammo> Pools = new System.Collections.Generic.Dictionary<string, Ammo>();
        public const int PoolMax = 300;
        public double FireCd, ReloadT, ReloadDur, SwitchT, SpreadHeat, Kick, KickRoll, RecoilP;
        public int ReloadStage; public bool ReloadEmpty, FiredThisPress, FireLock;
        public int ShotN;
        /// <summary>Touch controls (phones): the old game halves the recoil kick there (x.touch).</summary>
        public bool Touch;
        public GunDef Gun => Guns[Wi];
        public Ammo Am => Ammo[Wi];

        /// <summary>Sounds / events the game plays: magOut, magIn, bolt, equip, click.</summary>
        public event Action<string> Sound;
        public event Action<Shot> Fired;

        public Gunner(params GunDef[] guns)
        {
            Guns = guns.Length > 0 ? guns : new[] { GunDef.Ak74m(), GunDef.Pistol() };
            Ammo = new Ammo[Guns.Length];
            for (int i = 0; i < Guns.Length; i++)
                Ammo[i] = Guns[i].Projectile ? new Ammo() : new Ammo { Mag = Guns[i].MagSize, Reserve = Guns[i].Id == "rifle" ? 150 : 60 };
            Prim.Add((Guns[0], Ammo[0]));
        }

        /// <summary>The pool's shared reserve (made on first use).</summary>
        public Ammo PoolOf(string pool) { if (!Pools.TryGetValue(pool, out var p)) Pools[pool] = p = new Ammo(); return p; }

        /// <summary>A gun for the primary slot (picked from a fallen enemy, bought): with a full magazine; its reserve is the pool's
        /// (plus res0 when it has its own). False when it is already carried.</summary>
        public bool AddPrimary(GunDef g, int res0 = 0)
        {
            foreach (var p in Prim) if (p.g.Id == g.Id && p.g.Name == g.Name) return false;
            var a = new Ammo { Mag = g.MagSize };
            if (g.Pool != null) a.Pool = PoolOf(g.Pool); else a.Reserve = res0;
            Prim.Add((g, a)); return true;
        }

        /// <summary>The old slot tap again: the next primary gun (0.45 s, as a switch).</summary>
        public bool CyclePrimary(PlayerMotor m)
        {
            if (Prim.Count < 2 || SwitchT > 0) return false;
            Pw = (Pw + 1) % Prim.Count; Guns[0] = Prim[Pw].g; Ammo[0] = Prim[Pw].a;
            if (Wi == 0) { SwitchT = .45; ReloadT = 0; if (m != null) m.AdsT *= .3; Sound?.Invoke("equip"); }
            return true;
        }

        /// <summary>The next usable slot after the current one (a launcher only with a rocket): the touch SİLAH button.</summary>
        public int NextSlot()
        {
            for (int k = 1; k <= Guns.Length; k++)
            {
                int t = (Wi + k) % Guns.Length;
                if (!Guns[t].Projectile || Ammo[t].Mag > 0 || Ammo[t].Reserve > 0) return t;
            }
            return Wi;
        }

        static double Lerp(double a, double b, double t) => a + (b - a) * t;
        static double Rt(IRandom r, double a, double b) => a + r.Next() * (b - a);

        public void StartReload(PlayerMotor m)
        {
            if (m.Holstered) return;
            var t = Am; var e = Gun;
            if (ReloadT > 0 || t.Mag >= e.MagSize || t.Reserve <= 0 || SwitchT > 0) return;
            ReloadEmpty = t.Mag == 0;
            ReloadDur = e.Reload * (ReloadEmpty && !e.Projectile ? 1.15 : 1);
            ReloadT = ReloadDur; ReloadStage = 0;
        }

        public void SetHolster(PlayerMotor m, bool on)
        {
            if (on == m.Holstered) return;
            if (on && ReloadT > 0) ReloadT = 0;
            m.Holstered = on;
            if (!on) SwitchT = .35;
            Sound?.Invoke("equip");
        }

        public void SwitchTo(PlayerMotor m, int t)
        {
            if (m.Holstered) { Wi = t; SetHolster(m, false); return; }
            if (t == Wi || SwitchT > 0 || t < 0 || t >= Guns.Length) return;
            if (Guns[t].Projectile && Ammo[t].Mag <= 0 && Ammo[t].Reserve <= 0) return;
            Wi = t; SwitchT = .45; ReloadT = 0; m.AdsT *= .3;
            Sound?.Invoke("equip");
        }

        /// <summary>The old updateWeapons (hitscan part), after the motor's update in the same frame.</summary>
        public void Update(double t, PlayerMotor m, bool fireHeld, IRandom rnd)
        {
            var e = Gun; var i = Am;
            FireCd -= t;
            SpreadHeat = Math.Max(0, SpreadHeat - t * 2.2);
            Kick = Lerp(Kick, 0, Math.Min(1, t * 14));
            RecoilP = Lerp(RecoilP, 0, Math.Min(1, t * 7));
            if (SwitchT > 0) SwitchT -= t;
            if (ReloadT > 0)
            {
                ReloadT -= t;
                double r = 1 - ReloadT / (ReloadDur > 0 ? ReloadDur : e.Reload); bool a = e.Projectile;
                if (ReloadStage == 0 && r > (a ? .12 : .2)) { ReloadStage = 1; Sound?.Invoke(a ? "equip" : "magOut"); }
                if (ReloadStage == 1 && r > (a || e.Id == "pistol" ? .62 : .6)) { ReloadStage = 2; Sound?.Invoke("magIn"); }
                if (ReloadStage == 2 && ReloadEmpty && !a && r > (e.Id == "pistol" ? .74 : .78)) { ReloadStage = 3; Sound?.Invoke("bolt"); }
                if (ReloadT <= 0) { int o = e.MagSize - i.Mag, l = Math.Min(o, i.Reserve); i.Mag += l; i.Reserve -= l; }
            }
            if (!fireHeld) FireLock = false;
            if (m.Holstered && fireHeld) { SetHolster(m, false); FiredThisPress = true; }
            bool blocked = ReloadT > 0 || SwitchT > 0 || m.Sprinting || m.Holstered || FireLock;
            if (fireHeld && !blocked && FireCd <= 0 && (e.Auto || !FiredThisPress))
            {
                if (i.Mag > 0) { Fire(m, rnd); FiredThisPress = true; }
                else if (!FiredThisPress) { Sound?.Invoke("click"); FiredThisPress = true; StartReload(m); }
            }
            if (!fireHeld) FiredThisPress = false;
            if (i.Mag == 0 && i.Reserve > 0 && ReloadT <= 0 && !fireHeld && SwitchT <= 0 && !m.Holstered) StartReload(m);
        }

        /// <summary>The old fire() for hitscan guns: spread cone around the view (ADS sight alignment not modelled: the
        /// shot leaves the view centre), heat, recoil into pitch / yaw, the random numbers in the old order (direction 2,
        /// kick roll 1, recoil 2, muzzle flash 1 + 1 for the rifle).</summary>
        public Shot Fire(PlayerMotor m, IRandom rnd)
        {
            var t = Gun; var e = Am;
            e.Mag--; FireCd = t.Rate;
            double i = Math.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz);
            double r = Lerp(t.Hip * t.HipMul, t.Ads * t.AdsMul, m.AdsT) + SpreadHeat * .02 * (1 - m.AdsT * .7) + (i > 1 ? .012 * (1 - m.AdsT * .6) : 0) + (m.OnGround ? 0 : .05);
            if (m.CrouchT > .5) r *= .75;
            if (m.ProneT > .5) r *= .55;
            // forward (old: (−sin yaw · cos pitch, sin pitch, −cos yaw · cos pitch))
            double cp = Math.Cos(m.Pitch), ax = -Math.Sin(m.Yaw) * cp, ay = Math.Sin(m.Pitch), az = -Math.Cos(m.Yaw) * cp;
            // l = a × up, c = l × a
            double lx = -az, ly = 0, lz = ax, ll = Math.Sqrt(lx * lx + lz * lz); if (ll > 0) { lx /= ll; lz /= ll; }
            double cx = ly * az - lz * ay, cy = lz * ax - lx * az, cz = lx * ay - ly * ax;
            double h = rnd.Next() * Math.PI * 2, d = Math.Sqrt(rnd.Next()) * r;
            ax += lx * Math.Cos(h) * d + cx * Math.Sin(h) * d; ay += ly * Math.Cos(h) * d + cy * Math.Sin(h) * d; az += lz * Math.Cos(h) * d + cz * Math.Sin(h) * d;
            double n = Math.Sqrt(ax * ax + ay * ay + az * az); ax /= n; ay /= n; az /= n;
            var shot = new Shot { Ox = m.HeadX, Oy = m.HeadY, Oz = m.HeadZ, Dx = ax, Dy = ay, Dz = az, Gun = t };
            if (t.Pellets > 0)
                for (int q = 1; q < t.Pellets; q++)
                {
                    double h2 = rnd.Next() * 6.283, d2 = Math.Sqrt(rnd.Next()) * t.PSpread;
                    double bx = ax + lx * Math.Cos(h2) * d2 + cx * Math.Sin(h2) * d2, by = ay + ly * Math.Cos(h2) * d2 + cy * Math.Sin(h2) * d2, bz = az + lz * Math.Cos(h2) * d2 + cz * Math.Sin(h2) * d2;
                    double bn = Math.Sqrt(bx * bx + by * by + bz * bz);
                    Fired?.Invoke(new Shot { Ox = m.HeadX, Oy = m.HeadY, Oz = m.HeadZ, Dx = bx / bn, Dy = by / bn, Dz = bz / bn, Gun = t });
                }
            Kick = 1; KickRoll = rnd.Next() - .5;
            SpreadHeat = Math.Min(1.5, SpreadHeat + .22 * t.HeatMul);
            double p = t.Recoil * t.RecoilMul * (1 - m.AdsT * .35) * (m.CrouchT > .5 ? .8 : 1) * (m.ProneT > .5 ? .6 : 1) * (Touch ? .5 : 1);
            m.Pitch += p * Rt(rnd, .7, 1.1); m.Yaw += p * Rt(rnd, -.35, .35); RecoilP += p;
            rnd.Next();                                   // muzzle flash rotation
            if (t.Id == "rifle") rnd.Next();             // rifle flash size
            rnd.Next(); rnd.Next(); rnd.Next();           // the casing's throw (x, y, z speeds)
            ShotN++;
            Fired?.Invoke(shot);
            return shot;
        }
    }
}
