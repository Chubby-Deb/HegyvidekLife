using System.Collections.Generic;
using HL.Contracts;
using HL.Core;
using NUnit.Framework;
using UnityEngine;

namespace HL.Tests.EditMode.Core
{
    /// <summary>Spec 5.3: topics, reactions, turn sequencing, joining/leaving, goodbye, relationship and social outcomes.</summary>
    public class ConversationTests
    {
        // ------------------------------------------------------------------ topic data

        [Test]
        public void SixteenTopicsEachWithThreeLinesTagsAndIcon()
        {
            Assert.AreEqual(16, TopicLibrary.Count);
            var lines = new HashSet<string>();
            for (int t = 0; t < TopicLibrary.Count; t++)
            {
                TopicDef def = TopicLibrary.Get((TopicId)t);
                Assert.AreEqual((TopicId)t, def.Id);
                Assert.GreaterOrEqual(def.Lines.Length, 3, def.Id + " has 3+ lines");
                Assert.IsNotEmpty(def.Tags, def.Id + " has taste tags");
                Assert.IsFalse(string.IsNullOrEmpty(def.IconKey), def.Id + " has an icon");
                Assert.Greater(def.BaseWeight, 0f);
                for (int l = 0; l < def.Lines.Length; l++)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(def.Lines[l]));
                    Assert.LessOrEqual(def.Lines[l].Length, 90, "short line: " + def.Lines[l]);
                    Assert.IsTrue(lines.Add(def.Lines[l]), "duplicate line: " + def.Lines[l]);
                }
            }
            Assert.GreaterOrEqual(TopicLibrary.GoodbyeLines.Length, 3);
        }

        [Test]
        public void TraitTastesFollowTags()
        {
            var bookish = new List<Trait> { Trait.Bookish };
            var sporty = new List<Trait> { Trait.Sporty };
            var grumpy = new List<Trait> { Trait.Grumpy };
            var cheerful = new List<Trait> { Trait.Cheerful };
            Assert.Greater(TraitTable.TopicTaste(bookish, TopicId.Books), 0.5f);
            Assert.Less(TraitTable.TopicTaste(bookish, TopicId.Football), 0f);
            Assert.Greater(TraitTable.TopicTaste(sporty, TopicId.Football), 0.5f);
            Assert.Less(TraitTable.TopicTaste(grumpy, TopicId.Joke), 0f);
            Assert.Greater(TraitTable.TopicTaste(cheerful, TopicId.Joke), 0f);
            Assert.Greater(TraitTable.TopicTaste(grumpy, TopicId.Complaint), 0f);
        }

        // ------------------------------------------------------------------ reaction model

        [Test]
        public void LikedTopicGivesPositiveDeltaDislikedNegative()
        {
            float liked = ReactionModel.Score(1f, 0f, 0f, 0f, 0f, TopicId.Books, 0f);
            float disliked = ReactionModel.Score(-1f, 0f, 0f, 0f, 0f, TopicId.Books, 0f);
            Assert.Greater(ReactionModel.DeltaFor(liked), 0f);
            Assert.Less(ReactionModel.DeltaFor(disliked), 0f);
            Assert.IsTrue(ReactionModel.IsPositive(ReactionModel.ReactionFor(liked, TopicId.Books)));
            Assert.IsFalse(ReactionModel.IsPositive(ReactionModel.ReactionFor(disliked, TopicId.Books)));
        }

        [Test]
        public void RelationshipDeltaIsMonotoneAndWithinMinus5To8()
        {
            float previous = float.NegativeInfinity;
            for (float s = -8f; s <= 8f; s += 0.05f)
            {
                float d = ReactionModel.DeltaFor(s);
                Assert.That(d, Is.InRange(-5f, 8f));
                Assert.GreaterOrEqual(d, previous - 1e-4f, "monotone at " + s);
                previous = d;
            }
            Assert.AreEqual(8f, ReactionModel.DeltaFor(100f), 1e-3f);
            Assert.AreEqual(-5f, ReactionModel.DeltaFor(-100f), 1e-3f);
        }

        [Test]
        public void ReactionTypesByScore()
        {
            Assert.AreEqual(ReactionType.Heart, ReactionModel.ReactionFor(3f, TopicId.Music));
            Assert.AreEqual(ReactionType.Laugh, ReactionModel.ReactionFor(3f, TopicId.Joke));
            Assert.AreEqual(ReactionType.Nod, ReactionModel.ReactionFor(1f, TopicId.Music));
            Assert.AreEqual(ReactionType.Shrug, ReactionModel.ReactionFor(0f, TopicId.Music));
            Assert.AreEqual(ReactionType.Annoyed, ReactionModel.ReactionFor(-1f, TopicId.Music));
            Assert.AreEqual(ReactionType.Shocked, ReactionModel.ReactionFor(-3f, TopicId.Joke));
        }

        [Test]
        public void BetterRelationshipAndMoodImproveTheScore()
        {
            float cold = ReactionModel.Score(0f, 0f, 0f, -50f, 0f, TopicId.Tram, 0f);
            float warm = ReactionModel.Score(0f, 0f, 0f, 60f, 0f, TopicId.Tram, 0f);
            float grumpyMood = ReactionModel.Score(0f, -80f, 0f, 0f, 0f, TopicId.Tram, 0f);
            float goodMood = ReactionModel.Score(0f, 80f, 0f, 0f, 0f, TopicId.Tram, 0f);
            Assert.Greater(warm, cold);
            Assert.Greater(goodMood, grumpyMood);
        }

        // ------------------------------------------------------------------ engine

        private static Simulation Pair(EventHub hub, int seed, out Resident a, out Resident b)
        {
            Simulation sim = CoreTestKit.NewSim(hub, seed, 1, 1);
            a = CoreTestKit.R(sim, 1);
            b = CoreTestKit.R(sim, 2);
            CoreTestKit.SetTraits(a, Trait.Sporty);
            CoreTestKit.SetTraits(b, Trait.Neat);
            CoreTestKit.SetAllNeeds(a, 70f);
            CoreTestKit.SetAllNeeds(b, 70f);
            a.SetEnvironment(SunExposure.Indoors, -1);
            b.SetEnvironment(SunExposure.Indoors, -1);
            CoreTestKit.PlaceTogether(a, b);
            return sim;
        }

        [Test]
        public void TooFarApartCannotStart()
        {
            var hub = new EventHub();
            Resident a, b;
            Simulation sim = Pair(hub, 3, out a, out b);
            b.SetPosition(new Vector3(5f, 0f, 0f), 0f);
            int cid;
            Assert.AreEqual(SocialStartResult.TooFar, sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid));
            Assert.AreEqual(0, cid);
            Assert.AreEqual(SocialStartResult.Invalid, sim.Conversations.TryStart(a.Id, a.Id, SocialKind.Chat, out cid));
        }

        [Test]
        public void ConversationRunsTurnsThenGoodbyeAndEnds()
        {
            var hub = new EventHub();
            Resident a, b;
            Simulation sim = Pair(hub, 5, out a, out b);
            var speeches = new List<SpeechSpoken>();
            var reactions = new List<ReactionShown>();
            bool started = false, ended = false;
            hub.Subscribe<ConversationStarted>(e => started = true);
            hub.Subscribe<ConversationEnded>(e => ended = true);
            hub.Subscribe<SpeechSpoken>(e => speeches.Add(e));
            hub.Subscribe<ReactionShown>(e => reactions.Add(e));
            float socialA = a.GetNeed(NeedType.Social), socialB = b.GetNeed(NeedType.Social);

            int cid;
            Assert.AreEqual(SocialStartResult.Started, sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid));
            Assert.IsTrue(started);
            Assert.AreEqual(cid, a.ConversationId);
            Assert.AreEqual(cid, b.ConversationId);
            Assert.IsNotNull(b.CurrentAction, "the listener gets a System social action");
            Assert.AreEqual(ActionKind.Social, b.CurrentAction.Request.Kind);
            int target = sim.ConversationsImpl.TurnsTargetOf(cid);
            Assert.That(target, Is.InRange(3, 8));

            for (int i = 0; i < 60 && !ended; i++) sim.Tick(1f);

            Assert.IsTrue(ended);
            Assert.AreEqual(target, reactions.Count, "one reaction per turn");
            Assert.AreEqual(target + 1, speeches.Count, "turns plus a goodbye");
            Assert.AreEqual(IconKeys.Social(SocialKind.SayGoodbye), speeches[speeches.Count - 1].IconKey);
            for (int i = 0; i < target; i++)
            {
                Assert.AreNotEqual(speeches[i].SpeakerId, speeches[i].ListenerId);
                Assert.IsFalse(string.IsNullOrEmpty(speeches[i].Line));
                Assert.AreEqual(speeches[i].ListenerId, reactions[i].ResidentId, "the listener reacts");
                if (i > 0) Assert.AreNotEqual(speeches[i - 1].SpeakerId, speeches[i].SpeakerId, "pairs alternate speakers");
            }
            Assert.AreEqual(0, a.ConversationId);
            Assert.AreEqual(0, b.ConversationId);
            Assert.IsNull(b.CurrentAction, "the System social action completed");
            Assert.IsNull(sim.Conversations.Get(cid));
            Assert.Greater(a.GetNeed(NeedType.Social), socialA, "talking restores social");
            Assert.Greater(b.GetNeed(NeedType.Social), socialB, "listening restores social");
        }

        [Test]
        public void RelationshipMovesBySumOfReactionDeltas()
        {
            var hub = new EventHub();
            Resident a, b;
            Simulation sim = Pair(hub, 9, out a, out b);
            float sum = 0f;
            var changes = new List<RelationshipChanged>();
            hub.Subscribe<ReactionShown>(e => sum += e.RelationshipDelta);
            hub.Subscribe<RelationshipChanged>(e => changes.Add(e));
            int cid;
            sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid);
            CoreTestKit.Run(sim, 60f);
            Assert.AreEqual(sum, sim.Relationships.Get(a.Id, b.Id), 1e-3f);
            Assert.AreEqual(sim.Relationships.Get(a.Id, b.Id), sim.Relationships.Get(b.Id, a.Id), "symmetric");
            Assert.IsNotEmpty(changes);
        }

        /// <summary>Average relationship change of the opening joke over several seeds for a listener with the given trait.</summary>
        private static float AverageJokeDelta(Trait listenerTrait)
        {
            float total = 0f;
            const int runs = 16;
            for (int seed = 1; seed <= runs; seed++)
            {
                var hub = new EventHub();
                Resident a, b;
                Simulation sim = Pair(hub, seed, out a, out b);
                CoreTestKit.SetTraits(b, listenerTrait);
                CoreTestKit.SetAllNeeds(b, 70f);
                bool first = true;
                float delta = 0f;
                hub.Subscribe<ReactionShown>(e => { if (first) { delta = e.RelationshipDelta; first = false; } });
                int cid;
                Assert.AreEqual(SocialStartResult.Started, sim.Conversations.TryStart(a.Id, b.Id, SocialKind.TellJoke, out cid));
                CoreTestKit.Run(sim, 4f); // greeting 0.5 + speech 2.5 → first reaction
                Assert.IsFalse(first, "a reaction happened");
                total += delta;
            }
            return total / runs;
        }

        [Test]
        public void JokesPleaseCheerfulListenersAndAnnoyGrumpyOnes()
        {
            float cheerful = AverageJokeDelta(Trait.Cheerful);
            float grumpy = AverageJokeDelta(Trait.Grumpy);
            Assert.Greater(cheerful, 1f, "cheerful listener: relationship goes up");
            Assert.Less(grumpy, -0.5f, "grumpy listener: relationship goes down");
        }

        [Test]
        public void DirectedSocialDecidesTheFirstTopic()
        {
            var hub = new EventHub();
            Resident a, b;
            Simulation sim = Pair(hub, 2, out a, out b);
            var topics = new List<TopicId>();
            hub.Subscribe<SpeechSpoken>(e => topics.Add(e.Topic));
            int cid;
            sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Compliment, out cid);
            CoreTestKit.Run(sim, 1f);
            Assert.AreEqual(TopicId.Compliment, topics[0]);
        }

        [Test]
        public void GoodConversationGivesNiceChatMoodlet()
        {
            var hub = new EventHub();
            Resident a, b;
            Simulation sim = Pair(hub, 4, out a, out b);
            CoreTestKit.SetTraits(a, Trait.Cheerful, Trait.Chatty);
            CoreTestKit.SetTraits(b, Trait.Cheerful, Trait.Chatty);
            CoreTestKit.SetAllNeeds(a, 95f);
            CoreTestKit.SetAllNeeds(b, 95f);
            sim.RelationshipsImpl.Set(a.Id, b.Id, 70f);
            int cid;
            sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid);
            CoreTestKit.Run(sim, 40f);
            Assert.IsNotNull(a.FindMoodlet(MoodletId.NiceChat));
            Assert.IsNotNull(b.FindMoodlet(MoodletId.NiceChat));
        }

        [Test]
        public void BadConversationGivesAwkwardChatMoodlet()
        {
            var hub = new EventHub();
            Resident a, b;
            Simulation sim = Pair(hub, 4, out a, out b);
            CoreTestKit.SetTraits(a, Trait.Grumpy, Trait.Shy);
            CoreTestKit.SetTraits(b, Trait.Grumpy, Trait.Shy);
            CoreTestKit.SetAllNeeds(a, 15f);
            CoreTestKit.SetAllNeeds(b, 15f);
            sim.RelationshipsImpl.Set(a.Id, b.Id, -80f);
            int cid;
            sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid);
            CoreTestKit.Run(sim, 40f);
            Assert.IsNotNull(a.FindMoodlet(MoodletId.AwkwardChat));
            Assert.Less(sim.Relationships.Get(a.Id, b.Id), -80f);
        }

        [Test]
        public void OthersJoinUpToFourThenConversationIsFull()
        {
            var hub = new EventHub();
            Simulation sim = CoreTestKit.NewSim(hub, 6, 1, 4);
            var rs = new Resident[6];
            for (int i = 1; i <= 5; i++)
            {
                rs[i] = CoreTestKit.R(sim, i);
                CoreTestKit.SetAllNeeds(rs[i], 70f);
                rs[i].SetEnvironment(SunExposure.Shade, -1);
                rs[i].SetPosition(new Vector3(0.4f * i, 0f, 0f), 0f);
            }
            int joinedEvents = 0;
            hub.Subscribe<ConversationJoined>(e => joinedEvents++);
            int cid, c2, c3, c4, c5;
            Assert.AreEqual(SocialStartResult.Started, sim.Conversations.TryStart(1, 2, SocialKind.Chat, out cid));
            Assert.AreEqual(SocialStartResult.Joined, sim.Conversations.TryStart(3, 2, SocialKind.Chat, out c3));
            Assert.AreEqual(SocialStartResult.Joined, sim.Conversations.TryStart(4, 1, SocialKind.Chat, out c4));
            Assert.AreEqual(SocialStartResult.ConversationFull, sim.Conversations.TryStart(5, 1, SocialKind.Chat, out c5));
            Assert.AreEqual(cid, c3);
            Assert.AreEqual(cid, c4);
            Assert.AreEqual(2, joinedEvents);
            Assert.AreEqual(4, sim.Conversations.Get(cid).ParticipantIds.Count);
            Assert.AreEqual(SocialStartResult.Joined, sim.Conversations.TryStart(1, 2, SocialKind.TellJoke, out c2), "a directed social inside the same conversation");

            // group turns: every reaction comes from a participant who is not the speaker
            var pairs = new List<ReactionShown>();
            hub.Subscribe<ReactionShown>(e => pairs.Add(e));
            CoreTestKit.Run(sim, 12f);
            Assert.IsNotEmpty(pairs);
            for (int i = 0; i < pairs.Count; i++) Assert.AreNotEqual(pairs[i].ResidentId, pairs[i].SpeakerId);
        }

        [Test]
        public void LeavingAGroupKeepsItGoingLeavingAPairEndsIt()
        {
            var hub = new EventHub();
            Simulation sim = CoreTestKit.NewSim(hub, 7, 1, 2);
            for (int i = 1; i <= 3; i++)
            {
                Resident r = CoreTestKit.R(sim, i);
                CoreTestKit.SetAllNeeds(r, 70f);
                r.SetPosition(new Vector3(0.5f * i, 0f, 0f), 0f);
            }
            bool ended = false;
            var left = new List<int>();
            hub.Subscribe<ConversationEnded>(e => ended = true);
            hub.Subscribe<ConversationLeft>(e => left.Add(e.ResidentId));
            int cid, c3;
            sim.Conversations.TryStart(1, 2, SocialKind.Chat, out cid);
            sim.Conversations.TryStart(3, 2, SocialKind.Chat, out c3);
            sim.Conversations.Leave(3);
            Assert.IsFalse(ended);
            Assert.AreEqual(2, sim.Conversations.Get(cid).ParticipantIds.Count);
            Assert.Contains(3, left);
            sim.Conversations.Leave(2);
            Assert.IsTrue(ended);
            Assert.AreEqual(0, CoreTestKit.R(sim, 1).ConversationId);
        }

        [Test]
        public void SayGoodbyeEndsAPairAfterTheLine()
        {
            var hub = new EventHub();
            Resident a, b;
            Simulation sim = Pair(hub, 8, out a, out b);
            bool ended = false;
            hub.Subscribe<ConversationEnded>(e => ended = true);
            int cid;
            sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid);
            CoreTestKit.Run(sim, 1f);
            ActionItem bye = a.Enqueue(ActionRequest.Talk(b.Id, SocialKind.SayGoodbye));
            Assert.IsNotNull(bye);
            Assert.AreEqual(ActionState.Completed, bye.State);
            CoreTestKit.Run(sim, 3f);
            Assert.IsTrue(ended);
        }

        [Test]
        public void AsleepOrAwayTargetsCannotBeTalkedTo()
        {
            var hub = new EventHub();
            Resident a, b;
            Simulation sim = Pair(hub, 10, out a, out b);
            b.SetAway(true);
            int cid;
            Assert.AreEqual(SocialStartResult.TargetAway, sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid));
            Assert.IsFalse(sim.Conversations.RequestWait(a.Id, b.Id));
        }

        // ------------------------------------------------------------------ relationships

        [Test]
        public void RelationshipLevelsAndClamping()
        {
            Assert.AreEqual(RelationshipLevel.Disliked, GameConstants.LevelFor(-31f));
            Assert.AreEqual(RelationshipLevel.Stranger, GameConstants.LevelFor(-30f));
            Assert.AreEqual(RelationshipLevel.Stranger, GameConstants.LevelFor(9.9f));
            Assert.AreEqual(RelationshipLevel.Acquaintance, GameConstants.LevelFor(10f));
            Assert.AreEqual(RelationshipLevel.Friend, GameConstants.LevelFor(40f));
            Assert.AreEqual(RelationshipLevel.CloseFriend, GameConstants.LevelFor(75f));

            Simulation sim = CoreTestKit.NewSim(1, 1, 2);
            Assert.AreEqual(0f, sim.Relationships.Get(1, 2), 1e-4f);
            sim.Relationships.Add(1, 2, 250f);
            Assert.AreEqual(100f, sim.Relationships.Get(2, 1), 1e-4f);
            sim.Relationships.Add(1, 2, -400f);
            Assert.AreEqual(-100f, sim.Relationships.Get(1, 2), 1e-4f);
            Assert.AreEqual(RelationshipLevel.Disliked, sim.Relationships.LevelOf(2, 1));
        }

        [Test]
        public void BecomingFriendsGivesNewFriendMoodletToBoth()
        {
            Simulation sim = CoreTestKit.NewSim(1, 1, 2);
            sim.RelationshipsImpl.Set(1, 2, 38f);
            sim.Relationships.Add(1, 2, 3f);
            Assert.IsNotNull(CoreTestKit.R(sim, 1).FindMoodlet(MoodletId.NewFriend));
            Assert.IsNotNull(CoreTestKit.R(sim, 2).FindMoodlet(MoodletId.NewFriend));
            var list = new List<RelationshipEntry>();
            sim.Relationships.GetAll(1, list);
            Assert.AreEqual(1, list.Count);
            Assert.AreEqual(2, list[0].OtherId);
            Assert.AreEqual(RelationshipLevel.Friend, list[0].Level);
        }

        [Test]
        public void NewGameHouseholdStartsAsFriends()
        {
            Simulation sim = CoreTestKit.NewSim(11, 2, 4);
            Assert.AreEqual(RelationshipLevel.Friend, sim.Relationships.LevelOf(1, 2));
        }

        // ------------------------------------------------------------------ review round 1

        /// <summary>Topics of all free turns of one conversation per seed, with the pair's relationship pinned to a value.</summary>
        private static int CountTopic(TopicId topic, float relationship, out int turns)
        {
            int count = 0;
            turns = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var hub = new EventHub();
                Resident a, b;
                Simulation sim = Pair(hub, seed, out a, out b);
                sim.RelationshipsImpl.Set(a.Id, b.Id, relationship);
                int c = 0, t = 0;
                hub.Subscribe<SpeechSpoken>(e => { t++; if (e.Topic == topic) c++; });
                int cid;
                if (sim.Conversations.TryStart(a.Id, b.Id, SocialKind.Chat, out cid) != SocialStartResult.Started) continue;
                for (int i = 0; i < 60 && a.ConversationId != 0; i++) sim.Tick(1f);
                count += c;
                turns += t;
            }
            return count;
        }

        [Test]
        public void TopicChoiceUsesTheCurrentListenersRelationship()
        {
            int turnsClose, turnsCold;
            int gossipClose = CountTopic(TopicId.Gossip, 80f, out turnsClose);
            int gossipCold = CountTopic(TopicId.Gossip, 0f, out turnsCold);
            Assert.Greater(turnsClose, 150);
            Assert.Greater(turnsCold, 150);
            float rateClose = gossipClose / (float)turnsClose, rateCold = gossipCold / (float)turnsCold;
            Assert.Greater(rateClose, rateCold * 1.8f, "close friends gossip clearly more (" + gossipClose + "/" + turnsClose + " vs " + gossipCold + "/" + turnsCold + ")");

            int turnsNeutral, turnsDisliked;
            int complimentNeutral = CountTopic(TopicId.Compliment, 20f, out turnsNeutral);
            int complimentDisliked = CountTopic(TopicId.Compliment, -50f, out turnsDisliked);
            Assert.Less(complimentDisliked / (float)turnsDisliked, complimentNeutral / (float)turnsNeutral,
                "fewer compliments to someone disliked (" + complimentDisliked + "/" + turnsDisliked + " vs " + complimentNeutral + "/" + turnsNeutral + ")");
        }
    }
}
