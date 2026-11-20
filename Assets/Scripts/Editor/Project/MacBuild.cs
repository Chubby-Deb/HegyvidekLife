using System;
using System.IO;
using HL.Contracts;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace HL.EditorTools
{
    /// <summary>
    /// macOS standalone build (spec AC14): <c>tools/unity.sh macbuild -quit -executeMethod HL.EditorTools.MacBuild.Build</c>
    /// writes Builds/HegyvidekLife.app from Main.unity. Logs "[HL] MACBUILD OK/FAILED"; a failure exits with code 1 in batch mode.
    /// </summary>
    public static class MacBuild
    {
        /// <summary>Output path relative to the project folder.</summary>
        public const string OutputPath = "Builds/HegyvidekLife.app";

        /// <summary>Builds the app. Requires Main.unity (run ProjectBuilder.BuildAll first).</summary>
        public static void Build()
        {
            bool ok = false;
            try
            {
                ok = BuildInternal();
            }
            catch (Exception e)
            {
                HLLog.Exception("MACBUILD crashed", e);
            }
            if (!ok)
            {
                HLLog.Error("MACBUILD FAILED");
                if (UnityEngine.Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static bool BuildInternal()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GeneratedPaths.MainScene) == null)
            {
                HLLog.Error("MACBUILD: " + GeneratedPaths.MainScene + " does not exist; run HL.EditorTools.ProjectBuilder.BuildAll first");
                return false;
            }
            SceneBuilder.AddToBuildSettings();
            Directory.CreateDirectory("Builds");

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { GeneratedPaths.MainScene },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneOSX,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                HLLog.Error("MACBUILD: result " + summary.result + ", " + summary.totalErrors + " errors");
                return false;
            }
            HLLog.Info("MACBUILD OK: " + OutputPath + " (" + (summary.totalSize / (1024 * 1024)) + " MB, "
                + summary.totalTime.TotalSeconds.ToString("0") + " s)");
            return true;
        }

        [MenuItem("Hegyvidek/Reveal Mac Build", false, 21)]
        private static void Reveal()
        {
            if (Directory.Exists(OutputPath)) EditorUtility.RevealInFinder(OutputPath);
            else HLLog.Warn("no build at " + OutputPath + " yet");
        }
    }
}
