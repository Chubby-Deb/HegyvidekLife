using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Residents
{
    /// <summary>
    /// Safety net for the street smart objects. ARCHITECTURE section 7 makes M2's WorldRoot the owner: it registers benches,
    /// tram shelters and café tables from the POIs in its Start. When a game starts and the registry holds none of those
    /// kinds (M2 missing or failed), this class registers them from <see cref="IWorldData"/> with the same layout so the
    /// neighbours still have places to sit, wait and drink coffee: benches with two seats, shelters with three standing
    /// spots, café tables with two chairs (the price comes from M1's interaction definitions). It keeps their sun/shade
    /// state current every 10 game minutes. It never registers anything when M2 already did.
    /// </summary>
    public sealed class StreetSmartObjects
    {
        private const float ExposureRefreshMinutes = 10f;

        private readonly List<SmartObject> owned = new List<SmartObject>();
        private readonly List<PoiInfo> pois = new List<PoiInfo>();
        private float exposureTimer;
        private bool checkedOnce;

        /// <summary>Number of objects this fallback registered (0 when M2 provides them).</summary>
        public int OwnedCount { get { return owned.Count; } }

        /// <summary>Registers the street objects unless M2 already did. Safe to call on every game start.</summary>
        public void EnsureRegistered(ResidentServices svc)
        {
            if (svc.SmartObjects == null || svc.World == null) return;
            if (owned.Count > 0) return;
            IReadOnlyList<SmartObject> all = svc.SmartObjects.All;
            for (int i = 0; i < all.Count; i++)
            {
                SmartObjectKind k = all[i].Kind;
                if (k == SmartObjectKind.Bench || k == SmartObjectKind.TramShelter || k == SmartObjectKind.CafeTable) return;
            }

            pois.Clear();
            svc.World.GetPois(PoiKind.Bench, pois);
            for (int i = 0; i < pois.Count; i++) Register(svc, Bench(pois[i]));
            pois.Clear();
            svc.World.GetPois(PoiKind.Shelter, pois);
            for (int i = 0; i < pois.Count; i++) Register(svc, Shelter(pois[i]));
            pois.Clear();
            svc.World.GetPois(PoiKind.CafeTable, pois);
            for (int i = 0; i < pois.Count; i++) Register(svc, CafeTable(pois[i], svc.World));
            pois.Clear();

            if (!checkedOnce)
            {
                checkedOnce = true;
                if (owned.Count > 0)
                    HLLog.Warn("Residents: no street smart objects were registered by the world module; registered " + owned.Count + " from world data as a fallback");
            }
            RefreshExposure(svc);
        }

        /// <summary>Keeps the sun/shade state of the fallback objects current. Called every frame by <see cref="ResidentsRoot"/>.</summary>
        public void Tick(ResidentServices svc, float gameMinutes)
        {
            if (owned.Count == 0) return;
            exposureTimer += gameMinutes;
            if (exposureTimer < ExposureRefreshMinutes) return;
            exposureTimer = 0f;
            RefreshExposure(svc);
        }

        private void RefreshExposure(ResidentServices svc)
        {
            if (svc.Heat == null) return;
            for (int i = 0; i < owned.Count; i++)
                owned[i].Exposure = svc.Heat.SampleOutdoor(owned[i].Position + Vector3.up * 1.0f);
        }

        private void Register(ResidentServices svc, SmartObject so)
        {
            if (so == null) return;
            svc.SmartObjects.Register(so);
            owned.Add(so);
        }

        private static Vector3 Flat(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : fallback;
        }

        private static float YawOf(Vector3 forward) { return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg; }

        private static SmartObject Bench(PoiInfo poi)
        {
            Vector3 forward = Flat(poi.Forward, Vector3.forward);
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            var slots = new SmartSlot[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -0.45f : 0.45f;
                slots[i] = new SmartSlot
                {
                    ApproachPosition = poi.Position + right * side + forward * 0.85f,
                    UsePosition = poi.Position + right * side + forward * 0.3f,
                    UseYaw = YawOf(forward),
                    Posture = Posture.Sitting
                };
            }
            return new SmartObject
            {
                Kind = SmartObjectKind.Bench, DisplayName = "Bench", Position = poi.Position, Exposure = SunExposure.Sun,
                RoomId = -1, OwnerRef = poi.Id, Slots = slots
            };
        }

        private static SmartObject Shelter(PoiInfo poi)
        {
            Vector3 forward = Flat(poi.Forward, Vector3.forward);
            Vector3 along = Flat(poi.Along, Vector3.Cross(Vector3.up, forward));
            var slots = new SmartSlot[3];
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = poi.Position + along * ((i - 1) * 1.2f) + forward * 0.2f;
                slots[i] = new SmartSlot { ApproachPosition = p + forward * 0.4f, UsePosition = p, UseYaw = YawOf(forward), Posture = Posture.Standing };
            }
            return new SmartObject
            {
                Kind = SmartObjectKind.TramShelter, DisplayName = "Tram shelter", Position = poi.Position, Exposure = SunExposure.Shade,
                RoomId = -1, OwnerRef = poi.Id, Slots = slots
            };
        }

        private static SmartObject CafeTable(PoiInfo poi, IWorldData world)
        {
            Vector3 across = Flat(poi.Forward, Vector3.zero);
            if (across == Vector3.zero)
            {
                Vector3 tangent = Vector3.forward;
                if (poi.S >= 0f) tangent = Flat(world.PointOnStreet(poi.S + 1f) - world.PointOnStreet(poi.S - 1f), Vector3.forward);
                across = Vector3.Cross(Vector3.up, tangent);
            }
            var slots = new SmartSlot[2];
            for (int i = 0; i < 2; i++)
            {
                Vector3 outward = i == 0 ? across : -across;
                slots[i] = new SmartSlot
                {
                    ApproachPosition = poi.Position + outward * 1.2f,
                    UsePosition = poi.Position + outward * 0.75f,
                    UseYaw = YawOf(-outward),
                    Posture = Posture.Sitting
                };
            }
            return new SmartObject
            {
                Kind = SmartObjectKind.CafeTable, DisplayName = "Café table", Position = poi.Position, Exposure = SunExposure.Sun,
                RoomId = -1, OwnerRef = poi.Id, Slots = slots
            };
        }
    }
}
