using System;
using System.Collections;
using System.Globalization;
using System.IO;
using HL.Contracts;
using HL.Game.Boot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode
{
    /// <summary>
    /// Playtest telemetry run (spec 3, category Playtest): a seeded new game runs for several game hours at speed 4 with
    /// autonomy on while <see cref="PlaytestTelemetry"/> records needs, moods, sun/shade time, conversations, actions,
    /// stuck or failed paths, fps and logged errors; the report is written to Logs/playtest.json. The number of game hours
    /// can be changed with the environment variable HL_PLAYTEST_HOURS (default 8).
    /// </summary>
    [TestFixture]
    [Category("Playtest")]
    public sealed class PlaytestTests
    {
        /// <summary>Default length of the run in game hours (8 h at speed 4 ≈ 2 real minutes).</summary>
        public const float DefaultHours = 8f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest]
        [Category("Playtest")]
        [Timeout(1800000)]
        public IEnumerator RunPlaytestAndWriteTelemetry()
        {
            float hours = Hours();
            yield return GameTestUtil.LoadAndStartNewGame(GameTestUtil.DefaultSeed);

            ISettingsService settings = GameTestUtil.Get<ISettingsService>();
            GameSettings s = settings.Current.Clone();
            s.HouseholdAutonomy = true;
            settings.Apply(s);

            PlaytestTelemetry telemetry = GameBootstrap.Active.gameObject.AddComponent<PlaytestTelemetry>();
            telemetry.Begin();
            Assert.IsTrue(telemetry.IsRecording, "telemetry did not start");

            // Real-time budget: the game hours at 4×, with generous slack for slow frames (Tick clamps at 0.1 s per frame).
            float timeout = hours * 60f / 4f * 3f + 60f;
            yield return GameTestUtil.RunGameMinutes(hours * 60f, GameSpeed.Ultra, timeout);
            bool completed = GameTestUtil.WaitResult;

            PlaytestReport report = telemetry.Finish();
            string path = Path.Combine(GameTestUtil.LogsDirectory, "playtest.json");
            Assert.IsTrue(telemetry.Write(path), "could not write " + path);
            HLLog.Info("playtest: " + report.GameMinutes.ToString("0") + " game minutes in " + report.RealSeconds.ToString("0") + " s, "
                + report.SimLoopFps.ToString("0.0") + " sim-loop fps (rendering " + (report.RenderingIncluded ? "included" : "NOT included, batch mode") + "), " + report.ConversationsStarted + " conversations, "
                + report.ErrorCount + " errors");

            Assert.IsTrue(completed, "only " + report.GameMinutes.ToString("0") + " of " + (hours * 60f) + " game minutes ran within " + timeout + " s");
            Assert.IsNotNull(report.Residents);
            Assert.GreaterOrEqual(report.Residents.Length, GameConstants.HouseholdCount + 10, "resident telemetry is missing");
            Assert.AreEqual(0, report.ErrorCount, "errors were logged during the playtest:\n" + string.Join("\n", report.Errors));
            // AC10 "no one gets stuck": scaled from the default 8-hour run (M3 request 2: more than 2 no_path failures fail)
            int allowed = Mathf.Max(2, Mathf.CeilToInt(2f * report.GameMinutes / 480f));
            foreach (var r in report.Residents)
            {
                Assert.LessOrEqual(r.StuckFailures, allowed, r.Name + " got stuck " + r.StuckFailures + " times");
                Assert.LessOrEqual(r.NoPathFailures, allowed, r.Name + " had " + r.NoPathFailures + " no_path failures: "
                    + (r.NoPathTargets != null ? string.Join(", ", r.NoPathTargets) : ""));
            }
        }

        private static float Hours()
        {
            string value = Environment.GetEnvironmentVariable("HL_PLAYTEST_HOURS");
            float hours;
            if (!string.IsNullOrEmpty(value) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out hours) && hours > 0f)
                return Mathf.Min(hours, 24f);
            return DefaultHours;
        }
    }
}
