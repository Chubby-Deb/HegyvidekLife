using HL.Game.Boot;
using NUnit.Framework;

namespace HL.Tests.EditMode
{
    /// <summary>WIN-1: the school-PC quality preset is chosen on Windows integrated GPUs or by flag, never on the Mac by itself.</summary>
    public sealed class QualityPickerTests
    {
        private const int Full = 5;

        [Test]
        public void WindowsIntegratedGpu_GetsTheSchoolLevel()
        {
            Assert.AreEqual(QualityPicker.SchoolLevel, QualityPicker.Choose(new string[0], true, "Intel(R) UHD Graphics 620", 128, Full));
            Assert.AreEqual(QualityPicker.SchoolLevel, QualityPicker.Choose(new string[0], true, "AMD Radeon(TM) Graphics", 512, Full));
        }

        [Test]
        public void WindowsDedicatedGpu_KeepsThePlatformDefault()
        {
            Assert.AreEqual(Full, QualityPicker.Choose(new string[0], true, "NVIDIA GeForce GTX 1650", 4096, Full));
        }

        [Test]
        public void Mac_KeepsThePlatformDefaultWithoutTheFlag()
        {
            Assert.AreEqual(Full, QualityPicker.Choose(new string[0], false, "Apple M1", 5461, Full));
            Assert.AreEqual(Full, QualityPicker.Choose(null, false, "Intel Iris Plus", 1536, Full));
        }

        [Test]
        public void Flag_OverridesTheDetection()
        {
            Assert.AreEqual(QualityPicker.SchoolLevel, QualityPicker.Choose(new[] { "game.exe", "-quality", "school" }, false, "Apple M1", 5461, Full));
            Assert.AreEqual(Full, QualityPicker.Choose(new[] { "game.exe", "-Quality", "FULL" }, true, "Intel(R) UHD Graphics", 128, Full));
        }
    }
}
