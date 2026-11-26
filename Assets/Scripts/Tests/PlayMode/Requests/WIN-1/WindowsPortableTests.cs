using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HL.Contracts;
using HL.Game.Boot;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode.Requests.Win1
{
    /// <summary>
    /// WIN-1 (Windows x64 portable build for school PCs). Everything that can be proven in the Mac editor: boot to the street
    /// at 720p and 1080p, a compressed 90-minute session, save/load in a folder with Hungarian letters and spaces, a frame
    /// budget on the lowest quality preset, and Hungarian letters in every visible text. What needs a real Windows PC is in
    /// team/test-design/WIN-1.md (owner checklist). Tolerances are test tolerances, not card facts; the 30 fps street budget is docs/GAME_SPEC.md section 6.
    /// </summary>
    [TestFixture]
    [Category("Win1")]
    public sealed class WindowsPortableTests
    {
        private const float StreetBudgetFps = 30f;           // spec 6, street view
        private const float SoakGameMinutes = 90f * 60f;     // 90 real minutes at Normal speed = 5,400 game minutes (1 game minute = 1 real second at speed 1)
        private const int SoakSamples = 10;
        private const float MemoryGrowthTolerance = 1.25f;   // last third of the samples vs the first third
        private const long MemoryGrowthSlackBytes = 64L * 1024 * 1024;
        private const float ObjectGrowthTolerance = 1.25f;

        private int savedQuality, savedVSync, savedTargetFps;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

        // ------------------------------------------------------------------ boots to the street

        [UnityTest, Timeout(300000)]
        public IEnumerator Boot_ReachesTheStreetAndRendersAtBoth_SchoolResolutions()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            Assert.AreEqual(GamePhase.Playing, GameTestUtil.Get<IGameFlow>().Phase);
            Assert.AreEqual(0, GameBootstrap.Active.Runner.FailedTicks, "simulation ticks threw exceptions");
            Camera cam = GameTestUtil.Get<ICameraRig>().Camera;
            GameTestUtil.Get<IHomeService>().SetHomeView(false);
            yield return GameTestUtil.Frames(10);

            foreach (Vector2Int res in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080) })
            {
                RenderTexture rt = new RenderTexture(res.x, res.y, 24);
                RenderTexture prevTarget = cam.targetTexture, prevActive = RenderTexture.active;
                Texture2D tex = new Texture2D(res.x, res.y, TextureFormat.RGB24, false);
                try
                {
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, res.x, res.y), 0, 0);
                    Color32[] px = tex.GetPixels32();
                    double sum = 0, sum2 = 0;
                    for (int i = 0; i < px.Length; i += 7)
                    {
                        double l = (px[i].r + px[i].g + px[i].b) / (3.0 * 255.0);
                        sum += l; sum2 += l * l;
                    }
                    int n = (px.Length + 6) / 7;
                    double mean = sum / n, variance = sum2 / n - mean * mean;
                    Assert.Greater(mean, 0.02, res + ": the street image is black");
                    Assert.Greater(variance, 0.0005, res + ": the street image is one flat colour");
                }
                finally
                {
                    cam.targetTexture = prevTarget; RenderTexture.active = prevActive;
                    UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
                }
            }
        }

        // ------------------------------------------------------------------ compressed 90-minute soak

        [UnityTest, Timeout(1500000), Category("LongRun")]
        public IEnumerator Soak_NinetyMinuteSession_NoErrorsAndMemoryStays_Flat()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IResidentRegistry registry = GameTestUtil.Get<IResidentRegistry>();
            IClock clock = GameTestUtil.Get<IClock>();
            int household = registry.Household.Count;
            yield return GameTestUtil.Frames(30);
            int objectsAtStart = UnityEngine.Object.FindObjectsByType<Transform>().Length;

            var memory = new List<long>();
            var objects = new List<int>();
            for (int i = 0; i < SoakSamples; i++)
            {
                yield return GameTestUtil.RunGameMinutes(SoakGameMinutes / SoakSamples, GameSpeed.Ultra, 240f);
                Assert.IsTrue(GameTestUtil.WaitResult, "the clock stalled in soak slice " + (i + 1) + " of " + SoakSamples);
                GC.Collect();
                yield return null;
                memory.Add(Profiler.GetTotalAllocatedMemoryLong());
                objects.Add(UnityEngine.Object.FindObjectsByType<Transform>().Length);
                Assert.AreEqual(0, GameBootstrap.Active.Runner.FailedTicks, "simulation ticks threw exceptions in slice " + (i + 1));
            }
            Assert.GreaterOrEqual(clock.TotalMinutes, SoakGameMinutes, "the soak did not cover 90 session minutes");
            Assert.AreEqual(household, registry.Household.Count, "household size changed during the session");

            int third = SoakSamples / 3;
            double first = memory.Take(third).Average(), last = memory.Skip(SoakSamples - third).Average();
            Assert.LessOrEqual(last, first * MemoryGrowthTolerance + MemoryGrowthSlackBytes,
                "memory grew from " + (first / 1048576.0).ToString("0") + " MB to " + (last / 1048576.0).ToString("0") + " MB over the session: " + string.Join(", ", memory.Select(m => (m / 1048576).ToString()).ToArray()) + " MB");
            Assert.LessOrEqual(objects.Last(), objectsAtStart * ObjectGrowthTolerance + 50, "scene objects leaked: " + objectsAtStart + " → " + objects.Last());
        }

        // ------------------------------------------------------------------ save and load in a hostile folder

        [UnityTest, Timeout(300000)]
        public IEnumerator SaveLoad_RoundTripInAFolderWithHungarianLettersAndSpaces()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            string folder = Path.Combine(Application.temporaryCachePath, "hl mentés őű árvíztűrő tükörfúrógép");
            SaveLoadService.DirectoryOverride = folder;
            try
            {
                yield return GameTestUtil.RunGameMinutes(30f, GameSpeed.Ultra, 30f);
                GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Paused);
                yield return null;
                ISaveService saves = GameTestUtil.Get<ISaveService>();
                IEconomy economy = GameTestUtil.Get<IEconomy>();
                IResidentRegistry registry = GameTestUtil.Get<IResidentRegistry>();
                IClock clock = GameTestUtil.Get<IClock>();
                Assert.IsTrue(economy.TrySpend(4321, "test"));
                int day = clock.Day, money = economy.Money;
                string[] names = registry.Household.Select(r => r.FullName).ToArray();

                const string slot = "mentes_1"; // slot names are ASCII by design (SaveLoadService.IsValidSlot); the folder carries the Hungarian letters
                Assert.IsTrue(saves.Save(slot), "Save failed in " + folder);
                Assert.IsTrue(saves.HasSave(slot));
                string path = SaveLoadService.PathFor(slot);
                byte[] bytes = File.ReadAllBytes(path);
                Assert.IsFalse(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "the save starts with a byte-order mark");
                string text = Encoding.UTF8.GetString(bytes);
                Assert.IsFalse(text.Contains("/Users/") || text.Contains(Application.temporaryCachePath), "the save contains an absolute path of this machine");
                Assert.IsEmpty(Directory.GetFiles(folder, "*.tmp"), "a .tmp file was left behind");

                economy.TrySpend(1000, "test");
                Assert.IsTrue(saves.Load(slot), "Load failed");
                Assert.AreEqual(day, clock.Day);
                Assert.AreEqual(money, economy.Money);
                CollectionAssert.AreEqual(names, registry.Household.Select(r => r.FullName).ToArray(), "household names (Hungarian letters) changed through the save");
            }
            finally { SaveLoadService.DirectoryOverride = null; try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch (Exception) { } }
        }

        // ------------------------------------------------------------------ frame budget on the lowest preset

        [UnityTest, Timeout(300000), Category("Win1Perf")]
        public IEnumerator Perf_LowestQualityPreset_MeetsTheStreetFrameBudget_EditorProxy()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            GameTestUtil.Get<IHomeService>().SetHomeView(false);
            IWorldData world = GameTestUtil.Get<IWorldData>();
            savedQuality = QualitySettings.GetQualityLevel(); savedVSync = QualitySettings.vSyncCount; savedTargetFps = Application.targetFrameRate;
            try
            {
                QualitySettings.SetQualityLevel(0, true);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                GameTestUtil.Get<ICameraRig>().SetPose(world.PointOnStreet(world.StreetLength * 0.5f), 0f, 35f, 60f);
                GameTestUtil.Get<IClock>().SetSpeed(GameSpeed.Normal);
                yield return GameTestUtil.Frames(60); // warm-up
                var frames = new List<float>();
                for (int i = 0; i < 300; i++) { yield return null; frames.Add(Time.unscaledDeltaTime); }
                float avg = 1f / frames.Average();
                frames.Sort();
                float low1 = 1f / frames[(int)(frames.Count * 0.99f)];
                Debug.Log("[WIN-1] lowest preset street view: avg " + avg.ToString("0") + " fps, 1% low " + low1.ToString("0") + " fps (editor, this machine)");
                Assert.GreaterOrEqual(avg, StreetBudgetFps, "average fps on the lowest preset (editor proxy; the real figure needs the school PC)");
            }
            finally
            {
                QualitySettings.SetQualityLevel(savedQuality, true); QualitySettings.vSyncCount = savedVSync; Application.targetFrameRate = savedTargetFps;
            }
        }

        // ------------------------------------------------------------------ Hungarian letters in the visible UI

        [UnityTest, Timeout(300000)]
        public IEnumerator Ui_EveryVisibleTextHasAGlyphForEachOfItsLetters()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            yield return GameTestUtil.Frames(30);
            var problems = new List<string>();
            int checkedTexts = 0;
            foreach (TMP_Text t in UnityEngine.Object.FindObjectsByType<TMP_Text>())
            {
                if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text) || t.font == null) continue;
                checkedTexts++;
                uint[] missing;
                string plain = System.Text.RegularExpressions.Regex.Replace(t.text, "<[^>]+>", string.Empty);
                if (!t.font.HasCharacters(plain, out missing, true, false))
                    problems.Add(t.name + ": missing '" + Show(missing) + "' in \"" + (plain.Length > 40 ? plain.Substring(0, 40) : plain) + "\"");
            }
            Assert.Greater(checkedTexts, 0, "no visible text found to check");
            Assert.IsEmpty(problems, "letters without a glyph (they would show as boxes):\n" + string.Join("\n", problems.Take(15).ToArray()));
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
