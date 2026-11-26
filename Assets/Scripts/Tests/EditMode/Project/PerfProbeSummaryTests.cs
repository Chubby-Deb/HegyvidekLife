using System.Collections.Generic;
using HL.Game.Boot;
using NUnit.Framework;

namespace HL.Tests.EditMode.Project
{
    /// <summary>
    /// Review round 1 (M9 finding 1): the built player's perf probe turns frame times into the spec 6 fps budget check.
    /// </summary>
    public sealed class PerfProbeSummaryTests
    {
        [Test]
        public void AverageAndOnePercentLowFromFrameTimes()
        {
            var times = new List<float>();
            for (int i = 0; i < 198; i++) times.Add(0.02f); // 50 fps
            times.Add(0.1f);
            times.Add(0.08f);
            float total = 0f;
            foreach (float t in times) total += t;
            var pose = new PlayerSmokeCheck.PerfPose { TargetFps = PlayerSmokeCheck.StreetFpsTarget };
            PlayerSmokeCheck.Summarise(pose, times, total, 12f, 8f);
            Assert.AreEqual(200, pose.Frames);
            Assert.AreEqual(200f / total, pose.AvgFps, 1e-3f);
            // 1 % of 200 frames = the 2 slowest: (100 + 80) / 2 ms.
            Assert.AreEqual(90f, pose.OnePercentLowMs, 1e-3f);
            Assert.AreEqual(1000f / 90f, pose.OnePercentLowFps, 1e-3f);
            Assert.AreEqual(100f, pose.WorstFrameMs, 1e-3f);
            Assert.AreEqual(12f, pose.AvgGpuMs);
            Assert.IsTrue(pose.Pass);
        }

        [Test]
        public void BelowTargetFails()
        {
            var times = new List<float> { 0.05f, 0.05f, 0.05f, 0.05f }; // 20 fps
            var pose = new PlayerSmokeCheck.PerfPose { TargetFps = PlayerSmokeCheck.HomeFpsTarget };
            PlayerSmokeCheck.Summarise(pose, times, 0.2f, -1f, -1f);
            Assert.AreEqual(20f, pose.AvgFps, 1e-3f);
            Assert.IsFalse(pose.Pass);
        }

        [Test]
        public void NoFramesFails()
        {
            var pose = new PlayerSmokeCheck.PerfPose { TargetFps = 30f };
            PlayerSmokeCheck.Summarise(pose, new List<float>(), 0f, -1f, -1f);
            Assert.IsFalse(pose.Pass);
            Assert.AreEqual(0f, pose.AvgFps);
        }
    }
}
