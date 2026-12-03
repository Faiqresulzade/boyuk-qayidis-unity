// Fake platform for the Editor and tests (T2.7): no SDKs. Ads "play" for 1 s and succeed unless told otherwise;
// analytics and the rest are recorded in memory so tests can check exactly what the game sent.
using System;
using System.Collections.Generic;
using System.Linq;

namespace BQ.Kit.Platform
{
    public sealed class FakePlatform :
        IAds, IConsent, IAnalytics, ICrash, IPush, ILocalNotif, IReferrer, IShare, ILeaderboards, IMigration
    {
        // ---- knobs for tests
        public bool AdsReady = true;
        public bool AdsSucceed = true;
        public float AdSeconds = 1f;
        public string ReferrerValue = "";
        public Dictionary<string, string> OldSave;          // simulate an old WebView profile to migrate
        /// <summary>Runs `act` after `seconds` (the game passes a coroutine/timer runner; tests call it at once).</summary>
        public Action<float, Action> Delay = (s, act) => act();

        // ---- what the game did
        public readonly List<(string name, Dictionary<string, object> p)> Events = new List<(string, Dictionary<string, object>)>();
        public readonly Dictionary<string, string> UserProps = new Dictionary<string, string>();
        public readonly List<string> AdsShown = new List<string>();
        public readonly HashSet<string> Topics = new HashSet<string>();
        public readonly Dictionary<string, (string title, string body, DateTime at)> Scheduled = new Dictionary<string, (string, string, DateTime)>();
        public readonly List<string> Shared = new List<string>();
        public readonly Dictionary<string, long> Scores = new Dictionary<string, long>();
        public readonly List<string> CrashLog = new List<string>();
        public bool MigrationDone;

        public static PlatformServices Services(FakePlatform f) => new PlatformServices
        {
            Ads = f, Consent = f, Analytics = f, Crash = f, Push = f, LocalNotif = f, Referrer = f, Share = f, Leaderboards = f, Migration = f,
        };

        // IAds
        public bool IsReady(string kind) => AdsReady;
        public event Action<bool> ReadyChanged;
        public void ShowRewarded(string kind, Action<bool> done)
        {
            AdsShown.Add(kind);
            Delay(AdSeconds, () => done?.Invoke(AdsReady && AdsSucceed));
        }
        public void SetReady(bool r) { AdsReady = r; ReadyChanged?.Invoke(r); }

        // IConsent
        public bool CanRequestAds => true;
        public bool PrivacyOptionsRequired => true;
        public void Gather(Action done) => done?.Invoke();
        public void ShowPrivacyOptions(Action done) => done?.Invoke();

        // IAnalytics
        public void Event(string name, IReadOnlyDictionary<string, object> parameters = null) =>
            Events.Add((name, parameters?.ToDictionary(k => k.Key, k => k.Value) ?? new Dictionary<string, object>()));
        public void UserProperty(string name, string value) => UserProps[name] = value;

        // ICrash
        public void Log(string message) => CrashLog.Add(message);
        public void Exception(Exception e) => CrashLog.Add("EXC " + e.GetType().Name + ": " + e.Message);
        public void Key(string key, string value) => CrashLog.Add("KEY " + key + "=" + value);

        // IPush / ILocalNotif
        public void Subscribe(string topic) => Topics.Add(topic);
        public void Unsubscribe(string topic) => Topics.Remove(topic);
        public void RequestPermission(Action<bool> done) => done?.Invoke(true);
        public void Schedule(string id, string title, string body, DateTime atLocal) => Scheduled[id] = (title, body, atLocal);
        public void Cancel(string id) => Scheduled.Remove(id);

        // IReferrer / IShare / ILeaderboards
        public void Get(Action<string> referrer) => referrer?.Invoke(ReferrerValue);
        public void Text(string text) => Shared.Add("text:" + text);
        public void Image(byte[] png, string text) => Shared.Add($"image:{png?.Length ?? 0}:{text}");
        public void SignIn(Action<bool> done) => done?.Invoke(true);
        public void Submit(string leaderboardId, long score) => Scores[leaderboardId] = Math.Max(score, Scores.TryGetValue(leaderboardId, out var s) ? s : 0);
        public void Show(string leaderboardId = null) { }

        // IMigration
        public bool TryReadOld(out IReadOnlyDictionary<string, string> keys, out string source)
        {
            keys = MigrationDone ? null : OldSave; source = keys != null ? "fake" : null;
            return keys != null;
        }
        public void MarkDone() => MigrationDone = true;
    }
}
