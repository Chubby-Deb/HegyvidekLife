using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.ArchUu1
{
    /// <summary>
    /// ARCH-UU-1 guards (docs/requests/ARCH-UU-1-adopt-unity-utils.md, team/co-builder/ROLE.md): the shared code base is
    /// adammyhre/Unity-Utils, pinned to one commit; only HL.Game, HL.EditorTools and the Tests reference it; HL.Core stays pure;
    /// none of its Singleton classes is used. Category ArchUu1. Design: team/test-design/ARCH-UU-1.md.
    /// </summary>
    [TestFixture, Category("ArchUu1")]
    public class UnityUtilsAdoptionTests
    {
        private const string Package = "com.gitamend.unityutils";
        private const string PinnedSha = "a6416dda307ebfcd0243c58876a101af9a6e5d14";
        private const string AsmdefName = "UnityUtils";   // the package's own runtime assembly (ROLE.md)

        private static string Root { get { return Path.GetDirectoryName(Application.dataPath); } }

        private static string[] References(string asmdefRelative)
        {
            string text = File.ReadAllText(Path.Combine(Root, asmdefRelative));
            Match block = Regex.Match(text, "\"references\"\\s*:\\s*\\[(.*?)\\]", RegexOptions.Singleline);
            if (!block.Success) return new string[0];
            return Regex.Matches(block.Groups[1].Value, "\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
        }

        [Test]
        public void Manifest_PinsTheWholePackageToTheFullCommit()
        {
            string manifest = File.ReadAllText(Path.Combine(Root, "Packages/manifest.json"));
            Match m = Regex.Match(manifest, "\"" + Regex.Escape(Package) + "\"\\s*:\\s*\"([^\"]+)\"");
            Assert.IsTrue(m.Success, Package + " is not in Packages/manifest.json");
            Assert.AreEqual("https://github.com/adammyhre/Unity-Utils.git#" + PinnedSha, m.Groups[1].Value,
                "the package must be the whole repo at the pinned full commit (no tag, no branch, no ?path= subset)");
        }

        [Test]
        public void Manifest_HasNoOtherCopyOfTheLibrary()
        {
            string manifest = File.ReadAllText(Path.Combine(Root, "Packages/manifest.json"));
            Assert.AreEqual(1, Regex.Matches(manifest, "Unity-Utils", RegexOptions.IgnoreCase).Count, "one dependency line only");
        }

        [Test]
        public void HlCore_AndContracts_NeverReferenceUnityUtils()
        {
            foreach (string asmdef in new[] { "Assets/Scripts/Core/HL.Core.asmdef", "Assets/Scripts/Contracts/HL.Contracts.asmdef" })
            {
                string[] refs = References(asmdef);
                Assert.IsFalse(refs.Any(r => r.StartsWith(AsmdefName)), asmdef + " references " + string.Join(",", refs.Where(r => r.StartsWith(AsmdefName)).ToArray()) + ": the pure layers must not depend on the library");
                Assert.IsFalse(File.ReadAllText(Path.Combine(Root, asmdef)).Contains("GUID:"), asmdef + " uses a GUID reference: it could point at the library without showing its name");
            }
        }

        [Test]
        public void HlGame_EditorTools_AndBothTestAssemblies_ReferenceUnityUtils()
        {
            foreach (string asmdef in new[]
            {
                "Assets/Scripts/Game/HL.Game.asmdef", "Assets/Scripts/Editor/HL.EditorTools.asmdef",
                "Assets/Scripts/Tests/EditMode/HL.Tests.EditMode.asmdef", "Assets/Scripts/Tests/PlayMode/HL.Tests.PlayMode.asmdef",
            })
                CollectionAssert.Contains(References(asmdef), AsmdefName, asmdef);
        }

        [Test]
        public void NoSingletonOfTheLibrary_IsUsedAnywhereInAssetsScripts()
        {
            // the banned names are assembled here so that this file does not match itself
            string[] banned = { "Unity" + "Utils.Singleton", "Persistent" + "Singleton", "Regulator" + "Singleton" };
            var hits = new System.Collections.Generic.List<string>();
            foreach (string file in Directory.GetFiles(Path.Combine(Root, "Assets/Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                if (file.Replace('\\', '/').Contains("/Requests/ARCH-UU-1/")) continue;
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                    foreach (string b in banned)
                        if (lines[i].Contains(b)) hits.Add(file.Substring(Root.Length + 1) + ":" + (i + 1) + " uses " + b);
            }
            Assert.IsEmpty(hits, "the library's singleton base classes are not allowed (the project's own service registry is the one pattern):\n" + string.Join("\n", hits.Take(15).ToArray()));
        }

        [Test]
        public void NoClassDerivesFromTheLibrarysSingletonBase()
        {
            // 'class X : Singleton<X>' and the like, found by shape, in case the namespace was imported with a using
            var rx = new Regex(@":\s*(?:\w+\s*,\s*)*(?:Singleton|PersistentSingleton|RegulatorSingleton)\s*<", RegexOptions.Compiled);
            var hits = new System.Collections.Generic.List<string>();
            foreach (string file in Directory.GetFiles(Path.Combine(Root, "Assets/Scripts"), "*.cs", SearchOption.AllDirectories))
            {
                if (file.Replace('\\', '/').Contains("/Requests/ARCH-UU-1/")) continue;
                if (rx.IsMatch(File.ReadAllText(file))) hits.Add(file.Substring(Root.Length + 1));
            }
            Assert.IsEmpty(hits, string.Join("\n", hits.ToArray()));
        }
    }
}
