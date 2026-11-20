using System;
using System.Collections.Generic;
using System.Reflection;
using HL.Contracts;

namespace HL.Game.UI
{
    /// <summary>
    /// Tracks which modal panels are open and turns that into <see cref="IInputService.SetBlocked"/> reasons ("menu",
    /// "start", "help") and the <see cref="HoldReasons.Menu"/> clock hold. Several panels may share a reason; the block or
    /// hold stays until the last one closes. Applies again when a late service appears.
    /// </summary>
    public sealed class UiModals
    {
        /// <summary>Input block reason of the pause/settings menus and dialogs.</summary>
        public const string MenuReason = "menu";
        /// <summary>Input block reason of the start screen.</summary>
        public const string StartReason = "start";
        /// <summary>Input block reason of the help overlay.</summary>
        public const string HelpReason = "help";

        private struct Entry
        {
            public string Reason;
            public bool Hold;
        }

        private readonly Dictionary<string, Entry> open = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly Dictionary<string, bool> appliedBlocks = new Dictionary<string, bool>(StringComparer.Ordinal);
        private bool appliedHold;
        private IInputService input;
        private IClock clock;

        /// <summary>True while any modal is open.</summary>
        public bool AnyOpen { get { return open.Count > 0; } }

        /// <summary>True when the named modal is open.</summary>
        public bool IsOpen(string id) { return open.ContainsKey(id); }

        /// <summary>Opens or closes a modal: <paramref name="reason"/> is its input block reason; <paramref name="holdClock"/> stops time while open.</summary>
        public void Set(string id, bool isOpen, string reason, bool holdClock)
        {
            if (isOpen) open[id] = new Entry { Reason = reason, Hold = holdClock };
            else open.Remove(id);
            Apply(false);
        }

        /// <summary>Re-applies blocks and hold (call when services may have appeared). <paramref name="force"/> re-sends everything.</summary>
        public void Apply(bool force)
        {
            bool newInput = false;
            if (input == null) newInput = Services.TryGet(out input);
            if (clock == null) Services.TryGet(out clock);
            if (newInput) force = true;

            ApplyBlock(MenuReason, force);
            ApplyBlock(StartReason, force);
            ApplyBlock(HelpReason, force);

            bool hold = false;
            foreach (var e in open.Values) if (e.Hold) { hold = true; break; }
            if (clock != null && (force || hold != appliedHold))
            {
                // Releasing a hold we never set is harmless; setting it only when it changed avoids SpeedChanged spam.
                if (hold || appliedHold || force) clock.SetHold(HoldReasons.Menu, hold);
                appliedHold = hold;
            }
        }

        private void ApplyBlock(string reason, bool force)
        {
            bool want = false;
            foreach (var e in open.Values) if (e.Reason == reason) { want = true; break; }
            bool was;
            appliedBlocks.TryGetValue(reason, out was);
            if (input == null) return;
            if (!force && was == want) return;
            input.SetBlocked(reason, want);
            appliedBlocks[reason] = want;
        }
    }

    /// <summary>
    /// Optional members of M7's build service that are documented in <c>docs/modules/M7.md</c> and requested for
    /// <see cref="IBuildService"/> in <c>docs/requests/M7.md</c> / <c>docs/requests/M8.md</c> (<c>CurrentIssue</c>,
    /// <c>GetPaintCost</c>, <c>HoverRoomId</c>). Bound once by name to allocation-free delegates so M8 compiles and runs
    /// whether or not the contract has been extended yet; each member degrades gracefully when absent.
    /// </summary>
    public sealed class BuildServiceExtras
    {
        private readonly Func<PlacementIssue> currentIssue;
        private readonly Func<int, string, int> paintCost;
        private readonly Func<int> hoverRoom;

        /// <summary>True when the live placement issue is available.</summary>
        public bool HasIssue { get { return currentIssue != null; } }
        /// <summary>True when exact paint costs are available.</summary>
        public bool HasPaintCost { get { return paintCost != null; } }
        /// <summary>True when the room under the pointer is available.</summary>
        public bool HasHoverRoom { get { return hoverRoom != null; } }

        /// <summary>Binds to the given service (null gives an empty adapter).</summary>
        public BuildServiceExtras(IBuildService service)
        {
            if (service == null) return;
            Type t = service.GetType();
            currentIssue = BindGetter<PlacementIssue>(service, t, "CurrentIssue");
            hoverRoom = BindGetter<int>(service, t, "HoverRoomId");
            MethodInfo m = t.GetMethod("GetPaintCost", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int), typeof(string) }, null);
            if (m != null && m.ReturnType == typeof(int))
                paintCost = (Func<int, string, int>)Delegate.CreateDelegate(typeof(Func<int, string, int>), service, m, false);
            if (currentIssue == null || paintCost == null || hoverRoom == null)
                HLLog.Warn("UI: build service lacks some optional members (CurrentIssue/GetPaintCost/HoverRoomId); the build panel shows less detail");
        }

        /// <summary>Why the ghost cannot be placed now (None when valid or unknown).</summary>
        public PlacementIssue CurrentIssue { get { return currentIssue != null ? currentIssue() : PlacementIssue.None; } }

        /// <summary>Room under the pointer, −1 when none or unknown.</summary>
        public int HoverRoomId { get { return hoverRoom != null ? hoverRoom() : -1; } }

        /// <summary>Exact price of a finish in a room, or −1 when the service cannot tell.</summary>
        public int PaintCost(int roomId, string finishId)
        {
            return paintCost != null ? paintCost(roomId, finishId) : -1;
        }

        private static Func<T> BindGetter<T>(object target, Type type, string name)
        {
            PropertyInfo p = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p == null || p.PropertyType != typeof(T)) return null;
            MethodInfo getter = p.GetGetMethod();
            if (getter == null) return null;
            return (Func<T>)Delegate.CreateDelegate(typeof(Func<T>), target, getter, false);
        }
    }
}
