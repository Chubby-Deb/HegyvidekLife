using HL.Game.CameraInput;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Requests.User001
{
    /// <summary>
    /// USER-001 (owner, 2026-11-18): "Remove zooming on every building and only zoom on the house the player possesses."
    /// Gaps beyond HomeOcclusionTests: the geometry of the "is this hit the player's house" decision on real-shaped footprints.
    /// A hit counts only inside the footprint (XZ) or within HomeOcclusion.WallMargin of its edge; the hit's height never matters.
    /// </summary>
    public sealed class HomeOcclusionEdgeTests
    {
        private const float M = HomeOcclusion.WallMargin;

        // L-shaped house (concave): 20 x 20 with the north-east 10 x 10 block missing.
        private static readonly Vector3[] LShape =
        {
            new Vector3(0f, 0f, 0f), new Vector3(20f, 0f, 0f), new Vector3(20f, 0f, 10f),
            new Vector3(10f, 0f, 10f), new Vector3(10f, 0f, 20f), new Vector3(0f, 0f, 20f)
        };

        private static readonly Vector3[] Square =
        {
            new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 10f), new Vector3(0f, 0f, 10f)
        };

        [Test]
        public void ConcaveFootprint_HitInTheMissingBlockBeyondTheMarginIsAnotherBuilding()
        {
            // (15, 15) is in the notch of the L, 5 m from both inner walls: a neighbour's wall there is not the home.
            Assert.IsFalse(HomeOcclusion.IsOnFootprint(new Vector3(15f, 2f, 15f), LShape, M));
        }

        [Test]
        public void ConcaveFootprint_HitInsideBothArmsCounts()
        {
            Assert.IsTrue(HomeOcclusion.IsOnFootprint(new Vector3(5f, 2f, 15f), LShape, M));
            Assert.IsTrue(HomeOcclusion.IsOnFootprint(new Vector3(15f, 2f, 5f), LShape, M));
        }

        [Test]
        public void ConcaveFootprint_HitInTheNotchWithinTheMarginOfTheInnerWallCounts()
        {
            Assert.IsTrue(HomeOcclusion.IsOnFootprint(new Vector3(10f + M * 0.5f, 2f, 15f), LShape, M));
        }

        [Test]
        public void WindingOrderDoesNotChangeTheDecision()
        {
            var reversed = new[] { Square[3], Square[2], Square[1], Square[0] };
            Vector3[] probes = { new Vector3(5f, 0f, 5f), new Vector3(10.5f, 0f, 5f), new Vector3(12f, 0f, 5f), new Vector3(-3f, 0f, -3f) };
            for (int i = 0; i < probes.Length; i++)
                Assert.AreEqual(HomeOcclusion.IsOnFootprint(probes[i], Square, M), HomeOcclusion.IsOnFootprint(probes[i], reversed, M), "probe " + i);
        }

        [Test]
        public void WallMargin_IsInclusiveAtExactlyTheMarginAndExcludedJustBeyond()
        {
            Assert.IsTrue(HomeOcclusion.IsOnFootprint(new Vector3(10f + M, 0f, 5f), Square, M), "exactly at the margin");
            Assert.IsFalse(HomeOcclusion.IsOnFootprint(new Vector3(10f + M + 0.05f, 0f, 5f), Square, M), "5 cm beyond the margin");
        }

        [Test]
        public void Corner_UsesDistanceToTheVertexNotABoundingBox()
        {
            // A square margin box would include (10.8, 10.8); the true distance to the corner is 1.13 m.
            Assert.IsFalse(HomeOcclusion.IsOnFootprint(new Vector3(10.8f, 0f, 10.8f), Square, M));
            Assert.IsTrue(HomeOcclusion.IsOnFootprint(new Vector3(10.6f, 0f, 10.6f), Square, M));
        }

        [Test]
        public void HitHeight_NeverChangesTheDecision()
        {
            foreach (float y in new[] { -5f, 0f, 3f, 40f })
            {
                Assert.IsTrue(HomeOcclusion.IsOnFootprint(new Vector3(5f, y, 5f), Square, M), "inside at y " + y);
                Assert.IsFalse(HomeOcclusion.IsOnFootprint(new Vector3(30f, y, 5f), Square, M), "outside at y " + y);
            }
        }

        [Test]
        public void ZeroMargin_MeansInsideThePolygonOnly()
        {
            Assert.IsTrue(HomeOcclusion.IsOnFootprint(new Vector3(5f, 0f, 5f), Square, 0f));
            Assert.IsFalse(HomeOcclusion.IsOnFootprint(new Vector3(10.1f, 0f, 5f), Square, 0f));
        }

        [Test]
        public void NeighbouringWall_MoreThanTheMarginFromTheHomeIsIgnored()
        {
            // Home at x 0..10, next house at x 12..22 (a 2 m gap): its near wall is 2 m from the home, beyond the 1 m margin.
            Assert.IsFalse(HomeOcclusion.IsOnFootprint(new Vector3(12f, 3f, 5f), Square, M));
            Assert.IsFalse(HomeOcclusion.IsOnFootprint(new Vector3(17f, 3f, 5f), Square, M));
        }
    }
}
