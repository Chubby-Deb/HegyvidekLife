using HL.Game.Boot;
using NUnit.Framework;
using UnityEngine;

// No namespace: an assembly-wide set-up fixture for every test in HL.Tests.PlayMode.
/// <summary>Owner rule 2026-11-26: automated test runs make no sound.</summary>
[SetUpFixture]
public sealed class SilentTestRunPlayMode
{
    [OneTimeSetUp]
    public void Mute()
    {
        SettingsService.MuteAll = true;
        AudioListener.volume = 0f;
        AudioListener.pause = true;
    }

    [OneTimeTearDown]
    public void Unmute()
    {
        SettingsService.MuteAll = false;
        AudioListener.pause = false;
        AudioListener.volume = 1f;
    }
}
