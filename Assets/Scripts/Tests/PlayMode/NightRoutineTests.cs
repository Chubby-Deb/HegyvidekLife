using System.Collections;
using System.Collections.Generic;
using System.IO;
using HL.Contracts;
using HL.Game.Boot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode
{
    /// <summary>
    /// AC10 "neighbours go home at night" (review round 1, M9 finding 3). The game runs through the evening and past the
    /// latest neighbour bedtime (23:45) with the real routines and NavMesh walking; at 01:00 every neighbour must be
    /// away (behind a door). The <see cref="PlaytestTelemetry"/> night fields (away at 23:00) go to Logs/night.json.
    /// </summary>
    [TestFixture]
    [Category("Smoke")]
    public sealed class NightRoutineTests
    {
        /// <summary>Hour the run is jumped to before it plays in real time (before the earliest bedtime, 20:30).</summary>
        private const float StartHour = 20f;
        /// <summary>Hour of the next day when everyone must be in: 75 game minutes after the latest bedtime (23:45).</summary>
        private const float CheckHour = 1f;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest]
        [Timeout(420000)]
        public IEnumerator NeighboursGoHomeAtNight()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IClock clock = GameTestUtil.Get<IClock>();
            IResidentRegistry registry = GameTestUtil.Get<IResidentRegistry>();
            Assert.IsNotNull(clock);
            Assert.IsNotNull(registry);

            GameTestUtil.AdvanceClockTo(StartHour);
            yield return GameTestUtil.Frames(3);
            int startDay = clock.Day;

            PlaytestTelemetry telemetry = GameBootstrap.Active.gameObject.AddComponent<PlaytestTelemetry>();
            telemetry.Begin();
            Assert.IsTrue(telemetry.IsRecording, "telemetry did not start");

            // 5 game hours at Ultra (about 4 game minutes per real second) with generous slack for slow frames.
            yield return GameTestUtil.RunUntil(() => clock.Day > startDay && clock.HourOfDay >= CheckHour, GameSpeed.Ultra, 360f);
            bool reached = GameTestUtil.WaitResult;
            clock.SetSpeed(GameSpeed.Normal);

            PlaytestReport report = telemetry.Finish();
            string path = Path.Combine(GameTestUtil.LogsDirectory, "night.json");
            telemetry.Write(path);
            Assert.IsTrue(reached, "the clock did not reach Day " + (startDay + 1) + " " + CheckHour + ":00 in time (" + report.EndClock + ")");
            Assert.IsTrue(report.ReachedNight23, "telemetry did not record the 23:00 night check");

            var outside = new List<string>();
            int neighbours = 0;
            IReadOnlyList<IResident> all = registry.All;
            for (int i = 0; i < all.Count; i++)
            {
                IResident r = all[i];
                if (r.IsHousehold) continue;
                neighbours++;
                if (!r.IsAway)
                    outside.Add(r.FullName + " (id " + r.Id + ") at " + (r.HasPosition ? r.Position.ToString("F1") : "?")
                        + ", queue " + r.Queue.Count + ", asleep " + r.IsAsleep);
            }
            HLLog.Info("night: " + neighbours + " neighbours, " + report.NeighboursOutAt23 + " still out at 23:00, "
                + outside.Count + " out at " + report.EndClock + " (" + path + ")");
            Assert.Greater(neighbours, 0, "no neighbours spawned");
            Assert.IsEmpty(outside, "neighbours still on the street at " + report.EndClock + " (AC10):\n" + string.Join("\n", outside.ToArray()));
        }
    }
}
