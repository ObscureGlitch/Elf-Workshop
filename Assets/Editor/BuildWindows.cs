using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ElfWorkshop.EditorTools
{
    // Windows desktop builds (Steam target). Menu: Build > Windows Release / Windows Development.
    // Also callable headless: -executeMethod ElfWorkshop.EditorTools.BuildWindows.Release
    public static class BuildWindows
    {
        const string ReleaseDir = "Builds/Windows/ElfWorkshop.exe";
        const string DevDir = "Builds/Windows-Dev/ElfWorkshop.exe";

        [MenuItem("Build/Windows Release")]
        public static void Release() => Build(ReleaseDir, BuildOptions.None);

        [MenuItem("Build/Windows Development")]
        public static void Development() => Build(DevDir, BuildOptions.Development | BuildOptions.AllowDebugging);

        // Desktop player settings: one place so they stay reviewable in a PR.
        [MenuItem("Build/Apply Windows Player Settings")]
        public static void ApplySettings()
        {
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;              // keep networking alive when alt-tabbed
            PlayerSettings.visibleInBackground = true;
            // shortcut: Mono until the "Windows Build Support (IL2CPP)" module is installed; switch to IL2CPP for release builds then.
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            // Standalone already defaults to the "PC" quality tier (QualitySettings.asset).
        }

        static void Build(string path, BuildOptions options)
        {
            ApplySettings();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = options,
            });
            var s = report.summary;
            Debug.Log($"Windows build {s.result}: {path}  {s.totalSize / 1048576f:F1} MB  {s.totalTime}  errors={s.totalErrors}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
