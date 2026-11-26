using System.Collections;
using HL.Game.Boot;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode
{
    /// <summary>Owner rule 2026-11-26: a batchmode test run is silent, also after the game applies the player's settings.</summary>
    public sealed class SilentRunTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AudioIsMutedAfterTheGameStarts()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            Assert.IsTrue(SettingsService.Silent, "test runs must be silent");
            Assert.AreEqual(0f, AudioListener.volume, "the master volume was applied over the mute");
            Assert.IsTrue(AudioListener.pause, "audio is not paused");
            if (Application.isBatchMode)
            {
                SettingsService.MuteAll = false;
                try { Assert.IsTrue(SettingsService.Silent, "-batchmode alone must mute the game"); }
                finally { SettingsService.MuteAll = true; }
            }
        }
    }
}
