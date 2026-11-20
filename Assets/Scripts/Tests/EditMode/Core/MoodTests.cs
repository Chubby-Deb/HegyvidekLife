using System.Collections.Generic;
using HL.Contracts;
using HL.Core;
using NUnit.Framework;

namespace HL.Tests.EditMode.Core
{
    /// <summary>Spec 5.2: mood maths, bands, dominant feeling, moodlets and their timers, conditional moodlets, thoughts.</summary>
    public class MoodTests
    {
        private static float[] Needs(float v)
        {
            var n = new float[GameConstants.NeedCount];
            for (int i = 0; i < n.Length; i++) n[i] = v;
            return n;
        }

        [Test]
        public void NeedMoodMapsWeightedAverageToMinus100To100()
        {
            Assert.AreEqual(100f, MoodModel.NeedMood(Needs(100f)), 1e-3f);
            Assert.AreEqual(-100f, MoodModel.NeedMood(Needs(0f)), 1e-3f);
            Assert.AreEqual(0f, MoodModel.NeedMood(Needs(50f)), 1e-3f);
        }

        [Test]
        public void MoodWeightsMatchSpec()
        {
            Assert.AreEqual(1.2f, MoodModel.Weight(NeedType.Energy), 1e-4f);
            Assert.AreEqual(1.2f, MoodModel.Weight(NeedType.Hunger), 1e-4f);
            Assert.AreEqual(1.3f, MoodModel.Weight(NeedType.Heat), 1e-4f);
            Assert.AreEqual(0.8f, MoodModel.Weight(NeedType.Hygiene), 1e-4f);
            Assert.AreEqual(1.0f, MoodModel.Weight(NeedType.Fun), 1e-4f);
            Assert.AreEqual(1.0f, MoodModel.Weight(NeedType.Social), 1e-4f);
            Assert.AreEqual(0.7f, MoodModel.Weight(NeedType.Comfort), 1e-4f);
            // heat weighs more than comfort: dropping heat by 20 hurts more than dropping comfort by 20
            float[] a = Needs(80f), b = Needs(80f);
            a[(int)NeedType.Heat] = 60f;
            b[(int)NeedType.Comfort] = 60f;
            Assert.Less(MoodModel.NeedMood(a), MoodModel.NeedMood(b));
        }

        [Test]
        public void MoodStateThresholds()
        {
            Assert.AreEqual(MoodState.Delighted, GameConstants.MoodStateFor(60f));
            Assert.AreEqual(MoodState.Happy, GameConstants.MoodStateFor(59.9f));
            Assert.AreEqual(MoodState.Happy, GameConstants.MoodStateFor(25f));
            Assert.AreEqual(MoodState.Fine, GameConstants.MoodStateFor(24.9f));
            Assert.AreEqual(MoodState.Fine, GameConstants.MoodStateFor(-10f));
            Assert.AreEqual(MoodState.Uncomfortable, GameConstants.MoodStateFor(-10.1f));
            Assert.AreEqual(MoodState.Uncomfortable, GameConstants.MoodStateFor(-40f));
            Assert.AreEqual(MoodState.Miserable, GameConstants.MoodStateFor(-40.1f));
        }

        [Test]
        public void MoodletsAddToMoodAndEasyGoingSoftensNegatives()
        {
            var list = new List<Moodlet> { MoodletCatalog.Create(MoodletId.NiceChat), MoodletCatalog.Create(MoodletId.AwkwardChat) };
            Assert.AreEqual(10f - 8f, MoodModel.MoodletSum(list, false), 1e-3f);
            Assert.AreEqual(10f - 8f * 0.7f, MoodModel.MoodletSum(list, true), 1e-3f);
            Assert.AreEqual(2f, MoodModel.Mood(Needs(50f), list, false, false), 1e-3f);
            Assert.AreEqual(100f, MoodModel.Mood(Needs(100f), list, false, true), 1e-3f, "clamped at 100");
        }

        [Test]
        public void ResidentMoodStateFollowsNeeds()
        {
            Simulation sim = CoreTestKit.NewSim();
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetTraits(r, Trait.Neat);
            CoreTestKit.SetAllNeeds(r, 95f);
            Assert.AreEqual(MoodState.Delighted, r.MoodState);
            CoreTestKit.SetAllNeeds(r, 50f);
            Assert.AreEqual(MoodState.Fine, r.MoodState);
            CoreTestKit.SetAllNeeds(r, 5f);
            Assert.AreEqual(MoodState.Miserable, r.MoodState);
        }

        [Test]
        public void MoodChangedPublishedWhenBandChanges()
        {
            var hub = new EventHub();
            Simulation sim = CoreTestKit.NewSim(hub);
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetTraits(r, Trait.Neat);
            CoreTestKit.SetAllNeeds(r, 95f);
            var seen = new List<MoodChanged>();
            hub.Subscribe<MoodChanged>(e => { if (e.ResidentId == r.Id) seen.Add(e); });
            r.SetNeed(NeedType.Hunger, 0f);
            r.SetNeed(NeedType.Energy, 0f);
            r.SetNeed(NeedType.Heat, 0f);
            Assert.IsNotEmpty(seen);
            Assert.AreEqual(MoodState.Delighted, seen[0].OldState);
        }

        [Test]
        public void DominantFeelingComesFromLowestNeedOrStrongestMoodlet()
        {
            float[] n = Needs(90f);
            n[(int)NeedType.Hunger] = 5f;
            var none = new List<Moodlet>();
            Assert.AreEqual(Feeling.Starving, MoodModel.Dominant(n, none));
            n[(int)NeedType.Hunger] = 90f;
            Assert.AreEqual(Feeling.Fine, MoodModel.Dominant(n, none));
            var list = new List<Moodlet> { MoodletCatalog.Create(MoodletId.NewFriend) };
            Assert.AreEqual(Feeling.Cheerful, MoodModel.Dominant(n, list));
            n[(int)NeedType.Social] = 0f; // strength 30 > 12
            Assert.AreEqual(Feeling.Lonely, MoodModel.Dominant(n, list));
        }

        [Test]
        public void TimedMoodletExpiresAfterItsDuration()
        {
            var hub = new EventHub();
            Simulation sim = CoreTestKit.NewSim(hub);
            Resident r = CoreTestKit.R(sim, 1);
            r.SetEnvironment(SunExposure.Indoors, -1);
            bool removed = false;
            hub.Subscribe<MoodletRemoved>(e => { if (e.ResidentId == r.Id && e.Id == MoodletId.NiceChat) removed = true; });
            r.AddMoodlet(MoodletId.NiceChat);
            Moodlet m = r.FindMoodlet(MoodletId.NiceChat);
            Assert.AreEqual(240f, m.TotalMinutes, 1e-3f, "Nice chat lasts 4 h");
            Assert.AreEqual(10, m.Value);
            CoreTestKit.Run(sim, 239f);
            Assert.IsNotNull(r.FindMoodlet(MoodletId.NiceChat));
            Assert.AreEqual(1f, r.FindMoodlet(MoodletId.NiceChat).RemainingMinutes, 0.01f);
            CoreTestKit.Run(sim, 2f);
            Assert.IsNull(r.FindMoodlet(MoodletId.NiceChat));
            Assert.IsTrue(removed);
        }

        [Test]
        public void AddingSameMoodletRefreshesInsteadOfStacking()
        {
            Simulation sim = CoreTestKit.NewSim();
            Resident r = CoreTestKit.R(sim, 1);
            r.AddMoodlet(MoodletId.GoodMeal);
            CoreTestKit.Run(sim, 60f);
            r.AddMoodlet(MoodletId.GoodMeal);
            int count = 0;
            for (int i = 0; i < r.Moodlets.Count; i++) if (r.Moodlets[i].Id == MoodletId.GoodMeal) count++;
            Assert.AreEqual(1, count);
            Assert.AreEqual(180f, r.FindMoodlet(MoodletId.GoodMeal).RemainingMinutes, 1e-3f);
        }

        [Test]
        public void SpecMoodletValues()
        {
            Assert.AreEqual(10, MoodletCatalog.Get(MoodletId.NiceChat).Value);
            Assert.AreEqual(-8, MoodletCatalog.Get(MoodletId.AwkwardChat).Value);
            Assert.AreEqual(180f, MoodletCatalog.Get(MoodletId.AwkwardChat).Minutes, 1e-3f);
            Assert.AreEqual(-15, MoodletCatalog.Get(MoodletId.Overheated).Value);
            Assert.AreEqual(6, MoodletCatalog.Get(MoodletId.CoolInTheShade).Value);
            Assert.AreEqual(10, MoodletCatalog.Get(MoodletId.WellRested).Value);
            Assert.AreEqual(8, MoodletCatalog.Get(MoodletId.GoodMeal).Value);
            Assert.AreEqual(12, MoodletCatalog.Get(MoodletId.NewFriend).Value);
            for (int i = 1; i < MoodletCatalog.Count; i++)
                Assert.IsFalse(string.IsNullOrEmpty(MoodletCatalog.Get((MoodletId)i).Name), "moodlet " + (MoodletId)i + " has a name");
        }

        [Test]
        public void OverheatedMoodletWhileHeatBelow25AndGoneAfter()
        {
            Simulation sim = CoreTestKit.NewSim();
            Resident r = CoreTestKit.R(sim, 1);
            r.SetEnvironment(SunExposure.Indoors, -1);
            r.Needs[(int)NeedType.Heat] = 10f;
            sim.Tick(0.5f);
            Moodlet m = r.FindMoodlet(MoodletId.Overheated);
            Assert.IsNotNull(m);
            Assert.AreEqual(-15, m.Value);
            CoreTestKit.Run(sim, 20f); // +1/min indoors → 30
            Assert.IsNull(r.FindMoodlet(MoodletId.Overheated));
        }

        [Test]
        public void CoolInTheShadeOnlyAbove30()
        {
            Simulation sim = CoreTestKit.NewSim();
            Resident r = CoreTestKit.R(sim, 1);
            r.SetEnvironment(SunExposure.Shade, -1);
            sim.Tick(1f); // 08:00 ≈ 24 °C
            Assert.IsNull(r.FindMoodlet(MoodletId.CoolInTheShade));
            r.SetEnvironment(SunExposure.Indoors, -1);
            CoreTestKit.RunUntilHour(sim, 14f);
            r.SetEnvironment(SunExposure.Shade, -1);
            sim.Tick(1f);
            Assert.IsNotNull(r.FindMoodlet(MoodletId.CoolInTheShade));
            r.SetEnvironment(SunExposure.Sun, -1);
            sim.Tick(1f);
            Assert.IsNull(r.FindMoodlet(MoodletId.CoolInTheShade));
        }

        [Test]
        public void LovelyRoomMoodletFollowsRoomDecor()
        {
            Simulation sim = CoreTestKit.NewSim();
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetTraits(r, Trait.Sporty);
            var input = new RoomDecorInput { AreaM2 = 20f, LightCount = 2 };
            input.ItemDecor.Add(5); input.ItemDecor.Add(5); input.ItemDecor.Add(4); input.ItemDecor.Add(6);
            sim.Decor.SetRoom(3, input); // 20 pts / 20 m² → 10 × 0.5 = 5, +1.5 two lights → 6.5
            r.SetEnvironment(SunExposure.Indoors, 3);
            sim.Tick(1f);
            Moodlet m = r.FindMoodlet(MoodletId.LovelyRoom);
            Assert.IsNotNull(m);
            Assert.AreEqual(6, m.Value);
            r.SetEnvironment(SunExposure.Shade, -1);
            sim.Tick(1f);
            Assert.IsNull(r.FindMoodlet(MoodletId.LovelyRoom));
        }

        [Test]
        public void ThoughtShownWhenNeedBelow30()
        {
            var hub = new EventHub();
            Simulation sim = CoreTestKit.NewSim(hub);
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetAllNeeds(r, 90f);
            r.SetEnvironment(SunExposure.Indoors, -1);
            r.Needs[(int)NeedType.Fun] = 10f;
            var thoughts = new List<ThoughtShown>();
            hub.Subscribe<ThoughtShown>(e => { if (e.ResidentId == r.Id) thoughts.Add(e); });
            CoreTestKit.Run(sim, 45f);
            Assert.IsNotEmpty(thoughts);
            Assert.AreEqual(NeedType.Fun, thoughts[0].Need);
        }
    }
}
