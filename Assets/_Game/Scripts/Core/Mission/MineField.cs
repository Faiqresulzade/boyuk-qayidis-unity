// T6.2 — the old minefield stage (buildMinefield / updateMines / defuse), engine-free:
//   * the mines: `mines` of them (26 when the stage names none) in the stage's zone — every third one anywhere along the
//     lane's cross axis, the others spread about the exit's line (sum of three randoms − 1.5, × 26 m) — at least 3.2 m
//     from each other and 4 m from the exit; the random is mulberry32 seeded e·977 + map seed (e = the stage's index);
//   * seen: a mine within 2 m of the player (4.6 m crouching / prone, or the detector's range) is shown;
//   * fuse: an armed mine under a foot (< .7 m, on the ground) clicks and goes off .4 s later — R 3.6 m, 200 hurt to
//     soldiers, 95 to the player;
//   * defuse: [F] held 2.5 s within 1.7 m of a seen armed mine (+50 score).
// The stage is finished by reaching the exit (MissionRunner), not by this class.
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace BQ.Core.Mission
{
    public sealed class MineField
    {
        public sealed class Mine { public double X, Z; public bool Armed = true, Seen, Gone; public double Fuse = -1; }

        public const double SeenStand = 2, SeenLow = 4.6, StepRange = .7, FuseTime = .4, DefuseRange = 1.7, DefuseTime = 2.5, Spacing = 3.2, ExitClear = 4;
        public const double BlastRadius = 3.6, BlastHurt = 200, BlastHurtPlayer = 95;
        public const int DefuseScore = 50;

        public readonly List<Mine> Mines = new List<Mine>();
        public event Action<Mine> Revealed;       // first seen: the "Mina aşkarlandı" hint
        public event Action<Mine> Clicked;        // stepped on: the click
        public event Action<Mine> Exploded;       // the blast at the mine (X, Z)
        public event Action<Mine> Defused;        // +DefuseScore

        double holdT; Mine holdMine;
        /// <summary>The defuse hold's progress 0…1 (the HUD's ring), and the mine it works on.</summary>
        public double DefuseProgress => holdMine != null ? holdT / DefuseTime : 0;
        public Mine DefuseTarget => holdMine;

        /// <summary>The old fn(): mulberry32.</summary>
        public static Func<double> Mulberry(uint seed)
        {
            int t = unchecked((int)seed);
            return () =>
            {
                unchecked
                {
                    t += 1831565813;
                    int e = Imul(t ^ (int)((uint)t >> 15), 1 | t);
                    e = e + Imul(e ^ (int)((uint)e >> 7), 61 | e) ^ e;
                    return ((uint)(e ^ (int)((uint)e >> 14))) / 4294967296.0;
                }
            };
        }
        static int Imul(int a, int b) => unchecked(a * b);

        public MineField(JObject stage, int stageIndex, int mapSeed = 1)
        {
            var z = (JObject)stage["zone"]; double x0 = (double)z["x0"], x1 = (double)z["x1"], z0 = (double)z["z0"], z1 = (double)z["z1"];
            var ex = stage["exit"] as JObject; double? exX = (double?)ex?["x"], exZ = (double?)ex?["z"];
            int n = (int?)stage["mines"] ?? 26; bool axisX = (string)stage["axis"] == "x";
            var s = Mulberry(unchecked((uint)(stageIndex * 977 + (mapSeed == 0 ? 1 : mapSeed))));
            for (int g = 0, y = 0; g < n && y < n * 20; y++)
            {
                double b, v;
                if (axisX)
                {
                    double w = exZ ?? (z0 + z1) / 2;
                    v = g % 3 == 0 ? z0 + s() * (z1 - z0) : Math.Max(z0, Math.Min(z1, w + (s() + s() + s() - 1.5) * 26));
                    b = x0 + s() * (x1 - x0);
                }
                else
                {
                    double w = exX ?? (x0 + x1) / 2;
                    b = g % 3 == 0 ? x0 + s() * (x1 - x0) : Math.Max(x0, Math.Min(x1, w + (s() + s() + s() - 1.5) * 26));
                    v = z0 + s() * (z1 - z0);
                }
                bool near = false;
                foreach (var m in Mines) if (Hypot(m.X - b, m.Z - v) < Spacing) { near = true; break; }
                if (near || (exX != null && Hypot((double)exX - b, (double)exZ - v) < ExitClear)) continue;
                Mines.Add(new Mine { X = b, Z = v }); g++;
            }
        }

        static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);

        /// <summary>One frame: reveal, fuse, blast, defuse. <paramref name="detector"/> = the detector's range when one is in
        /// hand (0 = none). Returns the score the frame earned (a defuse).</summary>
        public int Update(double dt, double px, double pz, bool low, bool onGround, bool interactHeld, double detector = 0)
        {
            foreach (var m in Mines)
            {
                if (m.Gone) continue;
                double d = Hypot(px - m.X, pz - m.Z);
                if (m.Armed && !m.Seen && d < (detector > 0 ? detector : low ? SeenLow : SeenStand)) { m.Seen = true; Revealed?.Invoke(m); }
                if (m.Armed && m.Fuse < 0 && d < StepRange && onGround) { m.Fuse = FuseTime; Clicked?.Invoke(m); }
                if (m.Fuse >= 0)
                {
                    m.Fuse -= dt;
                    if (m.Fuse <= 0) { m.Armed = false; m.Fuse = -1; m.Seen = false; m.Gone = true; Exploded?.Invoke(m); }
                }
            }
            // defuse: the nearest seen armed mine within reach
            Mine best = null; double bd = DefuseRange;
            foreach (var m in Mines) { if (!m.Armed || !m.Seen || m.Gone) continue; double d = Hypot(px - m.X, pz - m.Z); if (d < bd) { bd = d; best = m; } }
            if (best != null && interactHeld)
            {
                if (holdMine != best) { holdMine = best; holdT = 0; }
                holdT += dt;
                if (holdT >= DefuseTime) { best.Armed = false; best.Seen = true; holdT = 0; holdMine = null; Defused?.Invoke(best); return DefuseScore; }
            }
            else { holdMine = best != null && interactHeld ? best : null; if (!interactHeld) holdT = 0; }
            return 0;
        }

        public int Armed { get { int n = 0; foreach (var m in Mines) if (m.Armed && !m.Gone) n++; return n; } }
    }
}
