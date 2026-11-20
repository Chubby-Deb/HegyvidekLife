using System.Collections.Generic;
using HL.Contracts;
using HL.Core;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Core
{
    /// <summary>Spec 5.7 save model (Capture/Restore through JsonUtility) and determinism for a seed.</summary>
    public class SaveAndDeterminismTests
    {
        /// <summary>A small living world: residents placed on a line, a few street and home objects, autonomy on.</summary>
        private static Simulation World(int seed)
        {
            Simulation sim = CoreTestKit.NewSim(seed, 2, 6, true);
            List<Resident> all = sim.ResidentsImpl.AllList;
            for (int i = 0; i < all.Count; i++)
            {
                all[i].SetPosition(new Vector3(i * 3f, 0f, 0f), 0f);
                all[i].SetEnvironment(i < 2 ? SunExposure.Indoors : SunExposure.Sun, i < 2 ? 1 : -1);
            }
            CoreTestKit.AddObject(sim, SmartObjectKind.Bench, new Vector3(4f, 0f, 2f), SunExposure.Sun, 2);
            CoreTestKit.AddObject(sim, SmartObjectKind.TramShelter, new Vector3(12f, 0f, 2f), SunExposure.Shade, 3);
            CoreTestKit.AddObject(sim, SmartObjectKind.CafeTable, new Vector3(18f, 0f, 2f), SunExposure.Shade, 2);
            CoreTestKit.AddObject(sim, SmartObjectKind.Fridge, new Vector3(1f, 0f, 1f), SunExposure.Indoors, 1, 1);
            CoreTestKit.AddObject(sim, SmartObjectKind.Sofa, new Vector3(2f, 0f, 1f), SunExposure.Indoors, 2, 1);
            return sim;
        }

        /// <summary>Plays M3 roughly: every queued action starts at once and use/social actions begin performing on arrival.</summary>
        private static void Drive(Simulation sim, float minutes)
        {
            List<Resident> all = sim.ResidentsImpl.AllList;
            for (float t = 0f; t < minutes; t += 1f)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    Resident r = all[i];
                    ActionItem item = r.CurrentAction ?? r.BeginNextAction();
                    if (item == null || item.State != ActionState.Moving) continue;
                    switch (item.Request.Kind)
                    {
                        case ActionKind.UseObject:
                        {
                            SmartObject so = sim.SmartObjects.Get(item.Request.SmartObjectId);
                            if (so == null) { r.FailCurrentAction(FailReasons.TargetGone); break; }
                            if (so.ReserveSlot(r.Id, r.Position) < 0) { r.FailCurrentAction(FailReasons.Occupied); break; }
                            r.BeginPerforming();
                            break;
                        }
                        case ActionKind.Social:
                        {
                            Resident target = sim.ResidentsImpl.Find(item.Request.TargetResidentId);
                            if (target == null) { r.FailCurrentAction(FailReasons.TargetGone); break; }
                            r.SetPosition(target.Position + new Vector3(1f, 0f, 0f), 0f);
                            int cid;
                            SocialStartResult res = sim.Conversations.TryStart(r.Id, target.Id, item.Request.Social, out cid);
                            if (res == SocialStartResult.Started || res == SocialStartResult.Joined) r.BeginPerforming();
                            else r.FailCurrentAction(FailReasons.TargetBusy);
                            break;
                        }
                        default:
                            r.CompleteCurrentAction();
                            break;
                    }
                }
                sim.Tick(1f);
                // release slots of finished actions, like M3 does on ActionEnded
                IReadOnlyList<SmartObject> objects = sim.SmartObjects.All;
                for (int o = 0; o < objects.Count; o++)
                {
                    SmartSlot[] slots = objects[o].Slots;
                    for (int s = 0; s < slots.Length; s++)
                    {
                        int occ = slots[s].OccupantId;
                        if (occ == 0) continue;
                        Resident holder = sim.ResidentsImpl.Find(occ);
                        ActionItem cur = holder != null ? holder.CurrentAction : null;
                        if (cur == null || cur.Request.Kind != ActionKind.UseObject || cur.Request.SmartObjectId != objects[o].Id) slots[s].OccupantId = 0;
                    }
                }
            }
        }

        private static string Json(Simulation sim) { return JsonUtility.ToJson(sim.Capture()); }

        [Test]
        public void SameSeedSameHistory()
        {
            Simulation a = World(42), b = World(42);
            Drive(a, 300f);
            Drive(b, 300f);
            Assert.AreEqual(Json(a), Json(b));
        }

        [Test]
        public void DifferentSeedsDiffer()
        {
            Simulation a = World(1), b = World(2);
            Assert.AreNotEqual(Json(a), Json(b));
        }

        [Test]
        public void WorldIsAliveAfterSomeHours()
        {
            var hub = new EventHub();
            int speeches = 0, actionsDone = 0;
            hub.Subscribe<SpeechSpoken>(e => speeches++);
            hub.Subscribe<ActionEnded>(e => { if (e.Action.State == ActionState.Completed) actionsDone++; });
            Simulation sim = new Simulation(hub);
            sim.NewGame(new NewGameConfig { Seed = 42, HouseholdCount = 2, NeighbourCount = 6 });
            List<Resident> all = sim.ResidentsImpl.AllList;
            for (int i = 0; i < all.Count; i++) { all[i].SetPosition(new Vector3(i * 3f, 0f, 0f), 0f); all[i].SetEnvironment(SunExposure.Shade, -1); }
            CoreTestKit.AddObject(sim, SmartObjectKind.CafeTable, new Vector3(6f, 0f, 2f), SunExposure.Shade, 2);
            CoreTestKit.AddObject(sim, SmartObjectKind.Bench, new Vector3(9f, 0f, 2f), SunExposure.Shade, 2);
            Drive(sim, 360f);
            Assert.Greater(actionsDone, 5, "residents did things on their own");
            Assert.Greater(speeches, 3, "residents talked on their own");
            for (int i = 0; i < all.Count; i++)
                for (int n = 0; n < GameConstants.NeedCount; n++)
                    Assert.That(all[i].GetNeed((NeedType)n), Is.InRange(0f, 100f));
        }

        [Test]
        public void SaveRoundTripRestoresEverything()
        {
            Simulation a = World(7);
            Drive(a, 200f);
            Resident r1 = CoreTestKit.R(a, 1);
            r1.AddMoodlet(MoodletId.GoodMeal);
            a.Relationships.Add(1, 3, 17f);
            a.EconomyImpl.TrySpend(12345, "test");
            a.Clock.SetSpeed(GameSpeed.Fast);
            CoreTestKit.R(a, 5).SetAway(true);

            string json = Json(a);
            SimSave loaded = JsonUtility.FromJson<SimSave>(json);
            Simulation b = new Simulation(new EventHub());
            b.Restore(loaded);

            Assert.AreEqual(json, Json(b), "Capture after Restore equals the saved data");
            Assert.AreEqual(a.Clock.Day, b.Clock.Day);
            Assert.AreEqual(a.Clock.MinuteOfDay, b.Clock.MinuteOfDay, 1e-3f);
            Assert.AreEqual(GameSpeed.Fast, b.Clock.Speed);
            Assert.AreEqual(a.Economy.Money, b.Economy.Money);
            Assert.AreEqual(a.Seed, b.Seed);
            Assert.AreEqual(a.Residents.All.Count, b.Residents.All.Count);
            for (int i = 0; i < a.Residents.All.Count; i++)
            {
                IResident x = a.Residents.All[i], y = b.Residents.Get(x.Id);
                Assert.IsNotNull(y);
                Assert.AreEqual(x.FullName, y.FullName);
                Assert.AreEqual(x.IsHousehold, y.IsHousehold);
                Assert.AreEqual(x.Appearance, y.Appearance);
                CollectionAssert.AreEqual(x.Traits, y.Traits);
                for (int n = 0; n < GameConstants.NeedCount; n++) Assert.AreEqual(x.GetNeed((NeedType)n), y.GetNeed((NeedType)n), 1e-4f);
                Assert.AreEqual(x.Moodlets.Count, y.Moodlets.Count);
                Assert.AreEqual(x.Mood, y.Mood, 1e-3f);
                Assert.AreEqual(x.Position, y.Position);
                Assert.AreEqual(x.IsAway, y.IsAway);
            }
            Assert.AreEqual(a.Relationships.Get(1, 3), b.Relationships.Get(1, 3), 1e-4f);
            Assert.AreEqual(a.Relationships.Get(1, 2), b.Relationships.Get(1, 2), 1e-4f);
        }

        [Test]
        public void RestoredGameContinuesLikeTheOriginal()
        {
            // Without actions in flight the restored game is a perfect continuation (same random state, same timers).
            Simulation a = CoreTestKit.NewSim(21, 2, 0);
            CoreTestKit.Run(a, 90f);
            Simulation b = new Simulation(new EventHub());
            b.Restore(JsonUtility.FromJson<SimSave>(Json(a)));
            b.HouseholdAutonomy = false;
            CoreTestKit.Run(a, 120f);
            CoreTestKit.Run(b, 120f);
            Assert.AreEqual(a.Clock.Day, b.Clock.Day);
            Assert.AreEqual(a.Clock.MinuteOfDay, b.Clock.MinuteOfDay, 1e-3f);
            Assert.AreEqual(a.Economy.Money, b.Economy.Money);
            for (int i = 0; i < a.Residents.All.Count; i++)
            {
                IResident x = a.Residents.All[i], y = b.Residents.Get(x.Id);
                for (int n = 0; n < GameConstants.NeedCount; n++) Assert.AreEqual(x.GetNeed((NeedType)n), y.GetNeed((NeedType)n), 1e-3f);
                Assert.AreEqual(x.Moodlets.Count, y.Moodlets.Count);
                Assert.AreEqual(x.MoodState, y.MoodState);
            }
        }

        [Test]
        public void RestoreSurvivesDamagedData()
        {
            var save = new SimSave
            {
                Seed = 3,
                Clock = new ClockSave { Day = 0, MinuteOfDay = 99999f, Speed = GameSpeed.Normal },
                Money = 500,
                Residents = new[]
                {
                    new ResidentSave { Id = 1, GivenName = "Anna", FamilyName = "Kovács", IsHousehold = true, Needs = new float[] { 50f }, Traits = new[] { Trait.Chatty, Trait.Shy } },
                    null,
                    new ResidentSave { Id = 1, GivenName = "Dup" },
                },
                Relationships = new[] { new RelationshipSave { A = 1, B = 99, Value = 50f } },
                Extra = "garbage"
            };
            var sim = new Simulation(new EventHub());
            sim.Restore(save);
            Assert.AreEqual(1, sim.Residents.All.Count);
            Assert.AreEqual(1, sim.Clock.Day);
            IResident r = sim.Residents.Get(1);
            Assert.AreEqual(50f, r.GetNeed(NeedType.Hunger), 1e-4f);
            Assert.AreEqual(80f, r.GetNeed(NeedType.Energy), 1e-4f, "missing needs default to 80");
            Assert.AreEqual(1, r.Traits.Count, "conflicting traits dropped");
            Assert.AreEqual(0f, sim.Relationships.Get(1, 99));
            sim.Tick(1f);
        }

        [Test]
        public void NewGameRosterIsValid()
        {
            Simulation sim = CoreTestKit.NewSim(99, 2, 12);
            Assert.AreEqual(14, sim.Residents.All.Count);
            Assert.AreEqual(2, sim.Residents.Household.Count);
            var names = new HashSet<string>();
            for (int i = 0; i < sim.Residents.All.Count; i++)
            {
                IResident r = sim.Residents.All[i];
                Assert.AreEqual(i + 1, r.Id);
                Assert.IsFalse(string.IsNullOrEmpty(r.GivenName));
                Assert.IsFalse(string.IsNullOrEmpty(((Resident)r).FamilyName));
                Assert.IsTrue(names.Add(r.FullName), "unique names");
                Assert.AreEqual(3, r.Traits.Count);
                for (int a = 0; a < 3; a++)
                    for (int b = a + 1; b < 3; b++)
                        Assert.IsFalse(TraitTable.Conflicts(r.Traits[a], r.Traits[b]));
                Assert.AreEqual(100f, r.GetNeed(NeedType.Heat));
            }
            Assert.AreEqual(CoreTestKit.R(sim, 1).FamilyName, CoreTestKit.R(sim, 2).FamilyName, "the household shares a family name");
        }

        [Test]
        public void RandomStateSurvivesSaveAndLoad()
        {
            var a = new SimRandom(5);
            for (int i = 0; i < 10; i++) a.NextULong();
            var b = new SimRandom(1);
            Assert.IsTrue(b.LoadState(a.SaveState()));
            for (int i = 0; i < 20; i++) Assert.AreEqual(a.NextULong(), b.NextULong());
            Assert.IsFalse(b.LoadState("not a state"));
            for (int i = 0; i < 1000; i++)
            {
                int v = a.Range(3, 9);
                Assert.That(v, Is.InRange(3, 8));
                Assert.That(a.Value01(), Is.InRange(0f, 1f));
            }
        }
    }
}
