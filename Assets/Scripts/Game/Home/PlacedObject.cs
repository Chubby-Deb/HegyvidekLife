using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Home
{
    /// <summary>
    /// Runtime component on the root of every placed catalogue item (tagged Furniture, Furniture layer). Created by
    /// <see cref="HomeRoot.AddObject"/>. It makes the item a smart object: registers a <see cref="SmartObject"/> with the
    /// item's slots converted to world space, keeps the slots in sync when the item moves and unregisters on removal.
    /// M7 finds it through <c>collider.GetComponentInParent&lt;IPlacedObject&gt;()</c>; M5 clicks it as an
    /// <see cref="IClickTarget"/> (SmartObject with the smart-object id, or None for décor).
    /// </summary>
    public sealed class PlacedObject : MonoBehaviour, IPlacedObject, IClickTarget
    {
        private PlacedObjectInfo info;
        private SmartObject smart;
        private readonly List<Renderer> renderers = new List<Renderer>(8);
        private bool viewVisible = true;
        private bool wallVisible = true;

        /// <summary>Id of the wall a wall-mounted item hangs on, −1 = none. Maintained by HomeRoot.</summary>
        internal int HostWallId = -1;

        /// <summary>Runtime record of the object (shared with <see cref="IHomeService.PlacedObjects"/>).</summary>
        public PlacedObjectInfo Info { get { return info; } }
        /// <summary>Its smart object, or null for décor or when the registry is missing.</summary>
        public SmartObject Smart { get { return smart; } }

        /// <inheritdoc/>
        public int InstanceId { get { return info != null ? info.Data.InstanceId : 0; } }
        /// <inheritdoc/>
        public ClickTargetKind TargetKind { get { return info != null && info.SmartObjectId != 0 ? ClickTargetKind.SmartObject : ClickTargetKind.None; } }
        /// <inheritdoc/>
        public int TargetId { get { return info != null ? info.SmartObjectId : 0; } }
        /// <inheritdoc/>
        public string DisplayName { get { return info != null && info.Item != null ? info.Item.DisplayName : name; } }

        /// <inheritdoc/>
        public Bounds HighlightBounds
        {
            get
            {
                bool any = false;
                var bounds = new Bounds(transform.position, Vector3.zero);
                for (int i = 0; i < renderers.Count; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    if (!any) { bounds = r.bounds; any = true; }
                    else bounds.Encapsulate(r.bounds);
                }
                if (!any && info != null && info.Item != null)
                {
                    Vector3 size = new Vector3(info.Item.Footprint.x, Mathf.Max(0.05f, info.Item.Height), info.Item.Footprint.y);
                    bounds = new Bounds(transform.TransformPoint(new Vector3(0f, size.y * 0.5f, 0f)), size);
                }
                return bounds;
            }
        }

        /// <inheritdoc/>
        public void GetHighlightRenderers(List<Renderer> into)
        {
            if (into == null) return;
            for (int i = 0; i < renderers.Count; i++) if (renderers[i] != null) into.Add(renderers[i]);
        }

        /// <summary>Sets up the component after the prefab has been instantiated under this object. Called by HomeRoot.</summary>
        internal void Initialise(PlacedObjectInfo placed, bool startVisible)
        {
            info = placed;
            renderers.Clear();
            GetComponentsInChildren(true, renderers);
            SetVisible(startVisible);
        }

        /// <summary>Shows or hides every renderer of the item (colliders stay). Called by HomeRoot on home-view changes.</summary>
        internal void SetVisible(bool show)
        {
            viewVisible = show;
            ApplyRenderers();
        }

        /// <summary>
        /// Hides a wall-mounted item while its host wall is lowered (cut away or walls down), so it does not float above the
        /// stub. Colliders stay on so build-mode picking still works. Called by <see cref="WallSegment"/>.
        /// </summary>
        internal void SetWallVisible(bool show)
        {
            wallVisible = show;
            ApplyRenderers();
        }

        private void ApplyRenderers()
        {
            bool on = viewVisible && wallVisible;
            for (int i = 0; i < renderers.Count; i++) if (renderers[i] != null) renderers[i].enabled = on;
        }

        /// <summary>
        /// Registers the smart object for a non-décor item. <paramref name="registry"/> may be null (then the item stays
        /// décor-like and an [HL] warning is logged by the caller).
        /// </summary>
        internal void RegisterSmartObject(ISmartObjectRegistry registry)
        {
            if (info == null || info.Item == null || info.Item.Kind == SmartObjectKind.None || registry == null) return;
            SlotDef[] defs = info.Item.Slots ?? new SlotDef[0];
            var slots = new SmartSlot[defs.Length];
            for (int i = 0; i < defs.Length; i++) slots[i] = new SmartSlot();
            smart = new SmartObject
            {
                Kind = info.Item.Kind,
                DisplayName = info.Item.DisplayName,
                Exposure = SunExposure.Indoors,
                RoomId = info.RoomId,
                OwnerRef = info.Data.InstanceId,
                Slots = slots,
                Interactions = null,
            };
            UpdateSmartPose();
            info.SmartObjectId = registry.Register(smart);
        }

        /// <summary>Unregisters the smart object (M1 fails actions that use it). Called by HomeRoot before destroying the item.</summary>
        internal void UnregisterSmartObject(ISmartObjectRegistry registry)
        {
            if (info == null || info.SmartObjectId == 0) { smart = null; return; }
            if (registry != null) registry.Unregister(info.SmartObjectId);
            info.SmartObjectId = 0;
            smart = null;
        }

        /// <summary>Recomputes the smart object's world position, room and slot poses from the transform (after a move).</summary>
        internal void UpdateSmartPose()
        {
            if (smart == null || info == null || info.Item == null) return;
            smart.Position = transform.position;
            smart.RoomId = info.RoomId;
            SlotDef[] defs = info.Item.Slots;
            if (defs == null) return;
            float baseYaw = transform.eulerAngles.y;
            for (int i = 0; i < defs.Length && i < smart.Slots.Length; i++)
            {
                SmartSlot slot = smart.Slots[i];
                Vector3 approach = transform.TransformPoint(new Vector3(defs[i].Approach.x, 0f, defs[i].Approach.z));
                approach.y = transform.position.y - info.Data.Y;     // approach points are on the floor
                slot.ApproachPosition = approach;
                slot.UsePosition = transform.TransformPoint(defs[i].Use);
                slot.UseYaw = Mathf.Repeat(baseYaw + defs[i].UseYaw, 360f);
                slot.Posture = defs[i].Posture;
            }
        }

        /// <summary>World unit vector of the item's front (+Z of the item frame), horizontal.</summary>
        internal Vector3 FrontWorld
        {
            get
            {
                Vector3 f = transform.forward;
                f.y = 0f;
                return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            }
        }
    }
}
