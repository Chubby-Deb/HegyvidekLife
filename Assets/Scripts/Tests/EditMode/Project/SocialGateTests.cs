using HL.Contracts;
using HL.Core;
using HL.Tests.EditMode.Core;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Project
{
    /// <summary>Review round 1, CROSS #5: residents within 2 m but separated by a wall cannot start or join a conversation.</summary>
    public class SocialGateTests
    {
        [TearDown]
        public void TearDown() { SocialGates.Reset(); }

        private static Simulation Trio(out Resident a, out Resident b, out Resident c)
        {
            Simulation sim = CoreTestKit.NewSim(1, 3, 0);
            a = CoreTestKit.R(sim, 1);
            b = CoreTestKit.R(sim, 2);
            c = CoreTestKit.R(sim, 3);
            CoreTestKit.PlaceTogether(a, b);
            return sim;
        }

        [Test]
        public void DefaultGateAllowsNearbyStart()
        {
            Resident a, b, c;
            Simulation sim = Trio(out a, out b, out c);
            int cid;
            Assert.AreEqual(SocialStartResult.Started, sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid));
        }

        [Test]
        public void WallBetweenRefusesStart()
        {
            Resident a, b, c;
            Simulation sim = Trio(out a, out b, out c); // a at x = 0, b at x = 1
            SocialGates.ConversationReachable = (p, q) => (p.x < 0.5f) == (q.x < 0.5f); // a wall along x = 0.5
            int cid;
            Assert.AreEqual(SocialStartResult.TooFar, sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid));
            Assert.AreEqual(0, cid);
            Assert.AreEqual(0, a.ConversationId);
            Assert.AreEqual(0, b.ConversationId);
        }

        [Test]
        public void WallBetweenRefusesJoin()
        {
            Resident a, b, c;
            Simulation sim = Trio(out a, out b, out c); // a at x = 0, b at x = 1
            int cid;
            Assert.AreEqual(SocialStartResult.Started, sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid));
            SocialGates.ConversationReachable = (p, q) => (p.x < 1.5f) == (q.x < 1.5f); // a wall along x = 1.5
            c.SetPosition(new Vector3(2.2f, 0f, 0f), 270f); // 1.2 m from b, behind the wall
            int joined;
            Assert.AreEqual(SocialStartResult.TooFar, sim.Conversations.TryStart(c.Id, b.Id, SocialKind.Chat, out joined));
            Assert.AreEqual(0, c.ConversationId);
            SocialGates.Reset();
            Assert.AreEqual(SocialStartResult.Joined, sim.Conversations.TryStart(c.Id, b.Id, SocialKind.Chat, out joined), "no wall: joins");
            Assert.AreEqual(cid, joined);
        }

        [Test]
        public void ThrowingGateCountsAsReachable()
        {
            SocialGates.ConversationReachable = (p, q) => { throw new System.InvalidOperationException("test"); };
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Assert.IsTrue(SocialGates.Reachable(Vector3.zero, Vector3.one));
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
        }
    }
}
