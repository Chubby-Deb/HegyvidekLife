using System;
using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.CameraInput
{
    /// <summary>
    /// The selected resident (spec 5.6). Implements <see cref="ISelectionService"/>; publishes <see cref="SelectionChanged"/>
    /// whenever the selection really changes. Clears itself on <see cref="ResidentsReset"/> and when the selected resident
    /// goes away (<see cref="ResidentAwayChanged"/>). Registered by <see cref="CameraInputRoot"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SelectionService : MonoBehaviour, ISelectionService
    {
        private IResidentRegistry residents;
        private IAudioService audioService;
        private bool warnedNoRegistry;
        private int selectedId;

        private Action<ResidentsReset> onResidentsReset;
        private Action<ResidentAwayChanged> onAwayChanged;

        // ------------------------------------------------------------------ ISelectionService

        /// <inheritdoc/>
        public int SelectedId => selectedId;

        /// <inheritdoc/>
        public IResident Selected
        {
            get
            {
                if (selectedId == 0) return null;
                var registry = Registry;
                return registry != null ? registry.Get(selectedId) : null;
            }
        }

        /// <inheritdoc/>
        public bool CanControlSelected
        {
            get
            {
                var r = Selected;
                return r != null && r.IsHousehold && !r.IsAway;
            }
        }

        /// <inheritdoc/>
        public void Select(int residentId)
        {
            SelectInternal(residentId, true);
        }

        /// <inheritdoc/>
        public void CycleHousehold()
        {
            var registry = Registry;
            if (registry == null) return;
            IReadOnlyList<IResident> household = registry.Household;
            int count = household != null ? household.Count : 0;
            if (count == 0) return;

            int current = -1;
            for (int i = 0; i < count; i++)
            {
                if (household[i] != null && household[i].Id == selectedId) { current = i; break; }
            }
            for (int step = 1; step <= count; step++)
            {
                var next = household[(current + step + count) % count];
                if (next == null || next.IsAway) continue;
                SelectInternal(next.Id, true);
                return;
            }
        }

        // ------------------------------------------------------------------ module-internal

        /// <summary>Selects without validation noise; <paramref name="playSound"/> = false for automatic selections (game start).</summary>
        internal void SelectInternal(int residentId, bool playSound)
        {
            if (residentId < 0) residentId = 0;
            if (residentId != 0)
            {
                var registry = Registry;
                if (registry == null) return;
                var resident = registry.Get(residentId);
                if (resident == null)
                {
                    HLLog.Warn("Select(" + residentId + "): no such resident");
                    return;
                }
                if (resident.IsAway) return; // hidden neighbours cannot be selected
            }
            if (residentId == selectedId) return;

            selectedId = residentId;
            Services.Events.Publish(new SelectionChanged(residentId));
            if (playSound && residentId != 0)
            {
                if (audioService == null) Services.TryGet(out audioService);
                if (audioService != null) audioService.Play(UiSound.Select);
            }
        }

        // ------------------------------------------------------------------ lifecycle

        private void Start()
        {
            Services.TryGet(out residents);
            if (!Services.TryGet(out audioService)) HLLog.Warn("SelectionService: IAudioService is not registered; selection is silent");
            var hub = Services.Events;
            onResidentsReset = OnResidentsReset;
            onAwayChanged = OnAwayChanged;
            hub.Subscribe(onResidentsReset);
            hub.Subscribe(onAwayChanged);
        }

        private void OnDestroy()
        {
            var hub = Services.Events;
            if (onResidentsReset != null) hub.Unsubscribe(onResidentsReset);
            if (onAwayChanged != null) hub.Unsubscribe(onAwayChanged);
            Services.Unregister<ISelectionService>(this);
        }

        private IResidentRegistry Registry
        {
            get
            {
                if (residents == null && !Services.TryGet(out residents) && !warnedNoRegistry)
                {
                    HLLog.Error("SelectionService: IResidentRegistry is not registered; nothing can be selected");
                    warnedNoRegistry = true;
                }
                return residents;
            }
        }

        private void OnResidentsReset(ResidentsReset e)
        {
            if (selectedId == 0) return;
            selectedId = 0; // every earlier IResident is dead; do not look the old id up
            Services.Events.Publish(new SelectionChanged(0));
        }

        private void OnAwayChanged(ResidentAwayChanged e)
        {
            if (e.IsAway && e.ResidentId == selectedId) SelectInternal(0, false);
        }
    }
}
