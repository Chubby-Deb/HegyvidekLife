using HL.Contracts;
using UnityEngine;

namespace HL.Game.CameraInput
{
    /// <summary>What a pointer ray resolved to (ARCHITECTURE 8.3 step 1).</summary>
    internal struct ClickHit
    {
        /// <summary>Resolved kind; never <see cref="ClickTargetKind.None"/> when the resolve succeeded.</summary>
        public ClickTargetKind Kind;
        /// <summary>Resident or smart-object id; 0 for ground and the home shell.</summary>
        public int Id;
        /// <summary>The clickable component, or null for plain ground.</summary>
        public IClickTarget Target;
        /// <summary>World point of the hit.</summary>
        public Vector3 Point;
    }

    /// <summary>
    /// Shared ray resolution for clicks and hover: raycasts <see cref="Layers.ClickMask"/>, walks the hits nearest first,
    /// takes the first <see cref="IClickTarget"/> whose kind is not None, and otherwise the first hit on a
    /// <see cref="Layers.GroundMask"/> layer as Ground (so décor with kind None falls through to the floor behind it).
    /// Keeps a small collider → target cache so hovering does not call GetComponentInParent every frame. No allocation.
    /// </summary>
    internal sealed class ClickRaycaster
    {
        private const float MaxDistance = 2000f;
        private const int CacheSize = 8;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private readonly Collider[] cacheKeys = new Collider[CacheSize];
        private readonly IClickTarget[] cacheValues = new IClickTarget[CacheSize];
        private int cacheNext;

        /// <summary>True when the interface reference is non-null and, for Unity objects, not destroyed.</summary>
        public static bool IsAlive(IClickTarget target)
        {
            if (target is Object unityObject) return unityObject != null; // Unity null check: destroyed = dead
            return target != null;
        }

        /// <summary>Forgets cached collider lookups (call after colliders or click components may have changed).</summary>
        public void ClearCache()
        {
            for (int i = 0; i < CacheSize; i++) { cacheKeys[i] = null; cacheValues[i] = null; }
            cacheNext = 0;
        }

        /// <summary>Resolves the ray; false when nothing clickable was hit.</summary>
        public bool Resolve(Ray ray, bool useCache, out ClickHit result)
        {
            bool crown;
            Vector3 centre;
            return Resolve(ray, useCache, false, out result, out crown, out centre);
        }

        /// <summary>
        /// Same as <see cref="Resolve(Ray, bool, out ClickHit)"/>; with <paramref name="includeCrowns"/> the same raycast also
        /// reports the nearest tree crown (sphere collider on <see cref="Layers.Shade"/>, EDU-1 species hover) that lies in
        /// front of the resolved target. Crowns never become click targets.
        /// </summary>
        public bool Resolve(Ray ray, bool useCache, bool includeCrowns, out ClickHit result, out bool crownHit, out Vector3 crownCentre)
        {
            result = default;
            crownHit = false;
            crownCentre = default;
            int mask = includeCrowns ? Layers.ClickMask | (1 << Layers.Shade) : Layers.ClickMask;
            int n = Physics.RaycastNonAlloc(ray, hits, MaxDistance, mask, QueryTriggerInteraction.Collide);
            if (n <= 0) return false;
            SortByDistance(n);

            for (int i = 0; i < n; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (includeCrowns && col.gameObject.layer == Layers.Shade)
                {
                    var sphere = col as SphereCollider;
                    if (!crownHit && sphere != null)
                    {
                        crownHit = true;
                        crownCentre = sphere.transform.TransformPoint(sphere.center);
                    }
                    continue;
                }
                IClickTarget target = useCache ? Lookup(col) : col.GetComponentInParent<IClickTarget>();
                if (IsAlive(target))
                {
                    ClickTargetKind kind = target.TargetKind;
                    if (kind != ClickTargetKind.None && kind != ClickTargetKind.Ground)
                    {
                        result.Kind = kind;
                        result.Id = target.TargetId;
                        result.Target = target;
                        result.Point = hits[i].point;
                        return true;
                    }
                    if (kind == ClickTargetKind.Ground)
                    {
                        result.Kind = ClickTargetKind.Ground;
                        result.Target = target;
                        result.Point = hits[i].point;
                        return true;
                    }
                }
                if (((1 << col.gameObject.layer) & Layers.GroundMask) != 0)
                {
                    result.Kind = ClickTargetKind.Ground;
                    result.Point = hits[i].point;
                    return true;
                }
                // a non-ground collider without a usable target (e.g. décor): look behind it
            }
            return false;
        }

        private IClickTarget Lookup(Collider col)
        {
            int slot = -1;
            for (int i = 0; i < CacheSize; i++)
            {
                if (!ReferenceEquals(cacheKeys[i], col)) continue;
                var cached = cacheValues[i];
                if (cached == null || IsAlive(cached)) return cached;
                slot = i; // target destroyed: look it up again in the same slot
                break;
            }
            IClickTarget found = col.GetComponentInParent<IClickTarget>();
            if (slot < 0)
            {
                slot = cacheNext;
                cacheNext = (cacheNext + 1) % CacheSize;
            }
            cacheKeys[slot] = col;
            cacheValues[slot] = found;
            return found;
        }

        private void SortByDistance(int n)
        {
            for (int i = 1; i < n; i++)
            {
                RaycastHit h = hits[i];
                int j = i - 1;
                while (j >= 0 && hits[j].distance > h.distance)
                {
                    hits[j + 1] = hits[j];
                    j--;
                }
                hits[j + 1] = h;
            }
        }
    }
}
