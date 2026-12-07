// K5 — the player's settings (PlayerPrefs): the camera (third / first person), the look sensitivity and the aiming sensitivity,
// the inverted Y, the master volume, the quality level, the FPS counter. Read by PlayerController / Hud at their start and
// applied at once by SettingsPanel; the camera key is the one PlayerController already used (F5 / the screen button).
using UnityEngine;

namespace BQ.Gameplay
{
    public static class GameSettings
    {
        public const string KSens = "bq.sens", KSensAds = "bq.sensAds", KInvert = "bq.invertY", KVolume = "bq.volume", KQuality = "bq.quality", KFps = "bq.showFps",
                            KAuto = "bq.autoFire", KGyro = "bq.gyro", KSensGyro = "bq.sensGyro";

        public static bool ThirdPerson { get => PlayerPrefs.GetInt(PlayerController.ViewPref, 1) == 1; set => PlayerPrefs.SetInt(PlayerController.ViewPref, value ? 1 : 0); }
        public static float Sens { get => PlayerPrefs.GetFloat(KSens, 1f); set => PlayerPrefs.SetFloat(KSens, Mathf.Clamp(value, .2f, 2.5f)); }
        public static float SensAds { get => PlayerPrefs.GetFloat(KSensAds, .55f); set => PlayerPrefs.SetFloat(KSensAds, Mathf.Clamp(value, .2f, 1.5f)); }
        public static bool InvertY { get => PlayerPrefs.GetInt(KInvert, 0) == 1; set => PlayerPrefs.SetInt(KInvert, value ? 1 : 0); }
        public static float Volume { get => PlayerPrefs.GetFloat(KVolume, 1f); set => PlayerPrefs.SetFloat(KVolume, Mathf.Clamp01(value)); }
        public static bool ShowFps { get => PlayerPrefs.GetInt(KFps, 0) == 1; set => PlayerPrefs.SetInt(KFps, value ? 1 : 0); }
        /// <summary>Touch: fire by itself while the crosshair is on an enemy (the old settings.autoFire, on by default since v4).</summary>
        public static bool AutoFire { get => PlayerPrefs.GetInt(KAuto, 1) == 1; set => PlayerPrefs.SetInt(KAuto, value ? 1 : 0); }
        /// <summary>Touch: the gyroscope turns the view — 0 off, 1 while aiming ("Nişanda"), 2 always (the old settings.gyro).</summary>
        public static int Gyro { get => PlayerPrefs.GetInt(KGyro, 0); set => PlayerPrefs.SetInt(KGyro, (value % 3 + 3) % 3); }
        public static float SensGyro { get => PlayerPrefs.GetFloat(KSensGyro, 1.2f); set => PlayerPrefs.SetFloat(KSensGyro, Mathf.Clamp(value, .3f, 3f)); }
        public static readonly string[] GyroNames = { "Bağlı", "Nişanda", "Həmişə" };

        /// <summary>The URP quality level index (QualitySettings); −1 = the project's current one.</summary>
        public static int Quality { get => PlayerPrefs.GetInt(KQuality, -1); set => PlayerPrefs.SetInt(KQuality, value); }

        /// <summary>Pushes the settings that live outside the player: the master volume and the quality level.</summary>
        public static void Apply()
        {
            AudioListener.volume = Volume;
            int q = Quality; if (q >= 0 && q < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != q) QualitySettings.SetQualityLevel(q, true);
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
