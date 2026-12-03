// Platform layer (ARXITEKTURA §14, Q8): everything Android-specific sits behind these interfaces. Game code only sees
// the interfaces; Android implementations come in Faz 12, the Editor/test fakes are below (FakePlatform).
// Names of analytics events/params must stay those of the old game (data/export/analytics, L3).
using System;
using System.Collections.Generic;

namespace BQ.Kit.Platform
{
    /// <summary>Rewarded ads. `kind` = the old ad kinds: revive, double, supply, drone, heli, tank, btr, uav, squad, coins,
    /// crate, brrev, endless. Per-mission limits are game rules (GameTables.adLimits), not the SDK's.</summary>
    public interface IAds
    {
        bool IsReady(string kind);
        /// <summary>Shows a rewarded ad; callback(true) only when the reward was earned.</summary>
        void ShowRewarded(string kind, Action<bool> done);
        event Action<bool> ReadyChanged;
    }

    public interface IConsent
    {
        bool CanRequestAds { get; }
        /// <summary>UMP consent flow at start (gathers consent if required).</summary>
        void Gather(Action done);
        /// <summary>Settings button "Reklam razılığı" (privacy options form).</summary>
        void ShowPrivacyOptions(Action done);
        bool PrivacyOptionsRequired { get; }
    }

    public interface IAnalytics
    {
        void Event(string name, IReadOnlyDictionary<string, object> parameters = null);
        void UserProperty(string name, string value);
    }

    public interface ICrash
    {
        void Log(string message);
        void Exception(Exception e);
        void Key(string key, string value);
    }

    /// <summary>FCM: topics `all`, `lang_az` / `lang_en`; permission asked after the first win (old rule).</summary>
    public interface IPush
    {
        void Subscribe(string topic);
        void Unsubscribe(string topic);
        void RequestPermission(Action<bool> done);
    }

    /// <summary>Local notifications: crate ready, streak, daily mission, come back (max one per day).</summary>
    public interface ILocalNotif
    {
        void Schedule(string id, string title, string body, DateTime atLocal);
        void Cancel(string id);
    }

    /// <summary>Install Referrer (invite links: old `ref:` bridge message).</summary>
    public interface IReferrer
    {
        void Get(Action<string> referrer);
    }

    public interface IShare
    {
        void Text(string text);
        /// <summary>PNG bytes + text (old "Son vuruş" frame share).</summary>
        void Image(byte[] png, string text);
    }

    /// <summary>Google Play Games: 5 leaderboards (ids from the old res/values/games.xml).</summary>
    public interface ILeaderboards
    {
        void SignIn(Action<bool> done);
        void Submit(string leaderboardId, long score);
        void Show(string leaderboardId = null);
    }

    /// <summary>Progress migration from the old WebView game (Q5, ARXITEKTURA §12): bq_migrate.json written by the
    /// export update (T1.10), or the WebView's localStorage LevelDB as a fallback. Returns the old bq_* keys.</summary>
    public interface IMigration
    {
        bool TryReadOld(out IReadOnlyDictionary<string, string> keys, out string source);
        void MarkDone();
    }

    /// <summary>The set the game is started with.</summary>
    public sealed class PlatformServices
    {
        public IAds Ads; public IConsent Consent; public IAnalytics Analytics; public ICrash Crash; public IPush Push;
        public ILocalNotif LocalNotif; public IReferrer Referrer; public IShare Share; public ILeaderboards Leaderboards;
        public IMigration Migration;

        public static PlatformServices Current { get; private set; }
        public static void Install(PlatformServices s) => Current = s ?? throw new ArgumentNullException(nameof(s));
    }
}
