#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KirazBahcesi.Editor
{
    /// <summary>
    /// GitHub Actions (GameCI) veya komut satırı (Unity -batchmode) üzerinden
    /// tek komutla tüm sahneleri kurup Android APK/AAB ve Windows EXE derleyen CLI aracı.
    /// </summary>
    public static class KirazBahcesiBuildCLI
    {
        public static void BuildAndroidAPK()
        {
            PrepareProjectForBuild();
            PlayerSettings.companyName = "KirazBahcesi";
            PlayerSettings.productName = "Kiraz Bahçesi";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.kirazbahcesi.matematik");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;

            string outDir = Path.Combine("Builds", "Android");
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "KirazBahcesi.apk");

            RunBuild(BuildTarget.Android, outPath);
        }

        public static void BuildAndroidAAB()
        {
            PrepareProjectForBuild();
            PlayerSettings.companyName = "KirazBahcesi";
            PlayerSettings.productName = "Kiraz Bahçesi";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.kirazbahcesi.matematik");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = true;

            string outDir = Path.Combine("Builds", "Android");
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "KirazBahcesi.aab");

            RunBuild(BuildTarget.Android, outPath);
        }

        public static void BuildWindows64()
        {
            PrepareProjectForBuild();
            PlayerSettings.companyName = "KirazBahcesi";
            PlayerSettings.productName = "Kiraz Bahçesi";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;

            string outDir = Path.Combine("Builds", "Windows");
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, "KirazBahcesi.exe");

            RunBuild(BuildTarget.StandaloneWindows64, outPath);
        }

        private static void PrepareProjectForBuild()
        {
            KirazBahcesiSetupEditor.SetupEntireProject();
        }

        private static void RunBuild(BuildTarget target, string locationPathName)
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = locationPathName,
                target = target,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[KirazBahcesiBuildCLI] Build failed for {target}: {report.summary.result}");
            }

            Debug.Log($"[KirazBahcesiBuildCLI] Build succeeded: {locationPathName} ({report.summary.totalSize} bytes)");
        }
    }
}
#endif
