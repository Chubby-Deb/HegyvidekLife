using HL.Contracts;
using HL.Core;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Core
{
    /// <summary>Spec 5.2 autonomy and actions: utility choice, critical pre-emption, the action queue and smart objects.</summary>
    public class AutonomyTests
    {
        private static Simulation Home(out Resident r, out SmartObject fridge, out SmartObject shelf, out SmartObject bed)
        {
            Simulation sim = CoreTestKit.NewSim(1, 1, 0);
            r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetTraits(r, Trait.Neat);
            CoreTestKit.SetAllNeeds(r, 95f);
            r.SetPosition(Vector3.zero, 0f);
            r.SetEnvironment(SunExposure.Indoors, 0);
            fridge = CoreTestKit.AddObject(sim, SmartObjectKind.Fridge, new Vector3(3f, 0f, 0f), SunExposure.Indoors, 1, 0);
            shelf = CoreTestKit.AddObject(sim, SmartObjectKind.Bookshelf, new Vector3(-3f, 0f, 0f), SunExposure.Indoors, 1, 0);
            bed = CoreTestKit.AddObject(sim, SmartObjectKind.Bed, new Vector3(0f, 0f, 4f), SunExposure.Indoors, 1, 0);
            return sim;
        }

        [Test]
        public void PicksTheObjectForTheMostUrgentNeed()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            r.Needs[(int)NeedType.Hunger] = 20f;
            ActionRequest req;
            Assert.IsTrue(sim.AutonomyImpl.Choose(r, -1, out req));
            Assert.AreEqual(ActionKind.UseObject, req.Kind);
            Assert.AreEqual(fridge.Id, req.SmartObjectId);
            Assert.AreEqual(InteractionIds.Snack, req.InteractionId);
            Assert.AreEqual(ActionSource.Autonomy, req.Source);

            r.Needs[(int)NeedType.Hunger] = 95f;
            r.Needs[(int)NeedType.Fun] = 15f;
            Assert.IsTrue(sim.AutonomyImpl.Choose(r, -1, out req));
            Assert.AreEqual(shelf.Id, req.SmartObjectId);
            Assert.AreEqual(InteractionIds.Read, req.InteractionId);

            r.Needs[(int)NeedType.Fun] = 95f;
            r.Needs[(int)NeedType.Energy] = 10f;
            Assert.IsTrue(sim.AutonomyImpl.Choose(r, -1, out req));
            Assert.AreEqual(bed.Id, req.SmartObjectId);
            Assert.AreEqual(InteractionIds.Sleep, req.InteractionId);
        }

        [Test]
        public void NothingWorthDoingWhenAllNeedsAreFull()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            CoreTestKit.SetAllNeeds(r, 100f);
            ActionRequest req;
            Assert.IsFalse(sim.AutonomyImpl.Choose(r, -1, out req));
        }

        [Test]
        public void ScoreIsDeficitTimesGainMinusDistance()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            r.Needs[(int)NeedType.Hunger] = 50f;
            InteractionDef snack = sim.Interactions.Get(InteractionIds.Snack);
            float near = sim.AutonomyImpl.ScoreInteraction(r, fridge, snack, -1);
            Assert.AreEqual(0.5f * 25f - 3f * 0.05f, near, 1e-3f);
            fridge.Position = new Vector3(40f, 0f, 0f);
            float far = sim.AutonomyImpl.ScoreInteraction(r, fridge, snack, -1);
            Assert.Less(far, near, "distance costs");
            CoreTestKit.SetTraits(r, Trait.Foodie);
            fridge.Position = new Vector3(3f, 0f, 0f);
            Assert.Greater(sim.AutonomyImpl.ScoreInteraction(r, fridge, snack, -1), near, "Foodie weighs hunger more");
        }

        [Test]
        public void ObjectsBeyondTheSearchRadiusAreNotAdvertised()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            r.Needs[(int)NeedType.Hunger] = 5f;
            fridge.Position = new Vector3(Balance.ObjectSearchRadius + 30f, 0f, 0f);
            ActionRequest req;
            bool chose = sim.AutonomyImpl.Choose(r, (int)NeedType.Hunger, out req);
            Assert.IsFalse(chose && req.SmartObjectId == fridge.Id, "a fridge over an hour's walk away is not advertised");
            fridge.Position = new Vector3(Balance.ObjectSearchRadius - 10f, 0f, 0f);
            Assert.IsTrue(sim.AutonomyImpl.Choose(r, (int)NeedType.Hunger, out req));
            Assert.AreEqual(fridge.Id, req.SmartObjectId);
        }

        [Test]
        public void ObjectsTheSceneCannotReachAreNotChosen()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            r.Needs[(int)NeedType.Hunger] = 5f;
            int blocked = fridge.Id;
            ObjectGates.ObjectReachable = (id, so) => so.Id != blocked;
            try
            {
                ActionRequest req;
                bool chose = sim.AutonomyImpl.Choose(r, (int)NeedType.Hunger, out req);
                Assert.IsFalse(chose && req.SmartObjectId == fridge.Id, "an object the NavMesh gate refuses is not chosen");
                Assert.IsTrue(r.RecentlyFailed(fridge.Id, 0, sim.ClockImpl.TotalMinutes), "the refused object is remembered for a while");
                ObjectGates.Reset();
                r.RecentFails.Clear();
                Assert.IsTrue(sim.AutonomyImpl.Choose(r, (int)NeedType.Hunger, out req));
                Assert.AreEqual(fridge.Id, req.SmartObjectId);
            }
            finally { ObjectGates.Reset(); }
        }

        [Test]
        public void NeighboursStayNearTheirOwnDoor()
        {
            Simulation sim = CoreTestKit.NewSim(1, 0, 1);
            Resident n = sim.ResidentsImpl.AllList[0];
            Assert.IsFalse(n.IsHousehold);
            CoreTestKit.SetAllNeeds(n, 95f);
            n.Needs[(int)NeedType.Comfort] = 5f;
            n.SetHomePosition(new Vector3(0f, 0f, 1f)); // (0,0,0) means "no home" in the residents code
            n.SetPosition(new Vector3(Balance.NeighbourHomeRadius, 0f, 0f), 0f);
            n.SetEnvironment(SunExposure.Shade, -1);
            SmartObject away = CoreTestKit.AddObject(sim, SmartObjectKind.Bench, new Vector3(Balance.NeighbourHomeRadius + 20f, 0f, 0f), SunExposure.Shade, 1);
            ActionRequest req;
            bool chose = sim.AutonomyImpl.Choose(n, (int)NeedType.Comfort, out req);
            Assert.IsFalse(chose && req.SmartObjectId == away.Id, "a bench beyond the neighbour's home radius is not advertised");
            SmartObject near = CoreTestKit.AddObject(sim, SmartObjectKind.Bench, new Vector3(Balance.NeighbourHomeRadius - 20f, 0f, 0f), SunExposure.Shade, 1);
            Assert.IsTrue(sim.AutonomyImpl.Choose(n, (int)NeedType.Comfort, out req));
            Assert.AreEqual(near.Id, req.SmartObjectId);
        }

        [Test]
        public void OccupiedObjectsAreNotAdvertised()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            r.Needs[(int)NeedType.Hunger] = 20f;
            fridge.ReserveSlot(999, Vector3.zero);
            ActionRequest req;
            bool any = sim.AutonomyImpl.Choose(r, -1, out req);
            Assert.IsFalse(any && req.SmartObjectId == fridge.Id);
        }

        [Test]
        public void SeeksShadeWhenOverheatedInTheSun()
        {
            Simulation sim = CoreTestKit.NewSim(1, 1, 0);
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetTraits(r, Trait.Neat);
            r.SetEnvironment(SunExposure.Indoors, -1);
            CoreTestKit.RunUntilHour(sim, 15f);
            CoreTestKit.SetAllNeeds(r, 90f);
            r.Needs[(int)NeedType.Heat] = 30f;
            r.SetPosition(Vector3.zero, 0f);
            r.SetEnvironment(SunExposure.Sun, -1);
            SmartObject sunnyBench = CoreTestKit.AddObject(sim, SmartObjectKind.Bench, new Vector3(2f, 0f, 0f), SunExposure.Sun, 2);
            SmartObject shelter = CoreTestKit.AddObject(sim, SmartObjectKind.TramShelter, new Vector3(8f, 0f, 0f), SunExposure.Shade, 3);
            ActionRequest req;
            Assert.IsTrue(sim.AutonomyImpl.Choose(r, -1, out req));
            Assert.AreEqual(shelter.Id, req.SmartObjectId, "the shaded shelter beats the closer sunny bench");
            Assert.IsTrue(sim.AutonomyImpl.Choose(r, (int)NeedType.Heat, out req));
            Assert.AreEqual(shelter.Id, req.SmartObjectId);
            Assert.AreNotEqual(sunnyBench.Id, req.SmartObjectId);
        }

        [Test]
        public void CriticalNeedPreemptsAnAutonomousAction()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            sim.HouseholdAutonomy = true;
            ActionItem reading = r.Enqueue(ActionRequest.Use(shelf.Id, InteractionIds.Read, ActionSource.Autonomy));
            r.BeginNextAction();
            r.Needs[(int)NeedType.Hunger] = 10f;
            CoreTestKit.Run(sim, 2f);
            Assert.AreEqual(ActionState.Cancelled, reading.State);
            Assert.AreEqual(1, r.Queue.Count);
            Assert.AreEqual(InteractionIds.Snack, r.Queue[0].Request.InteractionId);
            Assert.AreEqual(fridge.Id, r.Queue[0].Request.SmartObjectId);
        }

        [Test]
        public void CriticalNeedDoesNotOverrideThePlayer()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            sim.HouseholdAutonomy = true;
            ActionItem reading = r.Enqueue(ActionRequest.Use(shelf.Id, InteractionIds.Read, ActionSource.Player));
            r.BeginNextAction();
            r.Needs[(int)NeedType.Hunger] = 10f;
            CoreTestKit.Run(sim, 2f);
            Assert.AreEqual(ActionState.Moving, reading.State);
            Assert.AreSame(reading, r.CurrentAction);
        }

        [Test]
        public void IdleResidentEnqueuesAnAutonomousActionWhenAutonomyIsOn()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            r.Needs[(int)NeedType.Hunger] = 25f;
            CoreTestKit.Run(sim, 3f);
            Assert.AreEqual(0, r.Queue.Count, "household autonomy off: nothing happens");
            sim.HouseholdAutonomy = true;
            CoreTestKit.Run(sim, 3f);
            Assert.AreEqual(1, r.Queue.Count);
            Assert.AreEqual(ActionSource.Autonomy, r.Queue[0].Request.Source);
            Assert.AreEqual(fridge.Id, r.Queue[0].Request.SmartObjectId);
        }

        [Test]
        public void LonelyResidentsSeekEachOther()
        {
            Simulation sim = CoreTestKit.NewSim(3, 2, 0);
            Resident a = CoreTestKit.R(sim, 1), b = CoreTestKit.R(sim, 2);
            CoreTestKit.SetAllNeeds(a, 95f);
            a.Needs[(int)NeedType.Social] = 10f;
            a.SetPosition(Vector3.zero, 0f);
            b.SetPosition(new Vector3(5f, 0f, 0f), 0f);
            ActionRequest req;
            Assert.IsTrue(sim.AutonomyImpl.Choose(a, -1, out req));
            Assert.AreEqual(ActionKind.Social, req.Kind);
            Assert.AreEqual(b.Id, req.TargetResidentId);
        }

        // ------------------------------------------------------------------ queue and execution

        [Test]
        public void QueueHoldsAtMostSixAndCancelRemoves()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            for (int i = 0; i < 6; i++) Assert.IsNotNull(r.Enqueue(ActionRequest.GoTo(new Vector3(i, 0f, 0f))));
            Assert.IsNull(r.Enqueue(ActionRequest.GoTo(Vector3.one)), "queue full");
            Assert.AreEqual(GameConstants.QueueMax, r.Queue.Count);
            int third = r.Queue[2].Id;
            Assert.IsTrue(r.CancelAction(third));
            Assert.AreEqual(5, r.Queue.Count);
            Assert.IsFalse(r.CancelAction(third));
            r.ClearQueue();
            Assert.AreEqual(0, r.Queue.Count);
        }

        [Test]
        public void PlayerOrderReplacesAutonomousPlans()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            ActionItem auto = r.Enqueue(ActionRequest.Use(fridge.Id, InteractionIds.Snack, ActionSource.Autonomy));
            r.BeginNextAction();
            ActionItem order = r.Enqueue(ActionRequest.Use(shelf.Id, InteractionIds.Read));
            Assert.AreEqual(ActionState.Cancelled, auto.State);
            Assert.AreSame(order, r.Queue[0]);
        }

        [Test]
        public void InvalidRequestsAreRejected()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            Assert.IsNull(r.Enqueue(ActionRequest.Use(fridge.Id, InteractionIds.Sleep)), "fridge does not offer sleep");
            Assert.IsNull(r.Enqueue(ActionRequest.Use(12345, InteractionIds.Snack)), "unknown object");
            Assert.IsNull(r.Enqueue(ActionRequest.Talk(r.Id, SocialKind.Chat)), "talking to oneself");
            Assert.IsNull(r.Enqueue(ActionRequest.VisitHome()), "household members do not visit");
        }

        [Test]
        public void UsingAnObjectAppliesGainsOverItsDuration()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            r.Needs[(int)NeedType.Hunger] = 40f;
            ActionItem item = CoreTestKit.StartUsing(sim, r, fridge, InteractionIds.Snack);
            Assert.AreEqual(ActionState.Performing, item.State);
            CoreTestKit.Run(sim, 5f);
            float half = r.GetNeed(NeedType.Hunger);
            Assert.AreEqual(40f + 12.5f - 4.5f * 5f / 60f, half, 0.05f);
            CoreTestKit.Run(sim, 6f);
            Assert.AreEqual(ActionState.Completed, item.State);
            Assert.AreEqual(0, r.Queue.Count);
            Assert.AreEqual(40f + 25f - 4.5f * 11f / 60f, r.GetNeed(NeedType.Hunger), 0.1f);
        }

        [Test]
        public void RemovingAnObjectFailsActionsOnIt()
        {
            Resident r; SmartObject fridge, shelf, bed;
            Simulation sim = Home(out r, out fridge, out shelf, out bed);
            ActionItem item = r.Enqueue(ActionRequest.Use(fridge.Id, InteractionIds.Snack));
            r.BeginNextAction();
            sim.SmartObjects.Unregister(fridge.Id);
            Assert.AreEqual(ActionState.Failed, item.State);
            Assert.AreEqual(FailReasons.TargetGone, item.FailReason);
            Assert.IsNull(sim.SmartObjects.Get(fridge.Id));
        }

        [Test]
        public void LibraryDefinesEveryInteractionAndDefaults()
        {
            var lib = new InteractionLibrary();
            for (int i = 0; i < InteractionIds.All.Length; i++)
            {
                InteractionDef def = lib.Get(InteractionIds.All[i]);
                Assert.IsNotNull(def, InteractionIds.All[i]);
                Assert.Greater(def.DurationMinutes, 0f);
                Assert.IsFalse(string.IsNullOrEmpty(def.Label));
            }
            foreach (SmartObjectKind kind in System.Enum.GetValues(typeof(SmartObjectKind)))
            {
                var ids = lib.DefaultsFor(kind);
                Assert.IsNotNull(ids, kind.ToString());
                for (int i = 0; i < ids.Count; i++) Assert.IsNotNull(lib.Get(ids[i]));
            }
            Assert.AreEqual(1200, lib.Get(InteractionIds.CoffeePastry).Cost);
            Assert.AreEqual(6000, lib.Get(InteractionIds.WorkFromHome).Pay);
            Assert.IsFalse(lib.Get(InteractionIds.WorkFromHome).AllowAutonomy);
        }

        [Test]
        public void RegistryFillsDefaultInteractions()
        {
            Simulation sim = CoreTestKit.NewSim(1, 1, 0);
            SmartObject cafe = CoreTestKit.AddObject(sim, SmartObjectKind.CafeTable, Vector3.zero, SunExposure.Shade, 2);
            Assert.Greater(cafe.Id, 0);
            Assert.IsTrue(cafe.Offers(InteractionIds.CoffeePastry));
            Assert.AreSame(cafe, sim.SmartObjects.Get(cafe.Id));
        }

        [Test]
        public void MenuOffersObjectInteractionsAndSocials()
        {
            Simulation sim = CoreTestKit.NewSim(1, 1, 1);
            Resident a = CoreTestKit.R(sim, 1), b = CoreTestKit.R(sim, 2);
            CoreTestKit.PlaceTogether(a, b);
            SmartObject fridge = CoreTestKit.AddObject(sim, SmartObjectKind.Fridge, Vector3.zero);
            var options = new System.Collections.Generic.List<MenuOption>();
            sim.Menu.BuildOptions(new ContextMenuRequest { ActorId = 1, TargetKind = ClickTargetKind.SmartObject, TargetId = fridge.Id }, options);
            Assert.AreEqual(2, options.Count);
            Assert.AreEqual(InteractionIds.Snack, options[0].Request.InteractionId);
            Assert.IsTrue(options[0].Enabled);

            // a neighbour on the street: Chat, Tell a joke, Compliment, Complain about the heat, Ask about their day, Invite in
            sim.Menu.BuildOptions(new ContextMenuRequest { ActorId = 1, TargetKind = ClickTargetKind.Resident, TargetId = 2 }, options);
            Assert.AreEqual(6, options.Count);
            for (int i = 0; i < options.Count; i++) Assert.AreEqual(ActionKind.Social, options[i].Request.Kind);

            // once talking, Say goodbye appears
            int cid;
            sim.Conversations.TryStart(1, 2, SocialKind.Chat, out cid);
            sim.Menu.BuildOptions(new ContextMenuRequest { ActorId = 1, TargetKind = ClickTargetKind.Resident, TargetId = 2 }, options);
            bool goodbye = false;
            for (int i = 0; i < options.Count; i++) if (options[i].Request.Social == SocialKind.SayGoodbye) goodbye = true;
            Assert.IsTrue(goodbye);

            // neighbours cannot be directed
            sim.Menu.BuildOptions(new ContextMenuRequest { ActorId = 2, TargetKind = ClickTargetKind.SmartObject, TargetId = fridge.Id }, options);
            Assert.AreEqual(0, options.Count);
        }

        // ------------------------------------------------------------------ review round 1

        [Test]
        public void FailedTargetIsAvoidedForAWhileAndTheWarningIsNotRepeated()
        {
            var hub = new EventHub();
            Simulation sim = CoreTestKit.NewSim(hub, 1, 1, 0);
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetTraits(r, Trait.Neat);
            CoreTestKit.SetAllNeeds(r, 95f);
            r.SetPosition(Vector3.zero, 0f);
            r.SetEnvironment(SunExposure.Indoors, 0);
            SmartObject near = CoreTestKit.AddObject(sim, SmartObjectKind.Fridge, new Vector3(2f, 0f, 0f), SunExposure.Indoors, 1, 0);
            SmartObject far = CoreTestKit.AddObject(sim, SmartObjectKind.Fridge, new Vector3(6f, 0f, 0f), SunExposure.Indoors, 1, 0);
            int warnings = 0;
            hub.Subscribe<NotificationPosted>(e => { if (e.Kind == NotificationKind.Warning && e.ResidentId == r.Id) warnings++; });
            r.Needs[(int)NeedType.Hunger] = 10f;

            ActionRequest req;
            Assert.IsTrue(sim.AutonomyImpl.Choose(r, (int)NeedType.Hunger, out req));
            Assert.AreEqual(near.Id, req.SmartObjectId, "the nearer fridge wins first");
            r.Enqueue(req);
            r.BeginNextAction();
            r.FailCurrentAction(FailReasons.NoPath);
            Assert.AreEqual(1, warnings);
            Assert.Greater(r.IdleTimer, 0f, "a failure makes the next autonomous pick wait a little");
            Assert.IsTrue(r.RecentlyFailed(near.Id, 0, sim.ClockImpl.TotalMinutes));

            Assert.IsTrue(sim.AutonomyImpl.Choose(r, (int)NeedType.Hunger, out req));
            Assert.AreEqual(far.Id, req.SmartObjectId, "the unreachable fridge is not picked again right away");
            Assert.IsTrue(sim.AutonomyImpl.Choose(r, -1, out req));
            Assert.AreEqual(far.Id, req.SmartObjectId);

            // the same action failing again within the throttle window posts no second warning
            r.Enqueue(ActionRequest.Use(near.Id, InteractionIds.Snack, ActionSource.Player));
            r.BeginNextAction();
            r.FailCurrentAction(FailReasons.NoPath);
            Assert.AreEqual(1, warnings);

            // the memory expires
            Assert.IsFalse(r.RecentlyFailed(near.Id, 0, sim.ClockImpl.TotalMinutes + Balance.FailMemoryMinutes + 1f));
        }

        [Test]
        public void WalkingResidentWithAReservedSeatDoesNotHideTheOtherSeat()
        {
            Simulation sim = CoreTestKit.NewSim(1, 2, 0);
            Resident a = CoreTestKit.R(sim, 1), b = CoreTestKit.R(sim, 2);
            CoreTestKit.SetAllNeeds(a, 95f);
            CoreTestKit.SetAllNeeds(b, 95f);
            a.SetPosition(Vector3.zero, 0f);
            b.SetPosition(new Vector3(1f, 0f, 0f), 0f);
            a.SetEnvironment(SunExposure.Shade, -1);
            b.SetEnvironment(SunExposure.Shade, -1);
            SmartObject table = CoreTestKit.AddObject(sim, SmartObjectKind.CafeTable, new Vector3(4f, 0f, 0f), SunExposure.Shade, 2, -1);
            b.Enqueue(ActionRequest.Use(table.Id, InteractionIds.CoffeePastry, ActionSource.Autonomy));
            ActionItem walking = b.BeginNextAction();
            Assert.AreEqual(ActionState.Moving, walking.State);
            table.ReserveSlot(b.Id, b.Position);
            Assert.AreEqual(1, table.FreeSlotCount);

            a.Needs[(int)NeedType.Hunger] = 10f;
            ActionRequest req;
            Assert.IsTrue(sim.AutonomyImpl.Choose(a, (int)NeedType.Hunger, out req), "the second chair is still free");
            Assert.AreEqual(table.Id, req.SmartObjectId);
        }

        [Test]
        public void NeighbourGuestDoesNotSleepInTheHouseholdBed()
        {
            Simulation sim = CoreTestKit.NewSim(1, 1, 1);
            Resident host = CoreTestKit.R(sim, 1), guest = CoreTestKit.R(sim, 2);
            Assert.IsFalse(guest.IsHousehold);
            SmartObject bed = CoreTestKit.AddObject(sim, SmartObjectKind.Bed, new Vector3(2f, 0f, 0f), SunExposure.Indoors, 2, 0);
            foreach (Resident r in new[] { host, guest })
            {
                CoreTestKit.SetAllNeeds(r, 95f);
                r.SetPosition(Vector3.zero, 0f);
                r.SetEnvironment(SunExposure.Indoors, 0);
                r.Needs[(int)NeedType.Energy] = 5f;
            }
            ActionRequest req;
            Assert.IsFalse(sim.AutonomyImpl.Choose(guest, (int)NeedType.Energy, out req), "a guest does not take the bed");
            Assert.IsTrue(sim.AutonomyImpl.Choose(host, (int)NeedType.Energy, out req));
            Assert.AreEqual(bed.Id, req.SmartObjectId);
        }
    }
}
