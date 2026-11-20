using HL.Contracts;
using HL.Core;
using NUnit.Framework;

namespace HL.Tests.EditMode.Core
{
    /// <summary>Spec 5.1/5.2: need decay rates, sleep, comfort, temperature curve and heat comfort.</summary>
    public class NeedsAndHeatTests
    {
        private const float Eps = 1e-3f;

        private static float[] Full()
        {
            var n = new float[GameConstants.NeedCount];
            for (int i = 0; i < n.Length; i++) n[i] = 100f;
            return n;
        }

        private static float[] Ones()
        {
            var f = new float[GameConstants.NeedCount];
            for (int i = 0; i < f.Length; i++) f[i] = 1f;
            return f;
        }

        [Test]
        public void BaseDecayRatesMatchSpec()
        {
            Assert.AreEqual(4.5f, NeedModel.BaseDecayPerHour(NeedType.Hunger), Eps);
            Assert.AreEqual(3.5f, NeedModel.BaseDecayPerHour(NeedType.Energy), Eps);
            Assert.AreEqual(3.0f, NeedModel.BaseDecayPerHour(NeedType.Social), Eps);
            Assert.AreEqual(4.0f, NeedModel.BaseDecayPerHour(NeedType.Fun), Eps);
            Assert.AreEqual(3.0f, NeedModel.BaseDecayPerHour(NeedType.Hygiene), Eps);
            Assert.AreEqual(5.0f, NeedModel.BaseDecayPerHour(NeedType.Comfort), Eps);
        }

        [Test]
        public void OneAwakeStandingHourDecaysEachNeedBySpecAmount()
        {
            float[] n = Full();
            NeedModel.ApplyPresent(n, Ones(), 60f, false, Posture.Standing, SunExposure.Indoors, 25f, true, false, false, 10f);
            Assert.AreEqual(100f - 4.5f, n[(int)NeedType.Hunger], Eps);
            Assert.AreEqual(100f - 3.5f, n[(int)NeedType.Energy], Eps);
            Assert.AreEqual(100f - 3.0f, n[(int)NeedType.Social], Eps);
            Assert.AreEqual(100f - 4.0f, n[(int)NeedType.Fun], Eps);
            Assert.AreEqual(100f - 3.0f, n[(int)NeedType.Hygiene], Eps);
            Assert.AreEqual(100f - 5.0f, n[(int)NeedType.Comfort], Eps);
            Assert.AreEqual(100f, n[(int)NeedType.Heat], Eps, "indoors heat stays full");
        }

        [Test]
        public void SittingRestoresComfortAt20PerHour()
        {
            float[] n = Full();
            n[(int)NeedType.Comfort] = 50f;
            NeedModel.ApplyPresent(n, Ones(), 60f, false, Posture.Sitting, SunExposure.Indoors, 25f, true, false, false, 10f);
            Assert.AreEqual(70f, n[(int)NeedType.Comfort], Eps);
        }

        [Test]
        public void SleepHalvesHungerDecayAndStopsOtherDecay()
        {
            float[] n = Full();
            NeedModel.ApplyPresent(n, Ones(), 60f, true, Posture.Lying, SunExposure.Indoors, 22f, false, false, false, 2f);
            Assert.AreEqual(100f - 2.25f, n[(int)NeedType.Hunger], Eps);
            Assert.AreEqual(100f, n[(int)NeedType.Energy], Eps);
            Assert.AreEqual(100f, n[(int)NeedType.Fun], Eps);
        }

        [Test]
        public void SleepInteractionRestoresEnergyAt12PerHour()
        {
            Simulation sim = CoreTestKit.NewSim();
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetAllNeeds(r, 90f);
            r.Needs[(int)NeedType.Energy] = 20f;
            SmartObject bed = CoreTestKit.AddObject(sim, SmartObjectKind.Bed, UnityEngine.Vector3.zero);
            r.SetEnvironment(SunExposure.Indoors, -1);
            CoreTestKit.StartUsing(sim, r, bed, InteractionIds.Sleep);
            Assert.IsTrue(r.IsAsleep);
            CoreTestKit.Run(sim, 60f);
            Assert.AreEqual(32f, r.GetNeed(NeedType.Energy), 0.05f);
        }

        [Test]
        public void TraitDecayFactorsApply()
        {
            Simulation sim = CoreTestKit.NewSim();
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetTraits(r, Trait.Chatty, Trait.Foodie);
            float[] n = Full();
            NeedModel.ApplyPresent(n, r.DecayFactors, 60f, false, Posture.Standing, SunExposure.Indoors, 25f, true, false, false, 10f);
            Assert.AreEqual(100f - 3.0f * 1.3f, n[(int)NeedType.Social], Eps, "Chatty: social ×1.3");
            Assert.AreEqual(100f - 4.5f * 1.15f, n[(int)NeedType.Hunger], Eps, "Foodie: hunger ×1.15");
            Assert.AreEqual(100f - 3.5f, n[(int)NeedType.Energy], Eps);
        }

        [Test]
        public void NeedsClampBetweenZeroAndHundred()
        {
            float[] n = Full();
            NeedModel.ApplyPresent(n, Ones(), 60f * 40f, false, Posture.Standing, SunExposure.Sun, 35f, true, false, false, 15f);
            for (int i = 0; i < n.Length; i++) Assert.That(n[i], Is.InRange(0f, 100f));
            Assert.AreEqual(0f, n[(int)NeedType.Hunger], Eps);
            NeedModel.Add(n, NeedType.Fun, 500f);
            Assert.AreEqual(100f, n[(int)NeedType.Fun], Eps);
        }

        [Test]
        public void TemperatureCurveHitsMinAt5AndMaxAt15()
        {
            Assert.AreEqual(21f, HeatMath.TemperatureAt(5f), 0.01f);
            Assert.AreEqual(35f, HeatMath.TemperatureAt(15f), 0.01f);
            Assert.AreEqual(28f, HeatMath.TemperatureAt(10f), 0.01f, "half way up at 10:00");
            for (float h = 0f; h < 24f; h += 0.25f) Assert.That(HeatMath.TemperatureAt(h), Is.InRange(20.99f, 35.01f));
        }

        [Test]
        public void TemperatureCurveIsSmoothAndContinuousAcrossMidnight()
        {
            Assert.AreEqual(HeatMath.TemperatureAt(23.999f), HeatMath.TemperatureAt(0f), 0.01f);
            Assert.AreEqual(HeatMath.TemperatureAt(24f), HeatMath.TemperatureAt(0f), 1e-4f);
            for (float h = 0f; h < 24f; h += 0.1f)
                Assert.Less(UnityEngine.Mathf.Abs(HeatMath.TemperatureAt(h + 0.1f) - HeatMath.TemperatureAt(h)), 0.35f);
            Assert.Greater(HeatMath.TemperatureAt(12f), HeatMath.TemperatureAt(8f), "warming in the morning");
            Assert.Greater(HeatMath.TemperatureAt(18f), HeatMath.TemperatureAt(22f), "cooling in the evening");
        }

        [Test]
        public void SunIsUpBetweenSunriseAndSunset()
        {
            Assert.IsFalse(HeatMath.IsSunUp(3f));
            Assert.IsTrue(HeatMath.IsSunUp(8f));
            Assert.IsTrue(HeatMath.IsSunUp(15f));
            Assert.IsFalse(HeatMath.IsSunUp(22f));
            Assert.AreEqual(1f, HeatMath.Daylight01(13f), Eps);
            Assert.AreEqual(0f, HeatMath.Daylight01(1f), Eps);
        }

        [Test]
        public void HeatRatesMatchSpecFormulas()
        {
            Assert.AreEqual(-0.09f * 11f, HeatMath.HeatRatePerMinute(SunExposure.Sun, 35f, true, false), Eps);
            Assert.AreEqual(-0.09f * 11f * 1.5f, HeatMath.HeatRatePerMinute(SunExposure.Sun, 35f, true, true), Eps, "Heat-sensitive ×1.5");
            Assert.AreEqual(0f, HeatMath.HeatRatePerMinute(SunExposure.Sun, 23f, true, false), Eps, "no loss at or below 24 °C");
            Assert.AreEqual(0.35f, HeatMath.HeatRatePerMinute(SunExposure.Shade, 28f, true, false), Eps);
            Assert.AreEqual(0.15f, HeatMath.HeatRatePerMinute(SunExposure.Shade, 33f, true, false), Eps);
            Assert.AreEqual(1.0f, HeatMath.HeatRatePerMinute(SunExposure.Indoors, 35f, true, false), Eps);
            Assert.AreEqual(0.35f, HeatMath.HeatRatePerMinute(SunExposure.Sun, 25f, false, false), Eps, "after sunset 'sun' counts as shade");
        }

        [Test]
        public void HeatFallsInSunAt35AndRecoversInShadeAndIndoors()
        {
            Simulation sim = CoreTestKit.NewSim();
            Resident r = CoreTestKit.R(sim, 1);
            r.SetEnvironment(SunExposure.Indoors, -1);
            CoreTestKit.RunUntilHour(sim, 14.9f);
            CoreTestKit.SetAllNeeds(r, 95f);
            r.Needs[(int)NeedType.Heat] = 100f;

            r.SetEnvironment(SunExposure.Sun, -1);
            CoreTestKit.Run(sim, 10f);
            float afterSun = r.GetNeed(NeedType.Heat);
            Assert.AreEqual(100f - 9.9f, afterSun, 0.1f, "≈ −0.99/min in sun at 35 °C");
            Assert.AreEqual(35f, sim.Weather.TemperatureC, 0.05f);

            r.SetEnvironment(SunExposure.Shade, -1);
            CoreTestKit.Run(sim, 10f);
            float afterShade = r.GetNeed(NeedType.Heat);
            Assert.AreEqual(afterSun + 1.5f, afterShade, 0.05f, "+0.15/min in shade above 30 °C");

            r.SetEnvironment(SunExposure.Indoors, -1);
            CoreTestKit.Run(sim, 5f);
            Assert.AreEqual(afterShade + 5f, r.GetNeed(NeedType.Heat), 0.05f, "+1/min indoors");
        }

        [Test]
        public void HeatSensitiveResidentOverheatsFaster()
        {
            Simulation sim = CoreTestKit.NewSim();
            Resident a = CoreTestKit.R(sim, 1), b = CoreTestKit.R(sim, 2);
            CoreTestKit.SetTraits(a, Trait.Neat);
            CoreTestKit.SetTraits(b, Trait.HeatSensitive);
            CoreTestKit.RunUntilHour(sim, 15f);
            a.Needs[(int)NeedType.Heat] = 100f; b.Needs[(int)NeedType.Heat] = 100f;
            a.SetEnvironment(SunExposure.Sun, -1); b.SetEnvironment(SunExposure.Sun, -1);
            CoreTestKit.Run(sim, 20f);
            float lossA = 100f - a.GetNeed(NeedType.Heat), lossB = 100f - b.GetNeed(NeedType.Heat);
            Assert.AreEqual(1.5f, lossB / lossA, 0.01f);
        }

        [Test]
        public void ColdDrinkGivesTwentyFiveHeat()
        {
            Simulation sim = CoreTestKit.NewSim();
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetAllNeeds(r, 90f);
            r.Needs[(int)NeedType.Heat] = 40f;
            r.SetEnvironment(SunExposure.Shade, -1);
            sim.Tick(0.0001f); // keep the clock at 08:00 (21–28 °C: shade +0.35/min)
            SmartObject fridge = CoreTestKit.AddObject(sim, SmartObjectKind.Fridge, UnityEngine.Vector3.zero);
            CoreTestKit.StartUsing(sim, r, fridge, InteractionIds.ColdDrink);
            CoreTestKit.Run(sim, 5f);
            Assert.AreEqual(40f + 25f + 0.35f * 5f, r.GetNeed(NeedType.Heat), 0.1f);
            Assert.IsNotNull(r.FindMoodlet(MoodletId.Refreshed));
        }
    }
}
