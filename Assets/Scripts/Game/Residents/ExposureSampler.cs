using HL.Contracts;
using UnityEngine;

namespace HL.Game.Residents
{
    /// <summary>
    /// Every <see cref="GameConstants.ExposureSampleSeconds"/> real seconds reports the resident's sun exposure and room to
    /// Core (ARCHITECTURE 8.1 step 5): indoors inside the flat, otherwise a sun ray from the chest through
    /// <see cref="IHeatService.SampleOutdoor"/>. Samples are staggered per resident so the raycasts spread over frames.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ExposureSampler : MonoBehaviour
    {
        private const float SittingChest = 0.95f;
        private const float LyingChest = 0.75f;

        private IResident resident;
        private ResidentServices svc;
        private ResidentView view;
        private float timer;

        /// <summary>Last reported exposure.</summary>
        public SunExposure Exposure { get; private set; }
        /// <summary>Last reported room id (−1 outdoors).</summary>
        public int RoomId { get; private set; }

        /// <summary>Binds the sampler. Called by <see cref="ResidentView.Initialize"/>.</summary>
        public void Initialize(IResident target, ResidentServices services, ResidentView ownerView)
        {
            resident = target;
            svc = services;
            view = ownerView;
            RoomId = -1;
            Exposure = SunExposure.Shade;
            timer = GameConstants.ExposureSampleSeconds * ResidentAgent.Hash01(target.Id, 3);
        }

        private void Update()
        {
            if (resident == null || view == null || !view.IsVisible) return;
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer += GameConstants.ExposureSampleSeconds;
            if (timer < 0f) timer = GameConstants.ExposureSampleSeconds;
            SampleNow();
        }

        /// <summary>Samples and reports immediately (spawn, coming out of a door).</summary>
        public void SampleNow()
        {
            if (resident == null) return;
            Vector3 feet = transform.position;
            if (svc.Home != null && svc.Home.IsInside(feet))
            {
                Report(SunExposure.Indoors, svc.Home.RoomAt(feet));
                return;
            }
            SunExposure exposure = SunExposure.Shade;
            if (svc.Heat != null)
            {
                float chest = resident.Posture == Posture.Sitting ? SittingChest
                    : resident.Posture == Posture.Lying ? LyingChest : GameConstants.ChestHeight;
                exposure = svc.Heat.SampleOutdoor(feet + Vector3.up * chest);
            }
            Report(exposure, -1);
        }

        /// <summary>Reports "inside their building" for a neighbour who went away.</summary>
        public void ReportAway()
        {
            if (resident != null) Report(SunExposure.Indoors, -1);
        }

        private void Report(SunExposure exposure, int roomId)
        {
            Exposure = exposure;
            RoomId = roomId;
            resident.SetEnvironment(exposure, roomId);
        }
    }
}
