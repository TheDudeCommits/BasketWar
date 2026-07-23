using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BasketWar.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace BasketWar.Build.Editor
{
    /// <summary>
    /// Reproducible command-line release entry points for BasketWar.
    ///
    /// Build:
    /// -executeMethod BasketWar.Build.Editor.BasketWarReleasePipeline.BuildMacOSUniversal
    ///
    /// Prerequisite validation:
    /// -executeMethod BasketWar.Build.Editor.BasketWarReleasePipeline.ValidateReleaseInputs
    /// </summary>
    public static class BasketWarReleasePipeline
    {
        public const string BundleIdentifier = "com.amirthedude69.basketwar";
        public const string ApplicationVersion = "0.1.0";
        public const string DefaultArtifactRoot = "Artifacts/macOS";

        private const string ProductName = "BasketWar";
        private const string BuildRootArgument = "-basketWarBuildRoot";
        private const string DevelopmentArgument = "-basketWarDevelopmentBuild";
        private const string GitShaArgument = "-basketWarGitSha";
        private const string BuildRootEnvironmentVariable = "BASKETWAR_BUILD_ROOT";
        private const string DevelopmentEnvironmentVariable = "BASKETWAR_DEVELOPMENT_BUILD";

        private static readonly string[] RequiredScenePaths =
        {
            BasketWarSceneGenerator.BootScenePath,
            BasketWarSceneGenerator.MainMenuScenePath,
            BasketWarSceneGenerator.ArenaScenePath
        };

        [Serializable]
        private sealed class BuildManifest
        {
            public string status;
            public string productName;
            public string bundleIdentifier;
            public string applicationVersion;
            public string unityVersion;
            public string gitSha;
            public bool gitDirty;
            public string builtAtUtc;
            public bool developmentBuild;
            public string target;
            public string architecture;
            public string appPath;
            public string zipPath;
            public string zipSha256;
            public long totalBytes;
            public double totalSeconds;
            public string[] scenes;
            public ArchitectureRecord[] machOBinaries;
            public string error;
        }

        [Serializable]
        private sealed class ArchitectureRecord
        {
            public string relativePath;
            public string[] architectures;
        }

        private readonly struct ProcessResult
        {
            public ProcessResult(int exitCode, string standardOutput, string standardError)
            {
                ExitCode = exitCode;
                StandardOutput = standardOutput;
                StandardError = standardError;
            }

            public int ExitCode { get; }

            public string StandardOutput { get; }

            public string StandardError { get; }
        }

        [MenuItem("BasketWar/Build/Validate Release Inputs")]
        public static void ValidateReleaseInputs()
        {
            EnsureGeneratedScenes();
            ConfigureMacPlayerSettings();
            ValidateEnabledScenes();

            Debug.Log(
                "BasketWar release inputs are valid. " +
                $"Bundle identifier: {BundleIdentifier}. " +
                $"Scenes: {string.Join(", ", RequiredScenePaths)}.");
        }

        [MenuItem("BasketWar/Build/Build Packaged Universal macOS Release")]
        public static void BuildMacOSUniversal()
        {
            string projectRoot = GetProjectRoot();
            string artifactRoot = ResolveArtifactRoot(projectRoot);
            string appPath = Path.Combine(artifactRoot, ProductName + ".app");
            string zipPath = Path.Combine(artifactRoot, ProductName + "-macOS-universal.zip");
            string manifestPath = Path.Combine(artifactRoot, ProductName + "-build-manifest.json");
            string architectureReportPath =
                Path.Combine(artifactRoot, ProductName + "-architectures.txt");
            string checksumPath = zipPath + ".sha256";
            bool developmentBuild = ResolveDevelopmentBuild();

            Directory.CreateDirectory(artifactRoot);

            var manifest = new BuildManifest
            {
                status = "Started",
                productName = ProductName,
                bundleIdentifier = BundleIdentifier,
                applicationVersion = PlayerSettings.bundleVersion,
                unityVersion = Application.unityVersion,
                gitSha = ResolveGitSha(projectRoot),
                gitDirty = ResolveGitDirty(projectRoot),
                builtAtUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                developmentBuild = developmentBuild,
                target = BuildTarget.StandaloneOSX.ToString(),
                architecture = "x86_64+arm64",
                appPath = MakeRelativePath(projectRoot, appPath),
                zipPath = MakeRelativePath(projectRoot, zipPath),
                scenes = (string[])RequiredScenePaths.Clone(),
                machOBinaries = Array.Empty<ArchitectureRecord>(),
                error = string.Empty
            };

            try
            {
                ValidateReleaseInputs();
                PrepareArtifactPaths(
                    artifactRoot,
                    appPath,
                    zipPath,
                    architectureReportPath,
                    checksumPath);

                BuildOptions buildOptions = BuildOptions.DetailedBuildReport;
                if (developmentBuild)
                {
                    buildOptions |= BuildOptions.Development;
                }

                var playerOptions = new BuildPlayerOptions
                {
                    scenes = (string[])RequiredScenePaths.Clone(),
                    locationPathName = appPath,
                    target = BuildTarget.StandaloneOSX,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = buildOptions
                };

                Debug.Log(
                    $"Building BasketWar macOS universal player at '{appPath}' " +
                    $"(development={developmentBuild}).");

                BuildReport report = BuildPipeline.BuildPlayer(playerOptions);
                BuildSummary summary = report.summary;
                manifest.totalBytes = summary.totalSize > long.MaxValue
                    ? long.MaxValue
                    : (long)summary.totalSize;
                manifest.totalSeconds = summary.totalTime.TotalSeconds;

                if (summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Unity player build finished with result {summary.result}. " +
                        $"Errors: {summary.totalErrors}; warnings: {summary.totalWarnings}.");
                }

                if (!Directory.Exists(appPath))
                {
                    throw new DirectoryNotFoundException(
                        $"Unity reported success, but the app bundle was not found at '{appPath}'.");
                }

                ArchitectureRecord[] architectures =
                    VerifyUniversalMachOBinaries(appPath, architectureReportPath);
                manifest.machOBinaries = architectures;

                CreatePermissionPreservingZip(appPath, zipPath);
                VerifyPackagedAppSignature(zipPath);
                manifest.zipSha256 = ComputeSha256(zipPath);
                File.WriteAllText(
                    checksumPath,
                    manifest.zipSha256 + "  " + Path.GetFileName(zipPath) + Environment.NewLine,
                    new UTF8Encoding(false));

                manifest.status = "Succeeded";
                WriteManifest(manifestPath, manifest);

                Debug.Log(
                    $"BasketWar universal macOS release completed: '{zipPath}'. " +
                    $"SHA-256: {manifest.zipSha256}. " +
                    $"Validated Mach-O binaries: {architectures.Length}.");
            }
            catch (Exception exception)
            {
                manifest.status = "Failed";
                manifest.error = exception.ToString();
                WriteManifest(manifestPath, manifest);
                throw;
            }
        }

        private static void EnsureGeneratedScenes()
        {
            string projectRoot = GetProjectRoot();
            string[] missingScenes = RequiredScenePaths
                .Where(scenePath => !File.Exists(Path.Combine(projectRoot, scenePath)))
                .ToArray();

            if (missingScenes.Length > 0)
            {
                Debug.Log(
                    "Generated BasketWar scenes are missing. Invoking the public scene generator: " +
                    string.Join(", ", missingScenes));

                try
                {
                    BasketWarSceneGenerator.GenerateAll();
                }
                catch (Exception exception)
                {
                    throw new InvalidOperationException(
                        "BasketWar scene generation failed. The release requires the Boot, " +
                        "MainMenu (frontend), and Arena scenes. Run " +
                        "'BasketWar/Generate/Regenerate Playable Prototype' in the Editor " +
                        "or invoke BasketWar.Editor.BasketWarSceneGenerator.GenerateAll.",
                        exception);
                }
            }
            else
            {
                BasketWarSceneGenerator.ConfigureBuildSettings();
            }

            string[] stillMissing = RequiredScenePaths
                .Where(scenePath => !File.Exists(Path.Combine(projectRoot, scenePath)))
                .ToArray();
            if (stillMissing.Length > 0)
            {
                throw new FileNotFoundException(
                    "BasketWar scene generation completed without producing required scenes: " +
                    string.Join(", ", stillMissing));
            }
        }

        private static void ConfigureMacPlayerSettings()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.Standalone,
                    BuildTarget.StandaloneOSX);
                if (!switched)
                {
                    throw new InvalidOperationException(
                        "Unity could not switch to the macOS Standalone build target. " +
                        "Install the macOS Build Support module for Unity 6000.5.4f1.");
                }
            }

            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = ApplicationVersion;
            PlayerSettings.SetApplicationIdentifier(
                NamedBuildTarget.Standalone,
                BundleIdentifier);
            PlayerSettings.SetArchitecture(
                NamedBuildTarget.Standalone,
                (int)OSArchitecture.x64ARM64);
        }

        private static void ValidateEnabledScenes()
        {
            EditorBuildSettingsScene[] configuredScenes = EditorBuildSettings.scenes;
            string[] enabledScenes = configuredScenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (!enabledScenes.SequenceEqual(RequiredScenePaths))
            {
                throw new InvalidOperationException(
                    "Build Settings must contain exactly these enabled scenes in order: " +
                    string.Join(", ", RequiredScenePaths) +
                    ". Current enabled scenes: " +
                    string.Join(", ", enabledScenes));
            }
        }

        private static string GetProjectRoot()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }

        private static string ResolveArtifactRoot(string projectRoot)
        {
            string configured = GetCommandLineValue(BuildRootArgument);
            if (string.IsNullOrWhiteSpace(configured))
            {
                configured = Environment.GetEnvironmentVariable(BuildRootEnvironmentVariable);
            }

            if (string.IsNullOrWhiteSpace(configured))
            {
                configured = DefaultArtifactRoot;
            }

            string resolved = Path.IsPathRooted(configured)
                ? Path.GetFullPath(configured)
                : Path.GetFullPath(Path.Combine(projectRoot, configured));

            if (string.Equals(
                    resolved.TrimEnd(Path.DirectorySeparatorChar),
                    projectRoot.TrimEnd(Path.DirectorySeparatorChar),
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "The artifact root cannot be the Unity project root.");
            }

            return resolved;
        }

        private static bool ResolveDevelopmentBuild()
        {
            string configured = GetCommandLineValue(DevelopmentArgument);
            if (string.IsNullOrWhiteSpace(configured))
            {
                configured = Environment.GetEnvironmentVariable(DevelopmentEnvironmentVariable);
            }

            if (string.IsNullOrWhiteSpace(configured))
            {
                return false;
            }

            switch (configured.Trim().ToLowerInvariant())
            {
                case "1":
                case "true":
                case "yes":
                case "on":
                    return true;
                case "0":
                case "false":
                case "no":
                case "off":
                    return false;
                default:
                    throw new ArgumentException(
                        $"Invalid {DevelopmentArgument} value '{configured}'. " +
                        "Use true/false, yes/no, on/off, or 1/0.");
            }
        }

        private static string GetCommandLineValue(string option)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            string prefix = option + "=";
            for (int index = 0; index < arguments.Length; index++)
            {
                string argument = arguments[index];
                if (argument.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return argument.Substring(prefix.Length);
                }

                if (!string.Equals(argument, option, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (index + 1 >= arguments.Length || arguments[index + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    return "true";
                }

                return arguments[index + 1];
            }

            return null;
        }

        private static void PrepareArtifactPaths(
            string artifactRoot,
            string appPath,
            params string[] filePaths)
        {
            DeleteExactDirectoryWithinRoot(artifactRoot, appPath);
            foreach (string filePath in filePaths)
            {
                DeleteExactFileWithinRoot(artifactRoot, filePath);
            }
        }

        private static void DeleteExactDirectoryWithinRoot(string root, string path)
        {
            EnsurePathIsChildOf(root, path);
            if (Directory.Exists(path))
            {
                Directory.Delete(path, true);
            }
        }

        private static void DeleteExactFileWithinRoot(string root, string path)
        {
            EnsurePathIsChildOf(root, path);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static void EnsurePathIsChildOf(string root, string path)
        {
            string rootPrefix =
                Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) +
                Path.DirectorySeparatorChar;
            string resolvedPath = Path.GetFullPath(path);
            if (!resolvedPath.StartsWith(rootPrefix, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Refusing to modify '{resolvedPath}' because it is outside '{rootPrefix}'.");
            }
        }

        private static ArchitectureRecord[] VerifyUniversalMachOBinaries(
            string appPath,
            string reportPath)
        {
            const string fileTool = "/usr/bin/file";
            const string lipoTool = "/usr/bin/lipo";
            if (!File.Exists(fileTool) || !File.Exists(lipoTool))
            {
                throw new FileNotFoundException(
                    "macOS architecture verification requires /usr/bin/file and /usr/bin/lipo.");
            }

            var records = new List<ArchitectureRecord>();
            string[] candidates = Directory
                .EnumerateFiles(appPath, "*", SearchOption.AllDirectories)
                .Where(IsPotentialMachOBinary)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            foreach (string candidate in candidates)
            {
                ProcessResult fileResult = RunProcess(
                    fileTool,
                    new[] { "-b", candidate },
                    appPath);
                if (fileResult.ExitCode != 0)
                {
                    throw CreateProcessException(fileTool, fileResult);
                }

                if (fileResult.StandardOutput.IndexOf(
                        "Mach-O",
                        StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                ProcessResult lipoResult = RunProcess(
                    lipoTool,
                    new[] { "-archs", candidate },
                    appPath);
                if (lipoResult.ExitCode != 0)
                {
                    throw CreateProcessException(lipoTool, lipoResult);
                }

                string[] architectures = lipoResult.StandardOutput
                    .Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                bool hasIntel = architectures.Contains("x86_64");
                bool hasAppleSilicon = architectures.Contains("arm64");
                string relativePath = MakeRelativePath(appPath, candidate);

                records.Add(new ArchitectureRecord
                {
                    relativePath = relativePath,
                    architectures = architectures
                });

                if (!hasIntel || !hasAppleSilicon)
                {
                    throw new InvalidOperationException(
                        $"Mach-O binary '{relativePath}' is not universal. " +
                        $"lipo reported: {string.Join(" ", architectures)}.");
                }
            }

            if (records.Count == 0)
            {
                throw new InvalidOperationException(
                    $"No Mach-O binaries were found in the built app bundle '{appPath}'.");
            }

            var report = new StringBuilder();
            report.AppendLine("BasketWar macOS universal architecture verification");
            report.AppendLine($"App: {appPath}");
            report.AppendLine($"Verified at (UTC): {DateTime.UtcNow:O}");
            report.AppendLine();
            foreach (ArchitectureRecord record in records)
            {
                report
                    .Append(record.relativePath)
                    .Append(" | ")
                    .AppendLine(string.Join(" ", record.architectures));
            }

            File.WriteAllText(reportPath, report.ToString(), new UTF8Encoding(false));
            return records.ToArray();
        }

        private static bool IsPotentialMachOBinary(string path)
        {
            string normalized = path.Replace('\\', '/');
            string extension = Path.GetExtension(path);
            return normalized.IndexOf("/Contents/MacOS/", StringComparison.Ordinal) >= 0 ||
                   normalized.IndexOf(".framework/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   string.Equals(extension, ".dylib", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(extension, ".so", StringComparison.OrdinalIgnoreCase);
        }

        private static void CreatePermissionPreservingZip(string appPath, string zipPath)
        {
            const string dittoTool = "/usr/bin/ditto";
            if (!File.Exists(dittoTool))
            {
                throw new FileNotFoundException(
                    "Permission-preserving macOS packaging requires /usr/bin/ditto.");
            }

            ProcessResult result = RunProcess(
                dittoTool,
                new[] { "-c", "-k", "--norsrc", "--keepParent", appPath, zipPath },
                Path.GetDirectoryName(appPath),
                600000);
            if (result.ExitCode != 0)
            {
                throw CreateProcessException(dittoTool, result);
            }

            if (!File.Exists(zipPath) || new FileInfo(zipPath).Length == 0)
            {
                throw new InvalidOperationException(
                    $"ditto completed without producing a non-empty archive at '{zipPath}'.");
            }
        }

        private static void VerifyPackagedAppSignature(string zipPath)
        {
            const string dittoTool = "/usr/bin/ditto";
            const string xattrTool = "/usr/bin/xattr";
            const string codesignTool = "/usr/bin/codesign";
            if (!File.Exists(dittoTool) ||
                !File.Exists(xattrTool) ||
                !File.Exists(codesignTool))
            {
                throw new FileNotFoundException(
                    "macOS package verification requires /usr/bin/ditto, " +
                    "/usr/bin/xattr, and /usr/bin/codesign.");
            }

            string verificationRoot = Path.Combine(
                Path.GetTempPath(),
                "BasketWar-PackageVerify-" + Guid.NewGuid().ToString("N"));
            string extractedAppPath =
                Path.Combine(verificationRoot, ProductName + ".app");
            Directory.CreateDirectory(verificationRoot);

            try
            {
                ProcessResult extractResult = RunProcess(
                    dittoTool,
                    new[] { "-x", "-k", zipPath, verificationRoot },
                    verificationRoot,
                    600000);
                if (extractResult.ExitCode != 0)
                {
                    throw CreateProcessException(dittoTool, extractResult);
                }

                if (!Directory.Exists(extractedAppPath))
                {
                    throw new DirectoryNotFoundException(
                        $"The packaged archive did not contain '{ProductName}.app'.");
                }

                ProcessResult cleanResult = RunProcess(
                    xattrTool,
                    new[] { "-cr", extractedAppPath },
                    verificationRoot);
                if (cleanResult.ExitCode != 0)
                {
                    throw CreateProcessException(xattrTool, cleanResult);
                }

                ProcessResult signatureResult = RunProcess(
                    codesignTool,
                    new[]
                    {
                        "--verify",
                        "--deep",
                        "--strict",
                        "--verbose=2",
                        extractedAppPath
                    },
                    verificationRoot);
                if (signatureResult.ExitCode != 0)
                {
                    throw CreateProcessException(codesignTool, signatureResult);
                }
            }
            finally
            {
                if (Directory.Exists(verificationRoot))
                {
                    Directory.Delete(verificationRoot, true);
                }
            }
        }

        private static ProcessResult RunProcess(
            string executable,
            IEnumerable<string> arguments,
            string workingDirectory,
            int timeoutMilliseconds = 120000)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = string.Join(" ", arguments.Select(QuoteProcessArgument)),
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (var process = new Process { StartInfo = startInfo })
            {
                process.Start();
                string standardOutput = process.StandardOutput.ReadToEnd();
                string standardError = process.StandardError.ReadToEnd();
                if (!process.WaitForExit(timeoutMilliseconds))
                {
                    try
                    {
                        process.Kill();
                    }
                    catch
                    {
                        // Preserve the timeout as the primary failure.
                    }

                    throw new TimeoutException(
                        $"Process '{executable}' did not finish within " +
                        $"{timeoutMilliseconds / 1000} seconds.");
                }

                return new ProcessResult(
                    process.ExitCode,
                    standardOutput.Trim(),
                    standardError.Trim());
            }
        }

        private static string QuoteProcessArgument(string argument)
        {
            if (string.IsNullOrEmpty(argument))
            {
                return "\"\"";
            }

            return "\"" + argument
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"") + "\"";
        }

        private static Exception CreateProcessException(
            string executable,
            ProcessResult result)
        {
            return new InvalidOperationException(
                $"Process '{executable}' exited with code {result.ExitCode}. " +
                $"stdout: {result.StandardOutput} stderr: {result.StandardError}");
        }

        private static string ResolveGitSha(string projectRoot)
        {
            string configured = GetCommandLineValue(GitShaArgument);
            if (string.IsNullOrWhiteSpace(configured))
            {
                configured = Environment.GetEnvironmentVariable("GITHUB_SHA");
            }

            if (!string.IsNullOrWhiteSpace(configured))
            {
                return configured.Trim();
            }

            ProcessResult result = RunProcess(
                "/usr/bin/git",
                new[] { "rev-parse", "HEAD" },
                projectRoot);
            return result.ExitCode == 0 && !string.IsNullOrWhiteSpace(result.StandardOutput)
                ? result.StandardOutput.Trim()
                : "uncommitted";
        }

        private static bool ResolveGitDirty(string projectRoot)
        {
            ProcessResult result = RunProcess(
                "/usr/bin/git",
                new[] { "status", "--porcelain" },
                projectRoot);
            return result.ExitCode != 0 || !string.IsNullOrWhiteSpace(result.StandardOutput);
        }

        private static string ComputeSha256(string path)
        {
            using (SHA256 sha256 = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] hash = sha256.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private static void WriteManifest(string path, BuildManifest manifest)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(
                path,
                JsonUtility.ToJson(manifest, true) + Environment.NewLine,
                new UTF8Encoding(false));
        }

        private static string MakeRelativePath(string root, string path)
        {
            Uri rootUri = new Uri(
                Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) +
                Path.DirectorySeparatorChar);
            Uri pathUri = new Uri(Path.GetFullPath(path));
            return Uri.UnescapeDataString(rootUri.MakeRelativeUri(pathUri).ToString())
                .Replace('/', Path.DirectorySeparatorChar);
        }
    }
}
