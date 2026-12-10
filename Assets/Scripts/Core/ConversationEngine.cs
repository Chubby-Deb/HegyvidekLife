using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>
    /// Conversation engine (spec 5.3): forming, joining (max 4), leaving, turn sequencing (speech → reaction → next
    /// speaker), topic choice by taste and context, listener reactions with relationship / social / moodlet outcomes, and a
    /// goodbye after 3–8 turns. Driven by <see cref="Simulation.Tick"/>; deterministic with the simulation's random source.
    /// </summary>
    public sealed class ConversationEngine : IConversationService
    {
        private enum Phase { Greeting, Speech, Reaction, Goodbye }

        private sealed class Conversation
        {
            public readonly ConversationInfo Info = new ConversationInfo();
            public readonly List<float> Totals = new List<float>(GameConstants.ConversationMaxParticipants);
            public Phase Phase;
            public float Timer;
            public int TurnsTarget;
            public int ListenerId;
            public TopicId Topic;
            public TopicId PreviousTopic;
            public bool HasTopic;
            public bool HasPrevious;
            public bool PendingSet;
            public SocialKind PendingKind;
            public int PendingSpeaker;
            public int PendingListener;
            public bool InviteTurn;
            public bool ComplaintTurn;
            public int GoodbyeLeaverId;
        }

        /// <summary>Length of the greeting pause before the first line, in game minutes.</summary>
        public const float GreetingMinutes = 0.5f;

        private readonly Simulation sim;
        private readonly List<Conversation> conversations = new List<Conversation>(8);
        private readonly List<ConversationInfo> infos = new List<ConversationInfo>(8);
        private readonly float[] topicWeights = new float[TopicLibrary.Count];
        private readonly float[] speakerWeights = new float[GameConstants.ConversationMaxParticipants];
        private int nextId = 1;

        internal ConversationEngine(Simulation sim) { this.sim = sim; }

        /// <inheritdoc/>
        public IReadOnlyList<ConversationInfo> Active { get { return infos; } }

        /// <inheritdoc/>
        public ConversationInfo Get(int conversationId)
        {
            Conversation c = Find(conversationId);
            return c != null ? c.Info : null;
        }

        private Conversation Find(int conversationId)
        {
            if (conversationId == 0) return null;
            for (int i = 0; i < conversations.Count; i++) if (conversations[i].Info.Id == conversationId) return conversations[i];
            return null;
        }

        /// <summary>Turns planned for a conversation (for tests and telemetry), 0 for unknown ids.</summary>
        internal int TurnsTargetOf(int conversationId)
        {
            Conversation c = Find(conversationId);
            return c != null ? c.TurnsTarget : 0;
        }

        // ------------------------------------------------------------------ contract

        /// <inheritdoc/>
        public bool RequestWait(int initiatorId, int targetId)
        {
            Resident a = sim.ResidentsImpl.Find(initiatorId);
            Resident b = sim.ResidentsImpl.Find(targetId);
            if (a == null || b == null || a == b) return false;
            if (b.IsAway || b.IsAsleep) return false;
            if (b.ConversationId != 0) return true; // the initiator will join
            ActionItem current = b.CurrentAction;
            if (current != null && current.Request.Source == ActionSource.Player
                && !(current.Request.Kind == ActionKind.Social && current.Request.TargetResidentId == initiatorId)) return false;
            if (current != null && current.Request.Source == ActionSource.Autonomy && current.State == ActionState.Moving
                && !(current.Request.Kind == ActionKind.Social && current.Request.TargetResidentId == initiatorId))
                b.EndCurrent(ActionState.Cancelled, null);
            b.WaitUntil = sim.ClockImpl.TotalMinutes + Balance.WaitForInitiatorMinutes;
            return true;
        }

        /// <inheritdoc/>
        public SocialStartResult TryStart(int initiatorId, int targetId, SocialKind kind, out int conversationId)
        {
            conversationId = 0;
            Resident a = sim.ResidentsImpl.Find(initiatorId);
            Resident b = sim.ResidentsImpl.Find(targetId);
            if (a == null || b == null || a == b || kind == SocialKind.SayGoodbye) return SocialStartResult.Invalid;
            if (b.IsAway) return SocialStartResult.TargetAway;
            if (b.IsAsleep) return SocialStartResult.TargetAsleep;
            if (!a.HasPosition || !b.HasPosition) return SocialStartResult.TooFar;
            if ((a.Position - b.Position).sqrMagnitude > GameConstants.ConversationRange * GameConstants.ConversationRange) return SocialStartResult.TooFar;
            // review round 1 (CROSS #5): within 2 m but on the other side of a wall is not "within 2 m facing each other";
            // checked before the join and already-talking branches so joining through a wall is refused too
            if (!SocialGates.Reachable(a.Position, b.Position)) return SocialStartResult.TooFar;

            // already talking together: a directed social becomes the initiator's next line
            if (a.ConversationId != 0 && a.ConversationId == b.ConversationId)
            {
                Conversation same = Find(a.ConversationId);
                conversationId = a.ConversationId;
                if (same != null && kind != SocialKind.Chat) SetPending(same, kind, a.Id, b.Id);
                return SocialStartResult.Joined;
            }

            // join the target's conversation
            if (b.ConversationId != 0)
            {
                Conversation joined = Find(b.ConversationId);
                if (joined == null) { b.ConversationIdValue = 0; }
                else
                {
                    if (joined.Info.ParticipantIds.Count >= GameConstants.ConversationMaxParticipants) return SocialStartResult.ConversationFull;
                    if (a.ConversationId != 0) Detach(a, false);
                    joined.Info.ParticipantIds.Add(a.Id);
                    joined.Totals.Add(0f);
                    a.ConversationIdValue = joined.Info.Id;
                    conversationId = joined.Info.Id;
                    if (kind != SocialKind.Chat) SetPending(joined, kind, a.Id, b.Id);
                    sim.Hub.Publish(new ConversationJoined(joined.Info.Id, a.Id));
                    return SocialStartResult.Joined;
                }
            }

            ActionItem current = b.CurrentAction;
            if (current != null && current.Request.Source == ActionSource.Player
                && !(current.Request.Kind == ActionKind.Social && current.Request.TargetResidentId == a.Id))
                return SocialStartResult.TargetBusy;

            if (a.ConversationId != 0) Detach(a, false);
            b.BeginBeingTalkedTo(a.Id, a.GivenName);

            var c = new Conversation();
            c.Info.Id = nextId++;
            c.Info.ParticipantIds.Add(a.Id);
            c.Info.ParticipantIds.Add(b.Id);
            c.Totals.Add(0f);
            c.Totals.Add(0f);
            c.Info.SpeakerId = a.Id;
            c.Info.Centre = (a.Position + b.Position) * 0.5f;
            c.Info.TurnsDone = 0;
            c.TurnsTarget = sim.Rng.Range(Balance.TurnsMin, Balance.TurnsMax + 1);
            c.Phase = Phase.Greeting;
            c.Timer = GreetingMinutes;
            SetPending(c, kind, a.Id, b.Id);
            conversations.Add(c);
            infos.Add(c.Info);
            a.ConversationIdValue = c.Info.Id;
            b.ConversationIdValue = c.Info.Id;
            b.WaitUntil = 0;
            conversationId = c.Info.Id;
            sim.Hub.Publish(new ConversationStarted(c.Info.Id, a.Id, b.Id));
            return SocialStartResult.Started;
        }

        /// <inheritdoc/>
        public void Leave(int residentId)
        {
            Resident r = sim.ResidentsImpl.Find(residentId);
            if (r != null) Detach(r, true);
        }

        private static void SetPending(Conversation c, SocialKind kind, int speaker, int listener)
        {
            c.PendingSet = true;
            c.PendingKind = kind;
            c.PendingSpeaker = speaker;
            c.PendingListener = listener;
        }

        // ------------------------------------------------------------------ leaving and ending

        /// <summary>
        /// Takes the resident out of their conversation: chat moodlet from their running total, <see cref="ConversationLeft"/>,
        /// and (when <paramref name="completeAction"/>) completes their Social action. Ends the conversation below two.
        /// </summary>
        internal void Detach(Resident r, bool completeAction)
        {
            Conversation c = Find(r.ConversationId);
            if (c == null) { r.ConversationIdValue = 0; if (completeAction) r.CompleteSocialFromConversation(); return; }
            int index = c.Info.ParticipantIds.IndexOf(r.Id);
            if (index < 0) { r.ConversationIdValue = 0; return; }
            float total = c.Totals[index];
            c.Info.ParticipantIds.RemoveAt(index);
            c.Totals.RemoveAt(index);
            r.ConversationIdValue = 0;
            GiveChatMoodlet(r, total);
            sim.Hub.Publish(new ConversationLeft(c.Info.Id, r.Id));
            if (completeAction) r.CompleteSocialFromConversation();

            if (c.Info.ParticipantIds.Count < 2) { End(c); return; }
            if (c.GoodbyeLeaverId == r.Id) c.GoodbyeLeaverId = 0;
            bool involved = c.Info.SpeakerId == r.Id || c.ListenerId == r.Id;
            if (c.PendingSet && (c.PendingSpeaker == r.Id || c.PendingListener == r.Id)) c.PendingSet = false;
            if (involved && (c.Phase == Phase.Speech || c.Phase == Phase.Reaction || c.Phase == Phase.Goodbye))
            {
                c.Phase = Phase.Greeting; // short pause, then the next speaker
                c.Timer = GreetingMinutes;
                c.ListenerId = 0;
            }
        }

        private void End(Conversation c)
        {
            int id = c.Info.Id;
            conversations.Remove(c);
            infos.Remove(c.Info);
            // copy-free loop: participants are removed one by one from the front
            while (c.Info.ParticipantIds.Count > 0)
            {
                int rid = c.Info.ParticipantIds[0];
                float total = c.Totals[0];
                c.Info.ParticipantIds.RemoveAt(0);
                c.Totals.RemoveAt(0);
                Resident r = sim.ResidentsImpl.Find(rid);
                if (r == null) continue;
                if (r.ConversationIdValue == id) r.ConversationIdValue = 0;
                GiveChatMoodlet(r, total);
                sim.Hub.Publish(new ConversationLeft(id, rid));
                r.CompleteSocialFromConversation();
            }
            sim.Hub.Publish(new ConversationEnded(id));
        }

        private static void GiveChatMoodlet(Resident r, float total)
        {
            if (total >= Balance.NiceChatTotal) r.AddMoodlet(MoodletId.NiceChat);
            else if (total <= Balance.AwkwardChatTotal) r.AddMoodlet(MoodletId.AwkwardChat);
        }

        /// <summary>The resident says goodbye: in a pair the conversation ends after the line; in a group only they leave.</summary>
        internal void SayGoodbye(Resident r)
        {
            Conversation c = Find(r.ConversationId);
            if (c == null) return;
            c.GoodbyeLeaverId = c.Info.ParticipantIds.Count > 2 ? r.Id : 0;
            StartGoodbye(c, r.Id);
        }

        /// <summary>Ends every conversation (new game / load), publishing the usual events.</summary>
        internal void EndAll()
        {
            while (conversations.Count > 0) End(conversations[conversations.Count - 1]);
        }

        // ------------------------------------------------------------------ turns

        /// <summary>Advances every conversation by the given game minutes.</summary>
        internal void Tick(float minutes)
        {
            for (int i = conversations.Count - 1; i >= 0; i--)
            {
                if (i >= conversations.Count) continue;
                Conversation c = conversations[i];
                c.Timer -= minutes;
                if (c.Timer > 0f) continue;
                switch (c.Phase)
                {
                    case Phase.Greeting:
                        StartSpeech(c);
                        break;
                    case Phase.Speech:
                        React(c);
                        break;
                    case Phase.Reaction:
                        c.Info.TurnsDone++;
                        if (c.Info.TurnsDone >= c.TurnsTarget && !c.PendingSet) StartGoodbye(c, NextSpeaker(c));
                        else StartSpeech(c);
                        break;
                    case Phase.Goodbye:
                        FinishGoodbye(c);
                        break;
                }
            }
        }

        private void StartSpeech(Conversation c)
        {
            int speakerId, listenerId;
            SocialKind kind = SocialKind.Chat;
            if (c.PendingSet && c.Info.ParticipantIds.Contains(c.PendingSpeaker))
            {
                speakerId = c.PendingSpeaker;
                listenerId = c.Info.ParticipantIds.Contains(c.PendingListener) && c.PendingListener != speakerId ? c.PendingListener : OtherThan(c, speakerId);
                kind = c.PendingKind;
            }
            else
            {
                speakerId = c.Info.TurnsDone == 0 && c.Info.ParticipantIds.Contains(c.Info.SpeakerId) ? c.Info.SpeakerId : NextSpeaker(c);
                listenerId = ListenerFor(c, speakerId);
            }
            c.PendingSet = false;

            Resident speaker = sim.ResidentsImpl.Find(speakerId);
            if (speaker == null || listenerId == 0) { End(c); return; }

            TopicId topic;
            string line;
            c.InviteTurn = false;
            c.ComplaintTurn = false;
            switch (kind)
            {
                case SocialKind.TellJoke: topic = TopicId.Joke; line = Pick(TopicLibrary.Get(topic).Lines); break;
                case SocialKind.Compliment: topic = TopicId.Compliment; line = Pick(TopicLibrary.Get(topic).Lines); break;
                case SocialKind.ComplainAboutHeat: topic = TopicId.Heat; line = Pick(TopicLibrary.HeatComplaintLines); c.ComplaintTurn = true; break;
                case SocialKind.AskAboutDay:
                case SocialKind.AskSituation: topic = TopicId.Family; line = Pick(TopicLibrary.AskAboutDayLines); break;
                case SocialKind.InviteIn: topic = TopicId.FoodAndCafes; line = Pick(TopicLibrary.InviteInLines); c.InviteTurn = true; break;
                default:
                    topic = ChooseTopic(speaker, listenerId, c);
                    line = Pick(TopicLibrary.Get(topic).Lines);
                    break;
            }

            if (c.HasTopic) { c.PreviousTopic = c.Topic; c.HasPrevious = true; }
            c.Topic = topic;
            c.HasTopic = true;
            c.Info.SpeakerId = speakerId;
            c.ListenerId = listenerId;
            c.Phase = Phase.Speech;
            c.Timer = GameConstants.SpeechMinutes;
            sim.Hub.Publish(new SpeechSpoken(c.Info.Id, speakerId, listenerId, topic, TopicLibrary.Get(topic).IconKey, line, GameConstants.SpeechMinutes));
        }

        private void React(Conversation c)
        {
            Resident speaker = sim.ResidentsImpl.Find(c.Info.SpeakerId);
            Resident listener = sim.ResidentsImpl.Find(c.ListenerId);
            if (speaker == null || listener == null) { End(c); return; }

            float relationship = sim.RelationshipsImpl.Get(speaker.Id, listener.Id);
            float taste = listener.TasteFor(c.Topic);
            if (c.ComplaintTurn) taste += listener.HasTrait(Trait.HeatSensitive) || listener.HasTrait(Trait.Grumpy) ? 0.5f : -0.2f;
            float noise = sim.Rng.Range(-1f, 1f);
            float score = ReactionModel.Score(taste, listener.Mood, speaker.Mood, relationship, TraitTable.ReactionBias(listener.Traits), c.Topic, noise);
            ReactionType reaction = ReactionModel.ReactionFor(score, c.Topic);
            float delta = ReactionModel.DeltaFor(score);
            bool positive = ReactionModel.IsPositive(reaction);

            sim.Hub.Publish(new ReactionShown(c.Info.Id, listener.Id, speaker.Id, reaction, IconKeys.Reaction(reaction), delta, GameConstants.ReactionMinutes));

            sim.RelationshipsImpl.Add(speaker.Id, listener.Id, delta);
            AddTotal(c, speaker.Id, delta);
            AddTotal(c, listener.Id, delta);

            // social need
            float speakerGain = Balance.SocialPerTurnSpeaker * (speaker.HasTrait(Trait.Chatty) ? 1.3f : 1f);
            float listenerGain = Balance.SocialPerTurnListener * (positive ? 1f : 0.4f);
            NeedModel.Add(speaker.Needs, NeedType.Social, speakerGain);
            NeedModel.Add(listener.Needs, NeedType.Social, listenerGain);
            if (speaker.HasTrait(Trait.Chatty)) NeedModel.Add(speaker.Needs, NeedType.Fun, 1f);
            for (int i = 0; i < c.Info.ParticipantIds.Count; i++)
            {
                int pid = c.Info.ParticipantIds[i];
                if (pid == speaker.Id || pid == listener.Id) continue;
                Resident by = sim.ResidentsImpl.Find(pid);
                if (by != null) NeedModel.Add(by.Needs, NeedType.Social, Balance.SocialPerTurnBystander);
            }

            // occasional moodlets
            if (c.Topic == TopicId.Joke)
            {
                if (reaction == ReactionType.Laugh && sim.Rng.Chance(0.6f)) listener.AddMoodlet(MoodletId.Amused);
                else if ((reaction == ReactionType.Shocked || reaction == ReactionType.Annoyed) && sim.Rng.Chance(0.7f)) speaker.AddMoodlet(MoodletId.Embarrassed);
            }
            else if (c.Topic == TopicId.Compliment && reaction == ReactionType.Heart && sim.Rng.Chance(0.6f)) listener.AddMoodlet(MoodletId.Inspired);
            else if ((c.Topic == TopicId.Complaint || c.ComplaintTurn) && reaction == ReactionType.Annoyed && sim.Rng.Chance(0.5f)) listener.AddMoodlet(MoodletId.Annoyed);
            else if (c.Topic == TopicId.Books && reaction == ReactionType.Heart && sim.Rng.Chance(0.4f)) listener.AddMoodlet(MoodletId.Inspired);

            if (c.InviteTurn) HandleInvite(speaker, listener, positive);

            c.Phase = Phase.Reaction;
            c.Timer = GameConstants.ReactionMinutes;
            listener.RecomputeMood(true);
            speaker.RecomputeMood(true);
        }

        private void HandleInvite(Resident host, Resident guest, bool accepted)
        {
            if (!host.IsHousehold || guest.IsHousehold) return;
            if (accepted)
            {
                ActionItem visit = guest.Enqueue(ActionRequest.VisitHome());
                if (visit != null)
                    sim.Notify(guest.GivenName + " accepted the invitation.", NotificationKind.Social, IconKeys.Social(SocialKind.InviteIn), host.Id);
            }
            else
            {
                sim.Notify(guest.GivenName + " declined the invitation.", NotificationKind.Social, IconKeys.Social(SocialKind.InviteIn), host.Id);
            }
        }

        private void StartGoodbye(Conversation c, int speakerId)
        {
            if (!c.Info.ParticipantIds.Contains(speakerId)) speakerId = c.Info.ParticipantIds[0];
            int listenerId = ListenerFor(c, speakerId);
            c.Info.SpeakerId = speakerId;
            c.ListenerId = listenerId;
            c.Phase = Phase.Goodbye;
            c.Timer = GameConstants.SpeechMinutes;
            c.PendingSet = false;
            TopicId topic = c.HasTopic ? c.Topic : TopicId.WeekendPlans;
            sim.Hub.Publish(new SpeechSpoken(c.Info.Id, speakerId, listenerId, topic, IconKeys.Social(SocialKind.SayGoodbye),
                Pick(TopicLibrary.GoodbyeLines), GameConstants.SpeechMinutes));
        }

        private void FinishGoodbye(Conversation c)
        {
            if (c.GoodbyeLeaverId != 0)
            {
                Resident leaver = sim.ResidentsImpl.Find(c.GoodbyeLeaverId);
                c.GoodbyeLeaverId = 0;
                if (leaver != null && c.Info.ParticipantIds.Contains(leaver.Id))
                {
                    Detach(leaver, true);
                    if (conversations.Contains(c)) { c.Phase = Phase.Greeting; c.Timer = GreetingMinutes; }
                    return;
                }
            }
            End(c);
        }

        private void AddTotal(Conversation c, int residentId, float delta)
        {
            int i = c.Info.ParticipantIds.IndexOf(residentId);
            if (i >= 0) c.Totals[i] += delta;
        }

        private int OtherThan(Conversation c, int id)
        {
            for (int i = 0; i < c.Info.ParticipantIds.Count; i++) if (c.Info.ParticipantIds[i] != id) return c.Info.ParticipantIds[i];
            return 0;
        }

        /// <summary>Next speaker: in a pair the other one; in a group a weighted pick (Chatty ×2, Shy ×0.5) excluding the last speaker, preferring the last listener.</summary>
        private int NextSpeaker(Conversation c)
        {
            List<int> ids = c.Info.ParticipantIds;
            if (ids.Count == 2) return OtherThan(c, c.Info.SpeakerId);
            if (c.ListenerId != 0 && ids.Contains(c.ListenerId) && c.ListenerId != c.Info.SpeakerId && sim.Rng.Chance(0.5f)) return c.ListenerId;
            float sum = 0f;
            for (int i = 0; i < ids.Count; i++)
            {
                float w = 0f;
                if (ids[i] != c.Info.SpeakerId)
                {
                    Resident r = sim.ResidentsImpl.Find(ids[i]);
                    w = r != null ? TraitTable.SpeakerWeight(r.Traits) : 0f;
                }
                speakerWeights[i] = w;
                sum += w;
            }
            if (sum <= 0f) return OtherThan(c, c.Info.SpeakerId);
            float pick = sim.Rng.Range(0f, sum);
            for (int i = 0; i < ids.Count; i++)
            {
                pick -= speakerWeights[i];
                if (pick < 0f && speakerWeights[i] > 0f) return ids[i];
            }
            return OtherThan(c, c.Info.SpeakerId);
        }

        /// <summary>Listener: in a pair the other one; in a group usually the previous speaker (a reply), else a random other.</summary>
        private int ListenerFor(Conversation c, int speakerId)
        {
            List<int> ids = c.Info.ParticipantIds;
            if (ids.Count == 2) return OtherThan(c, speakerId);
            int previous = c.Info.SpeakerId;
            if (previous != speakerId && ids.Contains(previous) && sim.Rng.Chance(0.6f)) return previous;
            int others = ids.Count - 1;
            int k = sim.Rng.Range(0, others);
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == speakerId) continue;
                if (k == 0) return ids[i];
                k--;
            }
            return OtherThan(c, speakerId);
        }

        /// <summary>Topic for a free turn: base weight × speaker taste, boosted by the heat, damped for repeats; gossip needs acquaintance.</summary>
        private TopicId ChooseTopic(Resident speaker, int listenerId, Conversation c)
        {
            float temperature = sim.WeatherImpl.TemperatureC;
            float relationship = sim.RelationshipsImpl.Get(speaker.Id, listenerId);
            float sum = 0f;
            for (int t = 0; t < TopicLibrary.Count; t++)
            {
                TopicId id = (TopicId)t;
                TopicDef def = TopicLibrary.Get(id);
                float w = def.BaseWeight * Mathf.Max(0.1f, 1f + speaker.TasteFor(id) * 0.8f);
                if (temperature > 30f && (id == TopicId.Heat || id == TopicId.ShadeAndTrees)) w *= 1.8f;
                if (id == TopicId.Gossip && relationship < 10f) w *= 0.3f;
                if (id == TopicId.Compliment && relationship < 0f) w *= 0.3f;
                if (c.HasTopic && id == c.Topic) w *= 0.1f;
                if (c.HasPrevious && id == c.PreviousTopic) w *= 0.3f;
                topicWeights[t] = w;
                sum += w;
            }
            float pick = sim.Rng.Range(0f, sum);
            for (int t = 0; t < TopicLibrary.Count; t++)
            {
                pick -= topicWeights[t];
                if (pick < 0f) return (TopicId)t;
            }
            return TopicId.WeekendPlans;
        }

        private string Pick(string[] lines) { return lines[sim.Rng.Range(0, lines.Length)]; }
    }
}
