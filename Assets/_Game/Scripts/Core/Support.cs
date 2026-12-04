// Kill streaks, air strike, kill cam, revives, rewarded-ad limits, gift codes, invite-a-friend — rules of the old game
// (data/export/formulas/streaks.js, revive.js, ads.js, referral.js; 2.9.x). Pure state machines: the game layer plays the
// sounds, radio lines, UI and explosions; these decide WHAT happens and WHEN.
using System;
using System.Collections.Generic;
using System.Text;

namespace BQ.Core
{
    // ------------------------------------------------------------------ kill streaks (__ksKill / __ksReset / __ksOff)
    public enum StreakReward { None, Uav, AirStrike, Artillery }

    public sealed class KillStreak
    {
        public const int UavAt = 5, AirAt = 10, ArtyAt = 15;
        public const float UavSeconds = 20f;
        public const float UavRange = 250f;          // enemies marked within this distance

        public int Count { get; private set; }
        public int Best { get; private set; }
        public float UavLeft { get; private set; }
        int _deaths;

        /// <summary>__ksOff: streaks are off on vehicle maps (heli/tank/uav/jet) and while driving/flying any vehicle.</summary>
        public static bool Off(bool mapHeli, bool mapTank, bool mapUav, bool mapJet, bool inVehicle) =>
            mapHeli || mapTank || mapUav || mapJet || inVehicle;

        /// <summary>__ksReset (mission start)</summary>
        public void Reset(int deaths) { Count = 0; Best = 0; UavLeft = 0; _deaths = deaths; }

        /// <summary>__ksKill: a player kill. `deaths` = stats.deaths (a death since the last kill restarts the count).</summary>
        public StreakReward OnKill(int deaths, bool off)
        {
            if (deaths != _deaths) { Count = 0; _deaths = deaths; }
            if (off) return StreakReward.None;
            Count++;
            Best = Math.Max(Best, Count);
            if (Count == UavAt) { UavLeft = UavSeconds; return StreakReward.Uav; }
            if (Count == AirAt) return StreakReward.AirStrike;
            if (Count == ArtyAt) return StreakReward.Artillery;
            return StreakReward.None;
        }

        /// <summary>__ksUav countdown: only while playing and streaks are on.</summary>
        public void Tick(float dt, bool playing, bool off)
        {
            if (UavLeft <= 0) return;
            if (playing) UavLeft = Math.Max(0, UavLeft - dt);
        }
    }

    // ------------------------------------------------------------------ air strike (__ksAir / __ksAirTick)
    public enum AirStrikeAim { Ok, NoTarget, TooClose, AlreadyInbound, NoneLeft }

    public sealed class AirStrike
    {
        public const float MinDistance = 25f, MaxDistance = 300f, Step = 2f, FirstStep = 4f;
        public const float Delay = 3f, WhistleAt = 1.2f, BombInterval = 0.16f, Spacing = 7.5f, Jitter = 3f;
        public const int Bombs = 5;
        public const float Radius = 10f, Damage = 420f, PlayerDamage = 150f, VehicleDamage = 3000f;

        public float X, Z, Ux, Uz, Distance;
        float _t = Delay, _next;
        int _left = Bombs;
        public bool Whistled { get; private set; }
        public bool Done => _left <= 0;

        /// <summary>Ray from the camera along its forward vector in 2 m steps (from 4 m) until it is under the ground.</summary>
        public static AirStrikeAim Aim(double cx, double cy, double cz, double dx, double dy, double dz, Func<double, double, double> ground,
            bool alreadyInbound, int strikesLeft, out AirStrike strike)
        {
            strike = null;
            if (alreadyInbound) return AirStrikeAim.AlreadyInbound;
            if (strikesLeft <= 0) return AirStrikeAim.NoneLeft;
            for (double d = FirstStep; d < MaxDistance; d += Step)
            {
                double px = cx + dx * d, py = cy + dy * d, pz = cz + dz * d;
                if (ground(px, pz) >= py)
                {
                    if (d < MinDistance) return AirStrikeAim.TooClose;
                    double L = Math.Sqrt(dx * dx + dz * dz); if (L == 0) L = 1;
                    strike = new AirStrike { X = (float)px, Z = (float)pz, Ux = (float)(dx / L), Uz = (float)(dz / L), Distance = (float)d };
                    return AirStrikeAim.Ok;
                }
            }
            return AirStrikeAim.NoTarget;
        }

        /// <summary>Advance; returns the bombs dropped this tick as (x, z) BEFORE random jitter (the caller adds ±Jitter/2).
        /// whistle = true on the tick the incoming whistle should play.</summary>
        public List<(float x, float z)> Tick(float dt, out bool whistle)
        {
            var drops = new List<(float, float)>();
            whistle = false;
            if (Done) return drops;
            _t -= dt;
            if (_t <= WhistleAt && !Whistled) { Whistled = true; whistle = true; }
            if (_t > 0) return drops;
            _next -= dt;
            if (_next > 0) return drops;
            int i = Bombs - _left;
            float o = (i - 2) * Spacing;
            drops.Add((X + Ux * o, Z + Uz * o));
            _left--; _next = BombInterval;
            return drops;
        }
    }

    // ------------------------------------------------------------------ kill cam (__kcMaybe)
    public static class KillCam
    {
        /// <summary>The "final kill" camera: single player, streaks on, on the LAST stage, when this kill leaves no enemy of the
        /// stage's group alive and no stage target left.</summary>
        public static bool ShouldPlay(bool coop, bool streaksOff, int stageIdx, int stageCount, bool stageHasGroup,
            int groupAliveAfterKill, int targetsLeft, bool force = false)
        {
            if (coop || streaksOff) return false;
            if (force) return true;
            return stageIdx >= stageCount - 1 && stageHasGroup && groupAliveAfterKill == 0 && targetsLeft == 0;
        }
    }

    // ------------------------------------------------------------------ revives
    public static class Revive
    {
        public const int FreePerMission = 3;          // __frLeft: free revives (no ad) per mission
        public const float SquadBleedOut = 60f;       // __RVT: a downed squad mate dies after this
        public const float SquadHold = 3f;            // __RVH: hold REVIVE this long
        public const float SquadReach = 3.5f;         // __bqxDown: nearest downed mate within 3.5 m
        public const float CrawlMin = 5f, CrawlMax = 8f, CrawlSpeed = 0.32f, CrawlStopAt = 3f;
        public const float FirstCall = 9f, CallEvery = 12f, CallIfFartherThan = 12f;
        public const int RevivedHp = 50, ReviveScore = 200;

        public static int FreeLeft(int usedThisMission) => Math.Max(0, FreePerMission - usedThisMission);

        /// <summary>Seconds left for a downed mate (radio "... N saniyə"): max(0, RVT − deathT | 0).</summary>
        public static int BleedSecondsLeft(float deathT) => Math.Max(0, (int)(SquadBleedOut - deathT));
    }

    // ------------------------------------------------------------------ rewarded ads (sS, J2, tx, M3)
    public static class AdRules
    {
        public const int PressTimeoutMs = 120_000;

        /// <summary>sS: uses left this mission. limits = GameTables.adLimits (IH).</summary>
        public static int Left(IReadOnlyDictionary<string, int> limits, string kind, int usedThisMission) =>
            Math.Max(0, (limits.TryGetValue(kind, out var l) ? l : 0) - usedThisMission);

        /// <summary>J2: show the offer button (native ads available and uses left).</summary>
        public static bool Offer(bool native, int left) => native && left > 0;

        /// <summary>tx: the button can be pressed (an ad is loaded and none is pending).</summary>
        public static bool CanPress(bool native, bool ready, bool pending) => native && ready && !pending;
    }

    // ------------------------------------------------------------------ gift codes (__gcRedeem) and invites (__REF)
    public static class Gifts
    {
        public const int MinLen = 3, MaxLen = 16, MaxCoins = 5000;

        /// <summary>Upper-case, A–Z and 0–9 only, at most 16; null if shorter than 3.</summary>
        public static string Normalize(string raw)
        {
            var sb = new StringBuilder();
            foreach (char c0 in (raw ?? "").ToUpperInvariant())
                if ((c0 >= 'A' && c0 <= 'Z') || (c0 >= '0' && c0 <= '9')) { sb.Append(c0); if (sb.Length == MaxLen) break; }
            return sb.Length < MinLen ? null : sb.ToString();
        }

        /// <summary>Coins granted: the server value rounded (JS Math.round) and capped at 5000.</summary>
        public static int Coins(double serverValue) => Math.Min(MaxCoins, Js.RoundInt(serverValue));
    }

    public static class Invite
    {
        public const int CoinsPerFriend = 1500, MaxFriends = 10;
        public const long CheckEveryMs = 3 * 3600 * 1000L;
        public const string StoreUrl = "https://play.google.com/store/apps/details?id=com.faig.boyukqayidis&referrer=bq_";

        public static string Link(string uid) => StoreUrl + uid;

        static readonly System.Text.RegularExpressions.Regex RefRx = new System.Text.RegularExpressions.Regex("bq_([A-Za-z0-9]{6,40})");

        /// <summary>window.__bqRefIn: first match of /bq_([A-Za-z0-9]{6,40})/ in the install referrer -> inviter uid, else null.
        /// Only taken when no inviter is stored yet and nothing was sent (caller checks bq_ref).</summary>
        public static string InviterFromReferrer(string referrer)
        {
            var m = RefRx.Match(referrer ?? "");
            return m.Success ? m.Groups[1].Value : null;
        }
    }
}
