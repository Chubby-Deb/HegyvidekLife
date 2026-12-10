using System;
using System.Linq;
using HL.Tests.EditMode.Requests.EduShared;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.User005
{
    /// <summary>
    /// USER-005 (owner: trams to travel around, Boszormenyi ut line, stops as travel points). No spec or code exists yet, so
    /// these check only the travel points that are already in Assets/World/world.json. Design: team/test-design/USER-005.md.
    /// </summary>
    [TestFixture, Category("User005")]
    public class TramStopDataTests
    {
        [Serializable] private class Stop { public float s; public string side; }
        [Serializable] private class Crossing { }
        [Serializable] private class Street { public float length; public Stop[] tramStops; }
        [Serializable] private class Shelter { public float x, y, z, tx, ty, ox, oy; }
        [Serializable] private class World { public Street street; public Shelter[] shelters; }

        // Test tolerances, not game facts
        private const float MinStopSeparation = 50f;    // m along the street between two stops on the same side
        private const float OppositeStopWithin = 100f;  // m: a stop on the other side exists for the way back

        private World world;

        [SetUp] public void Load() { world = JsonUtility.FromJson<World>(EduDataKit.Read("Assets/World/world.json")); Assert.NotNull(world.street); }

        [Test]
        public void ThereAreTramStops_InsideTheStreet_OnTheEastOrWestSide()
        {
            Assert.GreaterOrEqual(world.street.tramStops.Length, 2, "travelling needs at least two stops");
            foreach (Stop s in world.street.tramStops)
            {
                Assert.That(s.s, Is.InRange(0f, world.street.length), "stop at s = " + s.s);
                Assert.That(s.side, Is.EqualTo("east").Or.EqualTo("west"));
            }
        }

        [Test]
        public void StopsOnTheSameSide_AreApart()
        {
            foreach (string side in new[] { "east", "west" })
            {
                float[] v = world.street.tramStops.Where(t => t.side == side).Select(t => t.s).OrderBy(x => x).ToArray();
                for (int i = 1; i < v.Length; i++)
                    Assert.GreaterOrEqual(v[i] - v[i - 1], MinStopSeparation, side + " stops at " + v[i - 1] + " and " + v[i] + " are one stop");
            }
        }

        [Test]
        public void EveryStop_HasAnOppositeStop_ForTheWayBack()
        {
            foreach (Stop a in world.street.tramStops)
                Assert.IsTrue(world.street.tramStops.Any(b => b.side != a.side && Mathf.Abs(b.s - a.s) <= OppositeStopWithin),
                    "the " + a.side + " stop at s = " + a.s + " has no stop on the other side within " + OppositeStopWithin + " m");
        }

        [Test]
        public void EveryStop_HasAShelter()
        {
            Assert.AreEqual(world.street.tramStops.Length, world.shelters.Length, "one shelter (pergola) per stop: the stop is where residents wait");
        }

        [Test]
        public void Shelters_FaceAlongTheStreet_WithAUnitSideNormal()
        {
            foreach (Shelter sh in world.shelters)
            {
                Assert.AreEqual(1f, Mathf.Sqrt(sh.tx * sh.tx + sh.ty * sh.ty), 0.01f, "tangent is a unit vector");
                Assert.AreEqual(0f, sh.tx * sh.ox + sh.ty * sh.oy, 0.01f, "the side normal is perpendicular to the street");
            }
        }
    }
}
