using System.Collections.Generic;
using HL.Contracts;

namespace HL.Core
{
    /// <summary>All residents of the running game, household first, ordered by id. Replaced as a whole on new game / load.</summary>
    public sealed class ResidentRegistry : IResidentRegistry
    {
        private readonly List<Resident> all = new List<Resident>(16);
        private readonly List<Resident> household = new List<Resident>(4);
        private readonly Dictionary<int, Resident> byId = new Dictionary<int, Resident>(16);

        /// <inheritdoc/>
        public IReadOnlyList<IResident> All { get { return all; } }
        /// <inheritdoc/>
        public IReadOnlyList<IResident> Household { get { return household; } }

        /// <inheritdoc/>
        public IResident Get(int residentId) { return Find(residentId); }

        /// <summary>The concrete resident with that id, or null.</summary>
        public Resident Find(int residentId)
        {
            Resident r;
            return byId.TryGetValue(residentId, out r) ? r : null;
        }

        internal List<Resident> AllList { get { return all; } }
        internal int Count { get { return all.Count; } }

        /// <summary>Adds a resident; keeps household first and ids ascending inside each group.</summary>
        internal bool Add(Resident resident)
        {
            if (resident == null || byId.ContainsKey(resident.Id)) return false;
            byId[resident.Id] = resident;
            int index = all.Count;
            for (int i = 0; i < all.Count; i++)
            {
                Resident o = all[i];
                bool before = resident.IsHousehold && !o.IsHousehold || (resident.IsHousehold == o.IsHousehold && resident.Id < o.Id);
                if (before) { index = i; break; }
            }
            all.Insert(index, resident);
            if (resident.IsHousehold)
            {
                int h = household.Count;
                for (int i = 0; i < household.Count; i++) if (resident.Id < household[i].Id) { h = i; break; }
                household.Insert(h, resident);
            }
            return true;
        }

        internal void Clear()
        {
            all.Clear();
            household.Clear();
            byId.Clear();
        }
    }
}
