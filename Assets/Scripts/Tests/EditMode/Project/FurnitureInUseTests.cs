using HL.Contracts;
using HL.Core;
using HL.Game.Home;
using HL.Tests.EditMode.Core;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Project
{
    /// <summary>Review round 1, CROSS #2: moving or rotating furniture someone is using ends their action and frees the slot.</summary>
    public class FurnitureInUseTests
    {
        [TearDown]
        public void TearDown() { Services.Clear(); }

        [Test]
        public void InterruptOccupantsFailsUserAndFreesSlot()
        {
            Simulation sim = CoreTestKit.NewSim(1, 1, 0);
            Services.Clear();
            Services.RegisterSimulation(sim);
            Resident r = CoreTestKit.R(sim, 1);
            CoreTestKit.SetAllNeeds(r, 90f);
            SmartObject desk = CoreTestKit.AddObject(sim, SmartObjectKind.Desk, Vector3.zero);
            ActionItem item = CoreTestKit.StartUsing(sim, r, desk, InteractionIds.WorkFromHome);
            Assert.IsNotNull(item);
            Assert.AreEqual(r.Id, desk.Slots[0].OccupantId, "slot held while working");

            HomeRoot.InterruptOccupants(desk);

            Assert.AreEqual(0, desk.Slots[0].OccupantId, "slot freed at once");
            Assert.AreEqual(ActionState.Failed, item.State);
            Assert.AreEqual(FailReasons.Moved, item.FailReason);
            Assert.IsNull(r.CurrentAction);
        }

        [Test]
        public void InterruptOccupantsIgnoresFreeObjects()
        {
            Simulation sim = CoreTestKit.NewSim(1, 1, 0);
            Services.Clear();
            Services.RegisterSimulation(sim);
            SmartObject desk = CoreTestKit.AddObject(sim, SmartObjectKind.Desk, Vector3.zero);
            Assert.DoesNotThrow(() => HomeRoot.InterruptOccupants(desk));
            Assert.DoesNotThrow(() => HomeRoot.InterruptOccupants(null));
            Assert.AreEqual(0, desk.Slots[0].OccupantId);
        }
    }
}
