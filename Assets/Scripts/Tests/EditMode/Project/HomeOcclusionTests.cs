using HL.Game.CameraInput;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Project
{
    /// <summary>
    /// User request 2026-11-18: the street camera must only pull in (zoom) at the player's own house, never at other buildings.
    /// <see cref="HomeOcclusion"/> decides which occlusion hits count.
    /// </summary>
    public sealed class HomeOcclusionTests
    {
        private static readonly Vector3[] Square =
        {
            new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(10f, 0f, 10f), new Vector3(0f, 0f, 10f)
        };

        [Test]
        public void HitInsideHomeFootprintCounts()
        {
            Assert.IsTrue(HomeOcclusion.IsOnFootprint(new Vector3(5f, 12f, 5f), Square, HomeOcclusion.WallMargin));
        }

        [Test]
        public void HitOnHomeWallJustOutsideCounts()
        {
            Assert.IsTrue(HomeOcclusion.IsOnFootprint(new Vector3(10.6f, 3f, 5f), Square, HomeOcclusion.WallMargin));
        }

        [Test]
        public void HitOnAnotherBuildingIsIgnored()
        {
            Assert.IsFalse(HomeOcclusion.IsOnFootprint(new Vector3(25f, 3f, 5f), Square, HomeOcclusion.WallMargin));
            Assert.IsFalse(HomeOcclusion.IsOnFootprint(new Vector3(-5f, 3f, -5f), Square, HomeOcclusion.WallMargin));
        }

        [Test]
        public void MissingFootprintNeverCounts()
        {
            Assert.IsFalse(HomeOcclusion.IsOnFootprint(Vector3.zero, null, HomeOcclusion.WallMargin));
            Assert.IsFalse(HomeOcclusion.IsOnFootprint(Vector3.zero, new Vector3[2], HomeOcclusion.WallMargin));
        }
    }
}
