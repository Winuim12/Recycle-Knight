using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RecycleKnight.BuildTools
{
    /// <summary>
    /// Builds a release (non-development) Windows 64-bit player from the enabled
    /// scenes in Build Settings. Run headless by build.bat at the project root:
    ///   Unity.exe -batchmode -quit -projectPath &lt;project&gt; -buildTarget Win64
    ///     -executeMethod RecycleKnight.BuildTools.WindowsReleaseBuilder.Build
    ///     [-buildOutput "D:\path\RecycleKnight.exe"]
    /// </summary>
    public static class WindowsReleaseBuilder
    {
        const string DefaultOutput = "Builds/Windows/RecycleKnight.exe";
        // Application icon (exe, taskbar and window). Replace this PNG to change the icon.
        const string IconPath = "Assets/Game/Content/UI/AppIcon/app-icon.png";

        public static void Build()
        {
            string output = ReadArg("-buildOutput") ?? DefaultOutput;
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[Build] No enabled scenes in Build Settings.");
                EditorApplication.Exit(2);
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            ApplyIcon();

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.CompressWithLz4HC
            };

            Debug.Log($"[Build] Building {scenes.Length} scenes to {output}");
            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            Debug.Log($"[Build] Result: {summary.result} | {summary.totalSize / 1e6:F1} MB | " +
                      $"{summary.totalErrors} errors | {summary.totalWarnings} warnings | " +
                      $"{summary.totalTime.TotalMinutes:F1} min | {summary.outputPath}");

            EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static void ApplyIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) { Debug.LogWarning("[Build] App icon not found at " + IconPath + "; keeping the current icon."); return; }
            // The "Unknown" target is Unity's Default Icon, used by every platform without its own override.
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("[Build] App icon: " + IconPath);
        }

        static string ReadArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
