using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>
    /// Listener reaction and relationship outcome of one conversation turn (spec 5.3): depends on the listener's taste for
    /// the topic, both moods, the current relationship and a little chance. Outcomes range −5…+8.
    /// </summary>
    internal static class ReactionModel
    {
        public const float HeartAbove = 2.2f;
        public const float NodAbove = 0.8f;
        public const float ShrugAbove = -0.6f;
        public const float AnnoyedAbove = -2.0f;

        /// <summary>Baseline of a topic: compliments are pleasant, complaints wear people down.</summary>
        public static float TopicBase(TopicId topic)
        {
            switch (topic)
            {
                case TopicId.Compliment: return 0.8f;
                case TopicId.Complaint: return -0.4f;
                case TopicId.Joke: return 0f;
                case TopicId.Gossip: return 0f;
                default: return 0.3f;
            }
        }

        /// <summary>
        /// Reaction score: taste × 2 + listener mood/100 × 1.2 + speaker mood/100 × 0.4 + relationship/100 × 1.5 + trait bias
        /// + topic base + noise (noise is drawn by the caller, normally −1…1).
        /// </summary>
        public static float Score(float listenerTaste, float listenerMood, float speakerMood, float relationship, float traitBias, TopicId topic, float noise)
        {
            return listenerTaste * 2f + listenerMood / 100f * 1.2f + speakerMood / 100f * 0.4f + relationship / 100f * 1.5f
                   + traitBias + TopicBase(topic) + noise;
        }

        /// <summary>Reaction bubble for a score.</summary>
        public static ReactionType ReactionFor(float score, TopicId topic)
        {
            bool funny = topic == TopicId.Joke || topic == TopicId.Gossip;
            if (score >= HeartAbove) return funny ? ReactionType.Laugh : ReactionType.Heart;
            if (score >= NodAbove) return topic == TopicId.Joke ? ReactionType.Laugh : ReactionType.Nod;
            if (score >= ShrugAbove) return ReactionType.Shrug;
            if (score >= AnnoyedAbove) return ReactionType.Annoyed;
            bool shocking = funny || topic == TopicId.Complaint || topic == TopicId.Compliment;
            return shocking ? ReactionType.Shocked : ReactionType.Annoyed;
        }

        /// <summary>Relationship change for a score: monotone, −5…+8.</summary>
        public static float DeltaFor(float score)
        {
            float d;
            if (score >= HeartAbove) d = 5f + Mathf.Min(3f, (score - HeartAbove) * 1.5f);
            else if (score >= NodAbove) d = 2f + (score - NodAbove) / (HeartAbove - NodAbove) * 2.5f;
            else if (score >= ShrugAbove) d = (score - ShrugAbove) / (NodAbove - ShrugAbove) * 1.5f;
            else if (score >= AnnoyedAbove) d = -0.5f - (ShrugAbove - score) / (ShrugAbove - AnnoyedAbove) * 3f;
            else d = -3.5f - Mathf.Min(1.5f, (AnnoyedAbove - score) * 0.75f);
            return Mathf.Clamp(d, Balance.RelationshipDeltaMin, Balance.RelationshipDeltaMax);
        }

        /// <summary>True for reactions that count as a good turn (listener social gain, invitations accepted).</summary>
        public static bool IsPositive(ReactionType reaction)
        {
            return reaction == ReactionType.Laugh || reaction == ReactionType.Heart || reaction == ReactionType.Nod;
        }
    }
}
