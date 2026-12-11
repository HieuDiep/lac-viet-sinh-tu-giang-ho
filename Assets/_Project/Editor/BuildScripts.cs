using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Batchmode builds. Example:
    /// Unity.exe -batchmode -quit -projectPath . -executeMethod LacViet.EditorTools.BuildScripts.BuildWebGL -logFile Logs/build_web.log
    /// </summary>
    public static class BuildScripts
    {
        private const string ProductName = "Lac Viet: Sinh Tu Giang Ho";
        private const string CompanyName = "HieuDiep";
        private const string AppId = "com.hieudiep.lacviet";

        [MenuItem("LacViet/Build/Apply Player Settings")]
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            // Gzip + fallback works on any static host without special server headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            AssetDatabase.SaveAssets();
        }

        [MenuItem("LacViet/Build/Web (WebGL)")]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, "Builds/Web");

        [MenuItem("LacViet/Build/Android (APK)")]
        public static void BuildAndroid()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "Builds/Android/LacViet-M1.apk");
        }

        [MenuItem("LacViet/Build/Windows (smoke test)")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/LacViet.exe");

        private static void Build(BuildTarget target, string location)
        {
            // Shader variant stripping and the URP assets included follow the *active* build target's quality
            // levels. Building WebGL while the editor is on Standalone strips for the PC profile, but WebGL runs
            // the Mobile profile, so every lit draw fails at runtime (BUG-002). Always switch first.
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            if (EditorUserBuildSettings.activeBuildTarget != target &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
                throw new Exception($"Could not switch active build target to {target}");

            ApplyPlayerSettings();
            if (!EditorBuildSettings.scenes.Any(s => s.enabled && s.path == M1SceneBuilder.ScenePath))
                M1SceneBuilder.Build();

            var options = new BuildPlayerOptions
            {
                // Skip stale entries whose scene file no longer exists; BuildPlayer fails the whole build on them.
                scenes = EditorBuildSettings.scenes
                    .Where(s => s.enabled && System.IO.File.Exists(s.path))
                    .Select(s => s.path).ToArray(),
                locationPathName = location,
                target = target,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            Debug.Log($"[BuildScripts] {target}: {s.result}, size {s.totalSize / (1024f * 1024f):F1} MB, " +
                      $"time {s.totalTime.TotalSeconds:F0}s, errors {s.totalErrors}, warnings {s.totalWarnings}, output {location}");

            if (Application.isBatchMode)
                EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
            else if (s.result != BuildResult.Succeeded)
                throw new Exception($"Build failed: {s.result}");
        }
    }
}
