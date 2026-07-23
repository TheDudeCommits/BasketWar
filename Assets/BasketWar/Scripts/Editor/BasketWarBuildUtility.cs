using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BasketWar.Editor
{
    public static class BasketWarBuildUtility
    {
        private const string BuildPathEnvironmentVariable = "BASKETWAR_MAC_BUILD_PATH";
        private const string DefaultBuildPath = "Builds/macOS/BasketWar.app";

        [MenuItem("BasketWar/Build/Build Universal macOS")]
        public static void BuildMacUniversal()
        {
            EnsureScenesExist();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.Standalone,
                    BuildTarget.StandaloneOSX);
                if (!switched)
                {
                    throw new InvalidOperationException(
                        "Unity could not switch to the macOS Standalone build target.");
                }
            }

            PlayerSettings.SetArchitecture(
                NamedBuildTarget.Standalone,
                (int)OSArchitecture.x64ARM64);
            PlayerSettings.SetApplicationIdentifier(
                NamedBuildTarget.Standalone,
                "com.amirthedude69.basketwar");

            string buildPath = ResolveBuildPath();
            string directory = Path.GetDirectoryName(buildPath);
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException($"Build path '{buildPath}' has no parent directory.");
            }

            Directory.CreateDirectory(directory);

            var options = new BuildPlayerOptions
            {
                scenes = GetEnabledScenePaths(),
                locationPathName = buildPath,
                target = BuildTarget.StandaloneOSX,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"BasketWar macOS build failed with result {summary.result} " +
                    $"after {summary.totalTime}. See the Unity Editor log for details.");
            }

            Debug.Log(
                $"BasketWar universal macOS build completed at '{buildPath}' " +
                $"({summary.totalSize / (1024f * 1024f):F1} MiB, {summary.totalTime}).");
        }

        [MenuItem("BasketWar/Build/Build Universal macOS", true)]
        private static bool ValidateBuildMacUniversal()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private static void EnsureScenesExist()
        {
            if (!AssetExists(BasketWarSceneGenerator.BootScenePath) ||
                !AssetExists(BasketWarSceneGenerator.MainMenuScenePath) ||
                !AssetExists(BasketWarSceneGenerator.ArenaScenePath))
            {
                BasketWarSceneGenerator.GenerateAll();
            }
            else
            {
                BasketWarSceneGenerator.ConfigureBuildSettings();
            }
        }

        private static bool AssetExists(string assetPath)
        {
            return File.Exists(Path.GetFullPath(assetPath));
        }

        private static string ResolveBuildPath()
        {
            string configuredPath = Environment.GetEnvironmentVariable(BuildPathEnvironmentVariable);
            string path = string.IsNullOrWhiteSpace(configuredPath)
                ? DefaultBuildPath
                : configuredPath.Trim();

            if (!path.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
            {
                path = Path.Combine(path, "BasketWar.app");
            }

            return Path.GetFullPath(path);
        }

        private static string[] GetEnabledScenePaths()
        {
            EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
            var enabledScenes = new System.Collections.Generic.List<string>(buildScenes.Length);
            for (int index = 0; index < buildScenes.Length; index++)
            {
                if (buildScenes[index].enabled)
                {
                    enabledScenes.Add(buildScenes[index].path);
                }
            }

            if (enabledScenes.Count == 0)
            {
                throw new InvalidOperationException("No enabled scenes were found in Build Settings.");
            }

            return enabledScenes.ToArray();
        }
    }
}
