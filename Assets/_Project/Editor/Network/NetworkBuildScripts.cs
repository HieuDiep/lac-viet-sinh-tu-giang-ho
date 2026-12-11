using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Builds containing only the multiplayer arena (EditorBuildSettings are not touched, so other scenes' builds are
    /// unaffected). Example: Unity.exe -batchmode -quit -projectPath . -executeMethod LacViet.EditorTools.NetworkBuildScripts.BuildWindows
    /// The Windows build is also the dedicated server: LacViet-MP.exe -batchmode -nographics -mpMode server
    /// </summary>
    public static class NetworkBuildScripts
    {
        [MenuItem("LacViet/Build/Multiplayer Windows (client + dedicated server)")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/MP/Windows/LacViet-MP.exe");

        [MenuItem("LacViet/Build/Multiplayer Web")]
        public static void BuildWeb() => Build(BuildTarget.WebGL, "Builds/MP/Web");

        [MenuItem("LacViet/Build/Multiplayer Android (APK)")]
        public static void BuildAndroid()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.Android.forceInternetPermission = true;
            Build(BuildTarget.Android, "Builds/MP/Android/LacViet-MP.apk");
        }

        private static void Build(BuildTarget target, string location)
        {
            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            if (EditorUserBuildSettings.activeBuildTarget != target &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
                throw new Exception($"Could not switch active build target to {target}"); // BUG-002: always switch first

            BuildScripts.ApplyPlayerSettings();
            if (!File.Exists(MPSceneBuilder.ScenePath)) MPSceneBuilder.Build();

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MPSceneBuilder.ScenePath },
                locationPathName = location,
                target = target,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            Debug.Log($"[NetworkBuildScripts] {target}: {s.result}, size {s.totalSize / (1024f * 1024f):F1} MB, " +
                      $"time {s.totalTime.TotalSeconds:F0}s, errors {s.totalErrors}, output {location}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
            else if (s.result != BuildResult.Succeeded) throw new Exception($"Build failed: {s.result}");
        }
    }
}
