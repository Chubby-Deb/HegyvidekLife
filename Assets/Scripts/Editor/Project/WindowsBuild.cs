using System;
using System.IO;
using System.IO.Compression;
using HL.Contracts;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace HL.EditorTools
{
    /// <summary>
    /// WIN-1 portable Windows x64 build for school PCs (no installer, no admin):
    /// <c>tools/unity.sh winbuild -quit -executeMethod HL.EditorTools.WindowsBuild.Build</c> writes
    /// Builds/Windows/HegyvidekLife/HegyvidekLife.exe from Main.unity and zips that folder to Builds/HegyvidekLife-Windows.zip.
    /// Needs Unity's "Windows Build Support (Mono)" module. Logs "[HL] WINBUILD OK/FAILED"; a failure exits with code 1 in batch mode.
    /// The editor is switched back to macOS afterwards so Mac builds and tests keep their target.
    /// </summary>
    public static class WindowsBuild
    {
        /// <summary>Folder of the unzipped build, relative to the project folder.</summary>
        public const string OutputDir = "Builds/Windows/HegyvidekLife";
        /// <summary>The executable inside <see cref="OutputDir"/>.</summary>
        public const string ExeName = "HegyvidekLife.exe";
        /// <summary>The portable zip students unpack.</summary>
        public const string ZipPath = "Builds/HegyvidekLife-Windows.zip";

        /// <summary>True when the Windows x64 player module is installed for this editor.</summary>
        public static bool ModuleInstalled
        {
            get { return BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64); }
        }

        /// <summary>Builds and zips. Requires Main.unity (run ProjectBuilder.BuildAll first).</summary>
        public static void Build()
        {
            bool ok = false;
            try
            {
                ok = BuildInternal();
            }
            catch (Exception e)
            {
                HLLog.Exception("WINBUILD crashed", e);
            }
            finally
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
            }
            if (!ok)
            {
                HLLog.Error("WINBUILD FAILED");
                if (UnityEngine.Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static bool BuildInternal()
        {
            if (!ModuleInstalled)
            {
                HLLog.Error("WINBUILD: the Windows Build Support (Mono) module is not installed for this Unity; add it in Unity Hub");
                return false;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GeneratedPaths.MainScene) == null)
            {
                HLLog.Error("WINBUILD: " + GeneratedPaths.MainScene + " does not exist; run HL.EditorTools.ProjectBuilder.BuildAll first");
                return false;
            }
            SceneBuilder.AddToBuildSettings();
            if (Directory.Exists(OutputDir)) Directory.Delete(OutputDir, true);
            Directory.CreateDirectory(OutputDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { GeneratedPaths.MainScene },
                locationPathName = Path.Combine(OutputDir, ExeName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                HLLog.Error("WINBUILD: result " + summary.result + ", " + summary.totalErrors + " errors");
                return false;
            }
            // the burst/debug side folders are not needed to play
            foreach (string dir in Directory.GetDirectories(OutputDir, "*DoNotShip"))
                Directory.Delete(dir, true);
            foreach (string dir in Directory.GetDirectories(OutputDir, "*_ButDontShipItWithYourGame"))
                Directory.Delete(dir, true);

            if (File.Exists(ZipPath)) File.Delete(ZipPath);
            ZipFile.CreateFromDirectory(Path.GetDirectoryName(OutputDir), ZipPath, CompressionLevel.Optimal, false);
            HLLog.Info("WINBUILD OK: " + OutputDir + "/" + ExeName + " (" + (summary.totalSize / (1024 * 1024)) + " MB), zip "
                + ZipPath + " (" + (new FileInfo(ZipPath).Length / (1024 * 1024)) + " MB)");
            return true;
        }
    }
}
