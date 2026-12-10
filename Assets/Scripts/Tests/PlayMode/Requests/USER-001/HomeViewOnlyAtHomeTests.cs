using System.Collections;
using HL.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HL.Tests.PlayMode.Requests.User001
{
    /// <summary>
    /// OI-29 / USER-001: "only zoom on the house the player possesses". The other half of CameraHomeOnlyZoomTests: zooming in
    /// close anywhere else on the street never switches to home view; the same close zoom at the home does. Drives the real
    /// HomeViewSwitch through ICameraRig.SetPose, the same path as the wheel zoom.
    /// </summary>
    [TestFixture]
    [Category("User001")]
    public sealed class HomeViewOnlyAtHomeTests
    {
        private const int SettleFrames = 90;
        private const float CloseZoom = 15f;      // test choice: well inside HomeViewSwitch.enterDistance (26 m)
        private const float FarFromHome = 60f;    // test choice: well outside the home plot plus its enter margin

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameTestUtil.TearDown();
            yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator CloseZoomAwayFromTheHome_NeverEntersHomeView()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IWorldData world = GameTestUtil.Get<IWorldData>();
            IHomeService home = GameTestUtil.Get<IHomeService>();
            ICameraRig rig = GameTestUtil.Get<ICameraRig>();
            home.SetHomeView(false);

            int tested = 0;
            for (float s = 20f; s < world.StreetLength - 20f; s += 25f)
            {
                Vector3 pivot = world.PointOnStreet(s);
                Vector3 f = home.FocusPoint;
                if (Mathf.Sqrt((pivot.x - f.x) * (pivot.x - f.x) + (pivot.z - f.z) * (pivot.z - f.z)) < FarFromHome) continue;
                rig.SetPose(pivot, 0f, 20f, CloseZoom);
                yield return GameTestUtil.Frames(SettleFrames);
                tested++;
                Assert.IsFalse(home.IsHomeView, "zooming in to " + CloseZoom + " m at s=" + s.ToString("0") + " (away from the home) switched to home view");
            }
            Assert.GreaterOrEqual(tested, 3, "too few street positions away from the home were testable");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator CloseZoomAtTheHome_EntersHomeView()
        {
            yield return GameTestUtil.LoadAndStartNewGame();
            IHomeService home = GameTestUtil.Get<IHomeService>();
            ICameraRig rig = GameTestUtil.Get<ICameraRig>();
            home.SetHomeView(false);
            rig.SetPose(home.FocusPoint, 0f, 30f, CloseZoom);
            yield return GameTestUtil.Frames(SettleFrames);
            Assert.IsTrue(home.IsHomeView, "the same close zoom on the player's house must enter home view (else the test above proves nothing)");
        }
    }
}
