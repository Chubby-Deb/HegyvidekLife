using System.Collections.Generic;
using HL.Contracts;
using HL.Core;
using HL.Game.Street;
using UnityEngine;

namespace HL.Game.Neighbours
{
    /// <summary>
    /// EDU-2 neighbours worth talking to (docs/edu/requests/EDU-2-npc-interactions.md). Assigns the situations at a new game,
    /// adds Ask / Help / Invite to a situation neighbour's click menu (<see cref="NeighbourGates"/>), answers them with the
    /// neighbour's lines as speech bubbles, runs Help as the EDU-3 action done by both, keeps accepted schemes acting on the
    /// street, gives the wish moodlets, greets with a memory in a new episode and keeps the journal notes.
    /// The Green Office partner of switch O1 = A is the first household member (the woman, GAME_SPINE O1).
    /// </summary>
    public sealed class NeighbourService : MonoBehaviour, INeighbourService
    {
        private NeighbourModel model;
        private IEventHub hub;
        private Simulation sim;
        private bool subscribed;
        private readonly List<PendingHelp> pending = new List<PendingHelp>();

        private struct PendingHelp { public int Actor, Neighbour; public string Interaction; }

        /// <summary>The state (tests).</summary>
        public NeighbourModel Model { get { EnsureModel(); return model; } }

        /// <inheritdoc/>
        public IReadOnlyList<NeighbourNoteSave> Notes { get { EnsureModel(); return model.Notes; } }

        private void Awake() { EnsureModel(); }

        private EpisodeClimate climate;

        /// <summary>Hover readout of a situation neighbour (heat_night: expected tropical nights per year), or null.</summary>
        public string HoverLine(int residentId) { EnsureModel(); return model.HoverLine(residentId, Day, climate); }

        private void EnsureModel()
        {
            if (model == null) model = new NeighbourModel(NeighbourData.Load(), StreetPlots.Load());
            if (climate == null) climate = EpisodeClimate.Load();
        }

        private void Start()
        {
            if (!Services.TryGet(out hub)) { HLLog.Error("NeighbourService: no event hub"); return; }
            ISimulation s;
            if (Services.TryGet(out s)) sim = s as Simulation;
            if (model.Data == null || sim == null) return; // one warning was logged; neighbours behave as before
            hub.Subscribe<GameStarted>(OnGameStarted);
            hub.Subscribe<ActionEnded>(OnActionEnded);
            hub.Subscribe<HourChanged>(OnHour);
            hub.Subscribe<StreetPlotChanged>(OnPlotChanged);
            hub.Subscribe<ConversationStarted>(OnConversation);
            subscribed = true;
            NeighbourGates.Provider = AddOptions;
            NeighbourGates.Hover = HoverLine;
            if (model.Neighbours.Count == 0 && sim.Residents.All.Count > 0) AssignNow();
        }

        private void OnDestroy()
        {
            if (NeighbourGates.Provider == (System.Action<int, int, List<MenuOption>>)AddOptions) NeighbourGates.Provider = null;
            if (NeighbourGates.Hover == (System.Func<int, string>)HoverLine) NeighbourGates.Hover = null;
            if (!subscribed) return;
            hub.Unsubscribe<GameStarted>(OnGameStarted);
            hub.Unsubscribe<ActionEnded>(OnActionEnded);
            hub.Unsubscribe<HourChanged>(OnHour);
            hub.Unsubscribe<StreetPlotChanged>(OnPlotChanged);
            hub.Unsubscribe<ConversationStarted>(OnConversation);
        }

        private int Day { get { return sim != null ? sim.Clock.Day : 1; } }
        private string When { get { return sim != null ? sim.Clock.Day + ". nap, " + GameConstants.FormatClock(sim.Clock.MinuteOfDay) : ""; } }

        private static StreetService Street()
        {
            IStreetService s;
            return Services.TryGet(out s) ? s as StreetService : null;
        }

        // ---------- assignment ----------

        private void OnGameStarted(GameStarted e)
        {
            pending.Clear();
            if (e.IsNewGame || model.Neighbours.Count == 0) AssignNow();
            EvaluateWishes(false);
        }

        private void AssignNow()
        {
            var ids = new List<int>();
            foreach (IResident r in sim.Residents.All) if (!r.IsHousehold) ids.Add(r.Id);
            var add = new List<KeyValuePair<int, Trait>>();
            model.Assign(ids, (id, t) => { IResident r = sim.Residents.Get(id); return r != null && r.HasTrait(t); }, add);
            foreach (KeyValuePair<int, Trait> a in add) sim.EnsureTrait(a.Key, a.Value);
            HLLog.Info("EDU-2: " + model.Neighbours.Count + " neighbours with a situation" + (add.Count > 0 ? " (" + add.Count + " trait added)" : ""));
        }

        // ---------- menu ----------

        private void AddOptions(int actorId, int targetId, List<MenuOption> into)
        {
            NeighbourSave n = model.Of(targetId);
            if (n == null) return;
            int day = Day;
            if (model.CanAsk(targetId, day))
                into.Add(new MenuOption { Label = InteractionMenu.SocialLabel(SocialKind.AskSituation), IconKey = IconKeys.Social(SocialKind.AskAboutDay), Request = ActionRequest.Talk(targetId, SocialKind.AskSituation) });

            int plot; SmartObjectKind kind; string action;
            StreetService street = Street();
            if (n.Situation == "heat_night")
                into.Add(new MenuOption { Label = InteractionMenu.SocialLabel(SocialKind.HelpNeighbour), IconKey = IconKeys.Social(SocialKind.InviteIn), Request = ActionRequest.Talk(targetId, SocialKind.InviteIn) });
            else if (street != null && model.HelpPlan(targetId, street.Model, out plot, out kind, out action))
            {
                var help = new MenuOption { Label = InteractionMenu.SocialLabel(SocialKind.HelpNeighbour), IconKey = IconKeys.Social(SocialKind.Compliment), Request = ActionRequest.Talk(targetId, SocialKind.HelpNeighbour) };
                if (!street.Model.Available(plot, action)) { help.Enabled = false; help.DisabledReason = "Most nincs mit tenni"; }
                into.Add(help);
            }

            IReadOnlyList<IResident> household = sim.Residents.Household;
            bool greenOffice = household.Count > 0 && household[0].Id == actorId;
            if (model.CanInvite(targetId, day, greenOffice))
                into.Add(new MenuOption { Label = InteractionMenu.SocialLabel(SocialKind.InviteScheme), IconKey = IconKeys.Social(SocialKind.InviteIn), Request = ActionRequest.Talk(targetId, SocialKind.InviteScheme) });
        }

        // ---------- answers ----------

        private void OnActionEnded(ActionEnded e)
        {
            if (e.Action == null) return;
            ActionRequest r = e.Action.Request;
            if (r.Kind == ActionKind.UseObject && r.InteractionId != null) { HelpStep(e); return; }
            if (e.State != ActionState.Completed || r.Kind != ActionKind.Social) return;
            int actor = e.ResidentId, target = r.TargetResidentId;
            IResident neighbour = sim.Residents.Get(target);
            if (neighbour == null || model.Of(target) == null) return;
            int day = Day;
            switch (r.Social)
            {
                case SocialKind.AskSituation:
                {
                    string line = model.Ask(target, day, neighbour.FullName, When);
                    if (line == null) return;
                    sim.Relationships.Add(actor, target, model.Data.AskRelationship);
                    Say(target, actor, line);
                    hub.Publish(new NeighbourNoteAdded(target));
                    break;
                }
                case SocialKind.HelpNeighbour:
                    StartHelp(actor, target);
                    break;
                case SocialKind.InviteScheme:
                {
                    bool accepted;
                    string line = model.Invite(target, day, sim.Relationships.Get(actor, target), neighbour.Traits, neighbour.FullName, When, out accepted);
                    if (line == null) return;
                    Say(target, actor, line);
                    hub.Publish(new NeighbourNoteAdded(target));
                    if (accepted) ApplySchemes();
                    break;
                }
                case SocialKind.InviteIn:
                    model.InvitedIn(target, day);
                    EvaluateWishes(true);
                    break;
            }
        }

        private void StartHelp(int actor, int neighbourId)
        {
            StreetService street = Street();
            int plot; SmartObjectKind kind; string action;
            if (street == null || !model.HelpPlan(neighbourId, street.Model, out plot, out kind, out action)) return;
            StreetTarget t = street.TargetOf(plot, kind);
            if (t == null || t.SmartObjectId == 0) { HLLog.Warn("EDU-2: no " + kind + " target on plot " + plot + " for Help"); return; }
            string id = StreetModel.Prefix + action;
            IResident a = sim.Residents.Get(actor), n = sim.Residents.Get(neighbourId);
            if (a == null || a.Enqueue(ActionRequest.Use(t.SmartObjectId, id)) == null) return;
            if (n != null) n.Enqueue(ActionRequest.Use(t.SmartObjectId, id, ActionSource.Routine));
            pending.Add(new PendingHelp { Actor = actor, Neighbour = neighbourId, Interaction = id });
        }

        private void HelpStep(ActionEnded e)
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                PendingHelp p = pending[i];
                if (p.Actor != e.ResidentId || p.Interaction != e.Action.Request.InteractionId) continue;
                pending.RemoveAt(i);
                if (e.State != ActionState.Completed) return;
                IResident n = sim.Residents.Get(p.Neighbour);
                string line = model.Helped(p.Neighbour, Day, n != null ? n.FullName : "", When);
                sim.Relationships.Add(p.Actor, p.Neighbour, model.Data.HelpRelationship);
                float minutes = model.Data.HelpedHours * 60f;
                sim.GiveMoodlet(p.Actor, MoodletId.HelpedEachOther, model.Data.HelpedValue, minutes);
                sim.GiveMoodlet(p.Neighbour, MoodletId.HelpedEachOther, model.Data.HelpedValue, minutes);
                if (line != null) { Say(p.Neighbour, p.Actor, line); hub.Publish(new NeighbourNoteAdded(p.Neighbour)); }
                ApplySchemes();
                EvaluateWishes(true);
                return;
            }
        }

        private void ApplySchemes()
        {
            StreetService street = Street();
            if (street == null) return;
            foreach (int plot in model.ApplySchemes(street.Model, Day, BestRelationship)) street.RefreshPlot(plot);
        }

        /// <summary>The household member's relationship with a neighbour that is highest.</summary>
        private float BestRelationship(int neighbour)
        {
            float best = 0f;
            IReadOnlyList<IResident> household = sim.Residents.Household;
            for (int i = 0; i < household.Count; i++) best = Mathf.Max(best, sim.Relationships.Get(household[i].Id, neighbour));
            return best;
        }

        // ---------- wishes and memory ----------

        private void OnHour(HourChanged e)
        {
            if (e.Hour == 6) ApplySchemes(); // after the night: schemes keep acting each morning
            EvaluateWishes(true);
        }

        private void OnPlotChanged(StreetPlotChanged e) { EvaluateWishes(true); }

        private void EvaluateWishes(bool speak)
        {
            StreetService street = Street();
            if (street == null) return;
            int day = Day;
            foreach (NeighbourSave n in model.Neighbours)
            {
                NeighbourModel.WishState w = model.Wish(n, street.Model, day);
                IResident r = sim.Residents.Get(n.ResidentId);
                if (r == null) continue;
                sim.SetStateMoodlet(n.ResidentId, MoodletId.Finally, w == NeighbourModel.WishState.Met, model.Data.FinallyValue);
                sim.SetStateMoodlet(n.ResidentId, MoodletId.Bothered, w == NeighbourModel.WishState.Broken, model.Data.BotheredValue);
                if (w != NeighbourModel.WishState.Met || !model.TakeWishBonus(n, day)) continue;
                IReadOnlyList<IResident> household = sim.Residents.Household;
                for (int i = 0; i < household.Count; i++) sim.Relationships.Add(household[i].Id, n.ResidentId, model.Data.WishMetRelationship);
                string line = speak ? model.WishLine(n, w, day) : null;
                if (line != null && household.Count > 0) Say(n.ResidentId, household[0].Id, line);
            }
        }

        private void OnConversation(ConversationStarted e)
        {
            int neighbour = model.Of(e.TargetId) != null ? e.TargetId : model.Of(e.InitiatorId) != null ? e.InitiatorId : 0;
            int other = neighbour == e.TargetId ? e.InitiatorId : e.TargetId;
            IResident o = sim.Residents.Get(other);
            if (neighbour == 0 || o == null || !o.IsHousehold) return;
            string line = model.Greeting(neighbour, Day);
            if (line != null) Say(neighbour, other, line);
        }

        private void Say(int speaker, int listener, string line)
        {
            // a whole sentence to read (chat lines are a few words): longer than a chat bubble
            hub.Publish(new SpeechSpoken(0, speaker, listener, TopicId.Family, IconKeys.Social(SocialKind.AskAboutDay), line, GameConstants.SpeechMinutes * 2.4f));
        }

        // ---------- save ----------

        /// <inheritdoc/>
        public NeighbourStateSave Capture() { EnsureModel(); return model.Capture(); }

        /// <inheritdoc/>
        public void Restore(NeighbourStateSave save)
        {
            EnsureModel();
            pending.Clear();
            if (!model.Restore(save) && sim != null && model.Data != null) AssignNow();
        }
    }
}
