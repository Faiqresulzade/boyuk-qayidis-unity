// CI (GitHub Actions, Unity batchmode) entry points:
//   unity-editor -batchmode -nographics -projectPath . -executeMethod BQ.EditorBootstrap.CiEntry.<Method>
// InstallPackages must run WITHOUT -quit (it exits itself when the request finishes).
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace BQ.EditorBootstrap
{
    public static class CiEntry
    {
        static AddAndRemoveRequest _req;

        public static void InstallPackages()
        {
            var missing = PackageBootstrap.Missing();
            if (missing.Length == 0) { Debug.Log("[BQ-CI] Paketlər artıq var."); EditorApplication.Exit(0); return; }
            Debug.Log("[BQ-CI] Əlavə olunur: " + string.Join(", ", missing));
            _req = Client.AddAndRemove(missing, null);
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (!_req.IsCompleted) return;
            EditorApplication.update -= Poll;
            if (_req.Status == StatusCode.Success)
            {
                Debug.Log("[BQ-CI] OK: " + string.Join(", ", _req.Result.Select(p => p.name + "@" + p.version)));
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError("[BQ-CI] Paket xətası: " + _req.Error?.message);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Android APK. BQ_BACKEND=mono: quick test build (Mono, ARMv7); il2cpp: release-like (ARMv7 + ARM64).
        /// Project settings are put back to IL2CPP / ARMv7+ARM64 afterwards so the committed configuration stays release.</summary>
        public static void BuildAndroid()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) { Debug.LogError("[BQ-CI] Build Settings-də səhnə yoxdur (əvvəlcə ProjectSetup)."); EditorApplication.Exit(1); return; }
            Directory.CreateDirectory("Build/Android");
            EditorUserBuildSettings.buildAppBundle = false;
            bool mono = (Environment.GetEnvironmentVariable("BQ_BACKEND") ?? "mono") != "il2cpp";
            var nbt = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(nbt, mono ? ScriptingImplementation.Mono2x : ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = mono ? AndroidArchitecture.ARMv7 : AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            string apk = $"Build/Android/BoyukQayidis-{(mono ? "mono-armv7" : "il2cpp")}.apk";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = apk, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"[BQ-CI] Build: {s.result}, {s.totalSize / (1024 * 1024)} MB, {s.totalTime}, xəta: {s.totalErrors}");
            PlayerSettings.SetScriptingBackend(nbt, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
