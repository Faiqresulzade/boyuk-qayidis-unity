// House walls of the old game (data/export/maps/*/world.json "walls"): a wall is the rectangle [0,L]×[Y,top] in
// (u along the wall from its start, y up); "ha" holds every door/window opening [u0,u1,y0,y1]. Solid parts are
// what remains — used by the map importer (blockout walls, Faz 2) and the modular house builder (Faz 3).
using System;
using System.Collections.Generic;
using System.Linq;

namespace BQ.Core
{
    public static class WallOpenings
    {
        /// <summary>[0,L]×[Y,top] minus the openings, as non-overlapping rectangles [u0,u1,y0,y1] (column sweep).
        /// Openings are clamped to the wall; overlapping openings are merged naturally.</summary>
        public static List<double[]> SolidRects(double L, double Y, double top, IList<double[]> holes)
        {
            var us = new SortedSet<double> { 0, L };
            foreach (var h in holes) { us.Add(Clamp(h[0], 0, L)); us.Add(Clamp(h[1], 0, L)); }
            var cols = us.ToList();
            var outR = new List<double[]>();
            for (int i = 0; i < cols.Count - 1; i++)
            {
                double a = cols[i], b = cols[i + 1];
                if (b - a < 1e-4) continue;
                var cut = holes.Where(h => h[0] < b - 1e-6 && h[1] > a + 1e-6)
                    .Select(h => new[] { Math.Max(Y, h[2]), Math.Min(top, h[3]) })
                    .Where(c => c[1] > c[0]).OrderBy(c => c[0]).ToList();
                double y = Y;
                foreach (var c in cut)
                {
                    if (c[0] - y > 1e-3) outR.Add(new[] { a, b, y, c[0] });
                    y = Math.Max(y, c[1]);
                }
                if (top - y > 1e-3) outR.Add(new[] { a, b, y, top });
            }
            return outR;
        }

        /// <summary>Area of the openings inside the wall (union, for checks).</summary>
        public static double OpenArea(double L, double Y, double top, IList<double[]> holes)
        {
            double solid = SolidRects(L, Y, top, holes).Sum(r => (r[1] - r[0]) * (r[3] - r[2]));
            return L * (top - Y) - solid;
        }

        static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;
    }
}
