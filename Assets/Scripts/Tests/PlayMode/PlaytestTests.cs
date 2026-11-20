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
                + report.AverageFps.ToString("0.0") + " fps, " + report.ConversationsStarted + " conversations, "
                + report.ErrorCount + " errors");

            Assert.IsTrue(completed, "only " + report.GameMinutes.ToString("0") + " of " + (hours * 60f) + " game minutes ran within " + timeout + " s");
            Assert.IsNotNull(report.Residents);
            Assert.GreaterOrEqual(report.Residents.Length, GameConstants.HouseholdCount + 10, "resident telemetry is missing");
            Assert.AreEqual(0, report.ErrorCount, "errors were logged during the playtest:\n" + string.Join("\n", report.Errors));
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
