using System.Collections.Generic;
using HL.Contracts;

namespace HL.Core
{
    /// <summary>
    /// Usable objects of street (M2) and flat (M6). Assigns ids, fills default interactions, and on removal fails every
    /// action that targets the object. Never cleared by the simulation (objects survive NewGame and Restore).
    /// </summary>
    public sealed class SmartObjectRegistry : ISmartObjectRegistry
    {
        private readonly IEventHub hub;
        private readonly IInteractionLibrary library;
        private readonly List<SmartObject> all = new List<SmartObject>(256);
        private readonly Dictionary<int, SmartObject> byId = new Dictionary<int, SmartObject>(256);
        private int nextId = 1;

        /// <summary>Called after an object is removed and before <see cref="SmartObjectUnregistered"/> is published (the simulation fails actions on it).</summary>
        internal System.Action<int> Removing;

        /// <summary>Creates an empty registry.</summary>
        public SmartObjectRegistry(IEventHub hub, IInteractionLibrary library)
        {
            this.hub = hub;
            this.library = library;
        }

        /// <inheritdoc/>
        public IReadOnlyList<SmartObject> All { get { return all; } }

        /// <inheritdoc/>
        public int Register(SmartObject smartObject)
        {
            if (smartObject == null) { HLLog.Error("SmartObjectRegistry.Register called with null"); return 0; }
            SmartObject existing;
            if (smartObject.Id != 0 && byId.TryGetValue(smartObject.Id, out existing) && ReferenceEquals(existing, smartObject))
                return smartObject.Id; // already registered
            if (smartObject.Slots == null) smartObject.Slots = new SmartSlot[0];
            for (int i = 0; i < smartObject.Slots.Length; i++)
            {
                if (smartObject.Slots[i] == null) smartObject.Slots[i] = new SmartSlot();
            }
            if (smartObject.Interactions == null)
            {
                IReadOnlyList<string> defaults = library != null ? library.DefaultsFor(smartObject.Kind) : null;
                int n = defaults != null ? defaults.Count : 0;
                var ids = new string[n];
                for (int i = 0; i < n; i++) ids[i] = defaults[i];
                smartObject.Interactions = ids;
            }
            if (string.IsNullOrEmpty(smartObject.DisplayName)) smartObject.DisplayName = smartObject.Kind.ToString();
            smartObject.Id = nextId++;
            all.Add(smartObject);
            byId[smartObject.Id] = smartObject;
            if (hub != null) hub.Publish(new SmartObjectRegistered(smartObject.Id));
            return smartObject.Id;
        }

        /// <inheritdoc/>
        public void Unregister(int smartObjectId)
        {
            SmartObject so;
            if (!byId.TryGetValue(smartObjectId, out so)) return;
            byId.Remove(smartObjectId);
            all.Remove(so);
            if (Removing != null) Removing(smartObjectId);
            if (hub != null) hub.Publish(new SmartObjectUnregistered(smartObjectId));
        }

        /// <inheritdoc/>
        public SmartObject Get(int smartObjectId)
        {
            SmartObject so;
            return byId.TryGetValue(smartObjectId, out so) ? so : null;
        }

        /// <summary>Frees every slot of every object (the roster was replaced, so all occupants are gone).</summary>
        internal void ReleaseAllSlots()
        {
            for (int i = 0; i < all.Count; i++)
            {
                SmartSlot[] slots = all[i].Slots;
                for (int s = 0; s < slots.Length; s++) slots[s].OccupantId = 0;
            }
        }
    }
}
