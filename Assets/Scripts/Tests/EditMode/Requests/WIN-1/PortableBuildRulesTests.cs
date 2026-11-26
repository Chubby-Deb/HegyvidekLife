using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.Win1
{
    /// <summary>
    /// WIN-1 (owner: Windows x64 portable build for school PCs: no install, no admin, integrated graphics, 1080p/720p,
    /// Hungarian text). What can be checked on the Mac without a Windows machine: the code does nothing a portable, non-admin
    /// app must not do, the project is set up for a resizable window and a Windows-safe graphics API, the quality presets stay
    /// inside the spec-6 budget, and the text font has the Hungarian letters. Numbers come from docs/GAME_SPEC.md section 6
    /// (shadow distance ≤ 80 m); the "lowest preset for integrated graphics" rules are WIN-1 design rules, not card facts.
    /// </summary>
    public sealed class PortableBuildRulesTests
    {
        private static string Root { get { return Path.GetDirectoryName(Application.dataPath); } }

        // ------------------------------------------------------------------ portable, no admin

        private static IEnumerable<string> GameSources()
        {
            foreach (string dir in new[] { "Assets/Scripts/Game", "Assets/Scripts/Core", "Assets/Scripts/Contracts" })
                foreach (string f in Directory.GetFiles(Path.Combine(Root, dir), "*.cs", SearchOption.AllDirectories))
                    yield return f;
        }

        [Test]
        public void Code_DoesNotTouchTheRegistryOrStartProcessesOrNeedElevation()
        {
            var hits = new List<string>();
            string[] banned = { "Microsoft.Win32", "Process.Start(", "ProcessStartInfo", "\"runas\"", "Registry.", "DllImport(\"advapi32", "DllImport(\"shell32" };
            foreach (string f in GameSources())
            {
                string text = File.ReadAllText(f);
                // "Registry." only as the Win32 class, not as the end of a name (SmartObjectRegistry.Register)
                foreach (string b in banned) if (Regex.IsMatch(text, (char.IsLetter(b[0]) ? @"(?<![A-Za-z0-9_])" : "") + Regex.Escape(b))) hits.Add(Path.GetFileName(f) + ": " + b);
            }
            Assert.IsEmpty(hits, "no install, no admin: " + string.Join("; ", hits.ToArray()));
        }

        [Test]
        public void Code_HasNoHardCodedDrivesOrUserFolders()
        {
            var hits = new List<string>();
            var drive = new Regex(@"""[A-Za-z]:[\\/]");
            foreach (string f in GameSources())
            {
                string text = File.ReadAllText(f);
                if (drive.IsMatch(text)) hits.Add(Path.GetFileName(f) + ": drive letter path");
                if (text.Contains("\"/Users/") || text.Contains("\"/home/")) hits.Add(Path.GetFileName(f) + ": user folder path");
            }
            Assert.IsEmpty(hits, string.Join("; ", hits.ToArray()));
        }

        [Test]
        public void Code_NeverWritesNextToTheGame()
        {
            // A portable folder may be read-only (a share, a USB stick): the game writes only under persistentDataPath / temp.
            var hits = new List<string>();
            foreach (string f in GameSources())
            {
                string text = File.ReadAllText(f);
                if (text.Contains("Application.dataPath") || text.Contains("Application.streamingAssetsPath") && Regex.IsMatch(text, @"File\.Write|CreateDirectory"))
                    hits.Add(Path.GetFileName(f));
            }
            Assert.IsEmpty(hits, "runtime code uses the game folder: " + string.Join(", ", hits.ToArray()));
        }

        [Test]
        public void Saves_GoUnderPersistentDataPathNotTheGameFolder()
        {
            string text = File.ReadAllText(Path.Combine(Root, "Assets/Scripts/Game/Boot/SaveLoadService.cs"));
            StringAssert.Contains("Application.persistentDataPath", text);
        }

        // ------------------------------------------------------------------ project set-up for Windows

        [Test, Category("WinBuildEnv")]
        public void WindowsX64BuildModuleIsInstalled()
        {
            Assert.IsTrue(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64),
                "the Windows (Mono) build support module is not installed for this Unity: install it in Unity Hub before WIN-1 can be built");
        }

        [Test]
        public void WindowIsResizableSoOneBuildFitsEvery720pAnd1080pSchoolScreen()
        {
            Assert.IsTrue(PlayerSettings.resizableWindow, "a fixed-size window cannot fit both 1280x720 and 1920x1080 screens");
        }

        [Test]
        public void WindowsGraphicsApiListIsSafeForIntegratedGraphics()
        {
            // Default APIs on Windows are Direct3D11/12. If the list was set by hand it must contain Direct3D11 (works on old integrated GPUs).
            if (PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64)) return;
            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
            Assert.Contains(UnityEngine.Rendering.GraphicsDeviceType.Direct3D11, apis, "Direct3D11 missing from the Windows graphics API list");
        }

        [Test]
        public void CompanyAndProductNamesAreSetSoThePersistentFolderIsNotAnUnnamedDefault()
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(PlayerSettings.companyName));
            Assert.IsFalse(string.IsNullOrWhiteSpace(PlayerSettings.productName));
        }

        // ------------------------------------------------------------------ quality presets (integrated graphics)

        [Test]
        public void EveryQualityLevelKeepsShadowsInsideTheSpec6Distance()
        {
            int saved = QualitySettings.GetQualityLevel();
            try
            {
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    Assert.LessOrEqual(QualitySettings.shadowDistance, 80f, "level '" + QualitySettings.names[i] + "': spec 6 says shadow distance ≤ 80 m");
                }
            }
            finally { QualitySettings.SetQualityLevel(saved, false); }
        }

        [Test]
        public void LowestQualityLevel_HasNoMultisamplingAndIsNotMoreExpensiveThanTheHighest()
        {
            int saved = QualitySettings.GetQualityLevel();
            try
            {
                int last = QualitySettings.names.Length - 1;
                Assert.Greater(last, 0, "there is only one quality level; an integrated-graphics preset needs a cheaper one");
                QualitySettings.SetQualityLevel(0, false);
                int aaLow = QualitySettings.antiAliasing; float shLow = QualitySettings.shadowDistance; int plLow = QualitySettings.pixelLightCount;
                QualitySettings.SetQualityLevel(last, false);
                Assert.AreEqual(0, aaLow, "WIN-1 design rule: no MSAA on the lowest preset");
                Assert.LessOrEqual(shLow, QualitySettings.shadowDistance);
                Assert.LessOrEqual(plLow, QualitySettings.pixelLightCount);
            }
            finally { QualitySettings.SetQualityLevel(saved, false); }
        }

        // ------------------------------------------------------------------ Hungarian glyphs

        private const string HungarianLetters = "áéíóöőúüűÁÉÍÓÖŐÚÜŰ";

        [Test]
        public void DefaultTextFont_HasEveryHungarianLetterIncludingOdoubleAcuteAndUdoubleAcute()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            Assert.IsNotNull(font, "TextMeshPro has no default font asset (import its Essential Resources)");
            uint[] missing;
            bool ok = font.HasCharacters(HungarianLetters, out missing, true, false);
            Assert.IsTrue(ok, "the default font lacks: " + (missing == null ? "?" : Show(missing)));
        }

        [Test]
        public void DefaultTextFont_HasTheHungarianSampleSentence()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            uint[] missing;
            Assert.IsTrue(font.HasCharacters("Árvíztűrő tükörfúrógép. ÁRVÍZTŰRŐ TÜKÖRFÚRÓGÉP. Böszörményi út, Hegyvidék.", out missing, true, false),
                "missing: " + (missing == null ? "?" : Show(missing)));
        }

        private static string Show(uint[] missing)
        {
            if (missing == null) return "?";
            var sb = new System.Text.StringBuilder();
            foreach (uint u in missing.Distinct()) sb.Append(char.ConvertFromUtf32((int)u));
            return sb.ToString();
        }
    }
}
