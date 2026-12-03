// Packages added by NAME (Unity picks the version recommended for this editor) — so a wrong version number can never
// block the project from opening. This assembly references nothing, so it compiles even while other assemblies wait
// for these packages. Editor: runs once on load. CI: CiEntry.InstallPackages.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace BQ.EditorBootstrap
{
    [InitializeOnLoad]
    public static class PackageBootstrap
    {
        public static readonly string[] Required =
        {
            "com.unity.render-pipelines.universal",
            "com.unity.inputsystem",
            "com.unity.ai.navigation",
            "com.unity.nuget.newtonsoft-json",
            "com.unity.test-framework",
            "com.unity.cloud.gltfast",          // Poly Haven models (.gltf)
        };

        static AddAndRemoveRequest _request;

        static PackageBootstrap()
        {
            if (Application.isBatchMode) return;            // CI calls CiEntry.InstallPackages
            EditorApplication.delayCall += () => InstallMissing();
        }

        public static string[] Missing()
        {
            var manifest = File.ReadAllText(Path.Combine("Packages", "manifest.json"));
            return Required.Where(p => !manifest.Contains("\"" + p + "\"")).ToArray();
        }

        [MenuItem("Böyük Qayıdış/0. Paketləri yoxla və quraşdır")]
        public static void InstallMissing()
        {
            var missing = Missing();
            if (missing.Length == 0) { Debug.Log("[BQ] Bütün paketlər yerindədir."); return; }
            Debug.Log("[BQ] Paketlər əlavə olunur: " + string.Join(", ", missing));
            _request = Client.AddAndRemove(missing, null);
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (!_request.IsCompleted) return;
            EditorApplication.update -= Poll;
            if (_request.Status == StatusCode.Success)
                Debug.Log("[BQ] Paketlər: " + string.Join(", ", _request.Result.Select(p => p.name + "@" + p.version)));
            else
                Debug.LogError("[BQ] Paket xətası: " + _request.Error?.message);
        }
    }
}
