using System.Collections.Generic;
using HL.Contracts;

namespace HL.Core
{
    /// <summary>
    /// Context-menu options for a click (spec 5.3, 5.6): Ground → "Go here"; smart object → its interactions (disabled with a
    /// reason when occupied, unavailable or unaffordable); resident → the directed socials that apply; home shell → "Go home".
    /// Only household actors get options.
    /// </summary>
    public sealed class InteractionMenu : IInteractionMenu
    {
        /// <summary>Disabled reason: every slot is taken.</summary>
        public const string ReasonOccupied = "Occupied";
        /// <summary>Disabled reason: switched off by the owner (e.g. no TV faces the seat).</summary>
        public const string ReasonUnavailable = "Not available here";
        /// <summary>Disabled reason: the household cannot pay.</summary>
        public const string ReasonNoMoney = "Not enough money";
        /// <summary>Disabled reason: the other resident sleeps.</summary>
        public const string ReasonAsleep = "Asleep";
        /// <summary>Disabled reason: the conversation has four people.</summary>
        public const string ReasonFull = "Conversation is full";
        /// <summary>Disabled reason: busy with a player order.</summary>
        public const string ReasonBusy = "Busy";

        private static readonly SocialKind[] directed =
        {
            SocialKind.Chat, SocialKind.TellJoke, SocialKind.Compliment, SocialKind.ComplainAboutHeat, SocialKind.AskAboutDay,
            SocialKind.InviteIn, SocialKind.SayGoodbye
        };

        private readonly Simulation sim;

        internal InteractionMenu(Simulation sim) { this.sim = sim; }

        /// <summary>English menu label of a directed social.</summary>
        public static string SocialLabel(SocialKind kind)
        {
            switch (kind)
            {
                case SocialKind.Chat: return "Chat";
                case SocialKind.TellJoke: return "Tell a joke";
                case SocialKind.Compliment: return "Compliment";
                case SocialKind.ComplainAboutHeat: return "Complain about the heat";
                case SocialKind.AskAboutDay: return "Ask about their day";
                case SocialKind.InviteIn: return "Invite in";
                case SocialKind.AskSituation: return "Megkérdezem, hogy van";
                case SocialKind.HelpNeighbour: return "Segítek neki";
                case SocialKind.InviteScheme: return "Meghívom a programba";
                case SocialKind.SayGoodbye: return "Say goodbye";
                default: return kind.ToString();
            }
        }

        /// <inheritdoc/>
        public void BuildOptions(ContextMenuRequest request, List<MenuOption> into)
        {
            if (into == null) return;
            into.Clear();
            Resident actor = sim.ResidentsImpl.Find(request.ActorId);
            if (actor == null || !actor.IsHousehold) return;

            switch (request.TargetKind)
            {
                case ClickTargetKind.Ground:
                    into.Add(new MenuOption { Label = "Go here", IconKey = IconKeys.GoHere, Request = ActionRequest.GoTo(request.WorldPoint) });
                    break;
                case ClickTargetKind.HomeShell:
                    into.Add(new MenuOption { Label = "Go home", IconKey = IconKeys.GoHome, Request = ActionRequest.GoHome() });
                    break;
                case ClickTargetKind.SmartObject:
                    AddObjectOptions(actor, sim.SmartObjectsImpl.Get(request.TargetId), into);
                    break;
                case ClickTargetKind.Resident:
                    AddSocialOptions(actor, sim.ResidentsImpl.Find(request.TargetId), into);
                    break;
            }
        }

        private void AddObjectOptions(Resident actor, SmartObject so, List<MenuOption> into)
        {
            if (so == null || so.Interactions == null) return;
            bool occupied = so.Slots.Length > 0 && so.FreeSlotCount == 0 && so.SlotOf(actor.Id) < 0;
            for (int i = 0; i < so.Interactions.Length; i++)
            {
                InteractionDef def = sim.Library.Get(so.Interactions[i]);
                if (def == null) continue;
                var option = new MenuOption
                {
                    Label = def.Cost > 0 ? def.Label + " (" + GameConstants.FormatMoney(def.Cost) + ")" : def.Label,
                    IconKey = def.IconKey,
                    Request = ActionRequest.Use(so.Id, def.Id)
                };
                if (!so.IsAvailable(def.Id)) Disable(option, ReasonUnavailable);
                else if (occupied) Disable(option, ReasonOccupied);
                else if (def.Cost > 0 && !sim.EconomyImpl.CanAfford(def.Cost)) Disable(option, ReasonNoMoney);
                into.Add(option);
            }
        }

        private void AddSocialOptions(Resident actor, Resident target, List<MenuOption> into)
        {
            if (target == null || target == actor || target.IsAway) return;
            bool together = actor.ConversationId != 0 && actor.ConversationId == target.ConversationId;
            ConversationInfo info = target.ConversationId != 0 ? sim.ConversationsImpl.Get(target.ConversationId) : null;
            bool full = !together && info != null && info.ParticipantIds.Count >= GameConstants.ConversationMaxParticipants;
            ActionItem busy = target.CurrentAction;
            bool targetBusy = !together && target.ConversationId == 0 && busy != null && busy.Request.Source == ActionSource.Player
                              && !(busy.Request.Kind == ActionKind.Social && busy.Request.TargetResidentId == actor.Id);

            for (int i = 0; i < directed.Length; i++)
            {
                SocialKind kind = directed[i];
                if (kind == SocialKind.SayGoodbye && !together) continue;
                if (kind == SocialKind.InviteIn && (target.IsHousehold || target.RoomId >= 0)) continue;
                var option = new MenuOption
                {
                    Label = SocialLabel(kind),
                    IconKey = IconKeys.Social(kind),
                    Request = ActionRequest.Talk(target.Id, kind)
                };
                if (kind != SocialKind.SayGoodbye)
                {
                    if (target.IsAsleep) Disable(option, ReasonAsleep);
                    else if (full) Disable(option, ReasonFull);
                    else if (targetBusy) Disable(option, ReasonBusy);
                }
                into.Add(option);
            }
            if (!target.IsHousehold) NeighbourGates.AddOptions(actor.Id, target.Id, into); // EDU-2 Ask / Help / Invite
        }

        private static void Disable(MenuOption option, string reason)
        {
            option.Enabled = false;
            option.DisabledReason = reason;
        }
    }
}
