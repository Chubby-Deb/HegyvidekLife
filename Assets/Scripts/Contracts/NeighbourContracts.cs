using System;
using System.Collections.Generic;

namespace HL.Contracts
{
    /// <summary>
    /// Scene-side extra menu options on a neighbour (EDU-2 Ask / Help / Invite), like <see cref="SocialGates"/>: Core's
    /// InteractionMenu calls <see cref="AddOptions"/> after the directed socials; HL.Game.Neighbours installs the provider.
    /// </summary>
    public static class NeighbourGates
    {
        /// <summary>Adds options for (actor, neighbour) to the list; null = none.</summary>
        public static Action<int, int, List<MenuOption>> Provider;

        /// <summary>Evaluates <see cref="Provider"/>; a throwing provider adds nothing.</summary>
        public static void AddOptions(int actorId, int targetId, List<MenuOption> into)
        {
            Action<int, int, List<MenuOption>> p = Provider;
            if (p == null || into == null) return;
            try { p(actorId, targetId, into); }
            catch (Exception e) { HLLog.Exception("NeighbourGates.Provider", e); }
        }

        /// <summary>Extra hover line for a resident (EDU-2 hover readout); null = none.</summary>
        public static Func<int, string> Hover;

        /// <summary>Evaluates <see cref="Hover"/>; null when none or it throws.</summary>
        public static string HoverLine(int residentId)
        {
            Func<int, string> h = Hover;
            if (h == null) return null;
            try { return h(residentId); }
            catch (Exception e) { HLLog.Exception("NeighbourGates.Hover", e); return null; }
        }
    }

    /// <summary>One remembered event with a neighbour (EDU-2 §2 "Remember").</summary>
    [Serializable]
    public sealed class NeighbourEventSave
    {
        /// <summary>Episode and day of the event.</summary>
        public int Episode, Day;
        /// <summary>ask, help, invite_yes, invite_no.</summary>
        public string Action;
    }

    /// <summary>A line a neighbour said, for the journal's "Szomszédok" page.</summary>
    [Serializable]
    public sealed class NeighbourNoteSave
    {
        /// <summary>Speaker's full name.</summary>
        public string Name;
        /// <summary>The line in their words.</summary>
        public string Line;
        /// <summary>Game date text when it was said.</summary>
        public string When;
    }

    /// <summary>One situation neighbour's EDU-2 state.</summary>
    [Serializable]
    public sealed class NeighbourSave
    {
        /// <summary>Situation id of neighbour_situations.json.</summary>
        public string Situation;
        /// <summary>Resident id of the neighbour.</summary>
        public int ResidentId;
        /// <summary>Day of the last Ask (0 = never).</summary>
        public int LastAskDay;
        /// <summary>Episode in which the Ask relationship bonus was given (-1 = never).</summary>
        public int AskBonusEpisode = -1;
        /// <summary>Day of the last refused invite (0 = none).</summary>
        public int RefusedDay;
        /// <summary>Episode the scheme was accepted in (-1 = not accepted).</summary>
        public int SchemeEpisode = -1;
        /// <summary>Episode the wish-met relationship bonus was given (-1 = never).</summary>
        public int WishBonusEpisode = -1;
        /// <summary>Day a wish was met by an event rather than a world state (heat_night: invited in on a heatwave day).</summary>
        public int WishMetDay;
        /// <summary>Last episode whose greeting was shown (-1 = none).</summary>
        public int GreetedEpisode = -1;
        /// <summary>Helps done for this neighbour (fruit_tree keeps collecting after one, EDU-2 §9).</summary>
        public int HelpCount;
        /// <summary>Events, oldest first.</summary>
        public NeighbourEventSave[] Events = new NeighbourEventSave[0];
    }

    /// <summary>EDU-2 part of a save (<see cref="SaveGame.Neighbours"/>).</summary>
    [Serializable]
    public sealed class NeighbourStateSave
    {
        /// <summary>The situation neighbours.</summary>
        public NeighbourSave[] Neighbours = new NeighbourSave[0];
        /// <summary>Journal notes, oldest first.</summary>
        public NeighbourNoteSave[] Notes = new NeighbourNoteSave[0];
        /// <summary>Random state for invite answers.</summary>
        public int Rolls;
    }

    /// <summary>
    /// EDU-2 neighbours worth talking to. Implemented by HL.Game.Neighbours.NeighbourService (registered by GameBootstrap).
    /// </summary>
    public interface INeighbourService
    {
        /// <summary>The journal notes, oldest first.</summary>
        IReadOnlyList<NeighbourNoteSave> Notes { get; }
        /// <summary>The state for a save.</summary>
        NeighbourStateSave Capture();
        /// <summary>Replaces the state from a save (null = assign afresh at the next new game).</summary>
        void Restore(NeighbourStateSave save);
    }

    /// <summary>A neighbour said a line that went into the journal. Published by HL.Game.Neighbours.</summary>
    public struct NeighbourNoteAdded
    {
        /// <summary>Speaker.</summary>
        public readonly int ResidentId;
        /// <summary>Creates the event.</summary>
        public NeighbourNoteAdded(int residentId) { ResidentId = residentId; }
    }
}
