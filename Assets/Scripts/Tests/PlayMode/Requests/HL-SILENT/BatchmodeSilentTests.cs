using System.Collections;
using HL.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode.Requests.Silent
{
    /// <summary>
    /// Owner standing rule (2026-11-26): automated batchmode test runs must be silent. Build's [SetUpFixture] mutes
    /// AudioListener for the test assemblies; this proves it holds while a game is running under -batchmode.
    /// In the editor with a window (not batchmode) the test is skipped, so a person playing is never muted by it.
    /// </summary>
    [TestFixture]
    [Category("Silent")]
    public sealed class BatchmodeSilentTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator UnderBatchmode_AudioIsMutedWhileTheGameRuns()
        {
            if (!Application.isBatchMode) Assert.Ignore("not running under -batchmode: the silent rule applies to automated runs only");
            yield return GameTestUtil.LoadAndStartNewGame();
            yield return GameTestUtil.Frames(30);
            Assert.IsTrue(AudioListener.pause || Mathf.Approximately(AudioListener.volume, 0f),
                "batchmode run is audible: AudioListener.volume = " + AudioListener.volume + ", pause = " + AudioListener.pause);
            yield return GameTestUtil.RunGameMinutes(10f, GameSpeed.Ultra, 20f);
            Assert.IsTrue(AudioListener.pause || Mathf.Approximately(AudioListener.volume, 0f), "the game un-muted audio while running (e.g. a volume setting applied at start)");
        }
    }
}
