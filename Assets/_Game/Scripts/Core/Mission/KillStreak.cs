// The kill streaks (old 2.9.4 __ksKill): enemies taken out since the player's last death in this mission. 5 → the drone recon (every
// enemy within 250 m marked for 20 s), 10 → an air strike, 15 → an artillery strike. The streak chip shows the count and the next.
namespace BQ.Core.Mission
{
    public sealed class KillStreak
    {
        public int N, Best; int deaths; public double UavT;
        public const double UavFor = 20, UavRange = 250;

        /// <summary>A kill; deathsNow is the player's deaths so far (a death in between restarts the count). The reward or null.</summary>
        public string OnKill(int deathsNow)
        {
            if (deathsNow != deaths) { N = 0; deaths = deathsNow; }
            N++; if (N > Best) Best = N;
            if (N == 5) { UavT = UavFor; return "uav"; }
            if (N == 10) return "air";
            if (N == 15) return "arty";
            return null;
        }

        public void Update(double t) { if (UavT > 0) UavT -= t; }

        /// <summary>The next reward's count and name (PUA / HAVA / ART), or null after 15.</summary>
        public (int at, string name)? Next => N < 5 ? (5, "PUA") : N < 10 ? (10, "HAVA") : N < 15 ? (15, "ART") : ((int, string)?)null;

        public int CurrentFor(int deathsNow) => deathsNow != deaths ? 0 : N;
    }
}
