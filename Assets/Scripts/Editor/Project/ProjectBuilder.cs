using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using HL.Contracts;
using UnityEditor;

namespace HL.EditorTools
{
    /// <summary>
    /// Regenerates everything the game needs from the sources in Assets/ (ARCHITECTURE section 4):
    /// <c>tools/unity.sh build -quit -executeMethod HL.EditorTools.ProjectBuilder.BuildAll</c>.
    /// Order: project settings → module builders in <see cref="BuilderNames.Order"/> (each isolated: one failure is logged
    /// and reported, the rest still run) → save/refresh → Main.unity with NavMesh → build settings → one summary line
    /// "[HL] BUILDALL OK" or "[HL] BUILDALL FAILED: …". In batch mode a failure exits with code 1. Idempotent.
    /// </summary>
    public static class ProjectBuilder
    {
        /// <summary>Result of the last <see cref="BuildAll"/> (tests and tools read it).</summary>
        public static bool LastBuildSucceeded { get; private set; }

        /// <summary>Failed steps of the last <see cref="BuildAll"/>.</summary>
        public static readonly List<string> LastFailures = new List<string>();

        /// <summary>Menu entry: Hegyvidek ▸ Build All.</summary>
        [MenuItem("Hegyvidek/Build All", false, 1)]
        public static void BuildAllMenu() { BuildAll(); }

        /// <summary>Menu entry: Hegyvidek ▸ Build Mac App.</summary>
        [MenuItem("Hegyvidek/Build Mac App", false, 20)]
        public static void BuildMacMenu() { BuildMac(); }

        /// <summary>Menu entry: Hegyvidek ▸ Rebuild Scene Only (no module builders).</summary>
        [MenuItem("Hegyvidek/Rebuild Scene Only", false, 2)]
        public static void BuildSceneMenu()
        {
            bool ok = RunStep("SceneBuilder", () => SceneBuilder.Build());
            HLLog.Info(ok ? "scene rebuilt" : "scene rebuild had problems (see the [HL] errors above)");
        }

        /// <summary>Runs every generation step. Entry point for <c>-executeMethod</c>.</summary>
        public static void BuildAll()
        {
            LastFailures.Clear();
            LastBuildSucceeded = false;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                HLLog.Error("BUILDALL FAILED: leave play mode first");
                FinishBatch(false);
                return;
            }
            var total = Stopwatch.StartNew();
            HLLog.Info("BUILDALL start (Unity " + UnityEngine.Application.unityVersion + ")");

            // 1. Project settings: layers and tags must exist before any module builder assigns them.
            RunStep("ProjectSettingsBuilder", () => { ProjectSettingsBuilder.Build(); return true; });
            RunStep("HungarianFontPrep", HungarianFontPrep.Run);   // WIN-1: ő/ű baked into the TMP fallback

            // 2. Module builders in the documented order, each isolated by ModuleBuildRunner.
            string[] order = BuilderNames.Order;
            for (int i = 0; i < order.Length; i++)
            {
                string builder = order[i];
                bool ok;
                try
                {
                    ok = ModuleBuildRunner.Run(builder);
                }
                catch (Exception e)
                {
                    HLLog.Exception(builder + " crashed outside its Build method", e);
                    ok = false;
                }
                if (!ok) LastFailures.Add(builder);
                // Each builder may read the previous builders' assets through AssetDatabase.
                SaveAndRefresh();
            }

            // 3. Persist everything the builders produced.
            SaveAndRefresh();

            // 3b. EDU-1 species data (catalogue + localization table) from the team JSON; a data change needs only this step.
            RunStep("SpeciesImporter", () => HL.EditorTools.Species.SpeciesImporter.Import());
            RunStep("StreetDataImporter", HL.EditorTools.Street.StreetDataImporter.Import);   // EDU-3 data, missing = warning only   // missing input = warning only (EDU-1 §6)
            SaveAndRefresh();

            // 4. Main.unity with the NavMesh bake; 5. build settings (done inside SceneBuilder.Build).
            RunStep("SceneBuilder", () => SceneBuilder.Build());
            SaveAndRefresh();

            LastBuildSucceeded = LastFailures.Count == 0;
            string seconds = (total.ElapsedMilliseconds / 1000f).ToString("0.0");
            if (LastBuildSucceeded)
            {
                HLLog.Info("BUILDALL OK (" + seconds + " s)");
            }
            else
            {
                var sb = new StringBuilder("BUILDALL FAILED (" + seconds + " s): ");
                for (int i = 0; i < LastFailures.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(LastFailures[i]);
                }
                if (SceneBuilder.Problems.Count > 0)
                {
                    sb.Append(" | scene problems: ");
                    sb.Append(string.Join("; ", SceneBuilder.Problems.ToArray()));
                }
                HLLog.Error(sb.ToString());
            }
            FinishBatch(LastBuildSucceeded);
        }

        /// <summary>Portable Windows x64 build into Builds/Windows + zip (see <see cref="WindowsBuild.Build"/>).</summary>
        public static void BuildWindows()
        {
            WindowsBuild.Build();
        }

        /// <summary>Standalone macOS build into Builds/HegyvidekLife.app (see <see cref="MacBuild.Build"/>).</summary>
        public static void BuildMac()
        {
            MacBuild.Build();
        }

        private static bool RunStep(string name, Func<bool> step)
        {
            var watch = Stopwatch.StartNew();
            bool ok;
            try
            {
                ok = step();
            }
            catch (Exception e)
            {
                HLLog.Exception(name + " failed", e);
                ok = false;
            }
            if (ok) HLLog.Info(name + " ok (" + (watch.ElapsedMilliseconds / 1000f).ToString("0.0") + " s)");
            else
            {
                HLLog.Error(name + " failed");
                LastFailures.Add(name);
            }
            return ok;
        }

        private static void SaveAndRefresh()
        {
            try
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            catch (Exception e)
            {
                HLLog.Exception("saving assets failed", e);
            }
        }

        private static void FinishBatch(bool ok)
        {
            if (!ok && UnityEngine.Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
