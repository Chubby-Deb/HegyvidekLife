using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>Mood and dominant feeling (spec 5.2). Pure functions; allocation-free.</summary>
    internal static class MoodModel
    {
        private static readonly float[] weights =
        {
            Balance.WeightHunger, Balance.WeightEnergy, Balance.WeightSocial, Balance.WeightFun,
            Balance.WeightHygiene, Balance.WeightComfort, Balance.WeightHeat
        };

        /// <summary>Weight of a need in the mood average.</summary>
        public static float Weight(NeedType need) { return weights[(int)need]; }

        /// <summary>Weighted need average 0…100 mapped linearly to −100…100.</summary>
        public static float NeedMood(float[] needs)
        {
            float sum = 0f, wsum = 0f;
            for (int i = 0; i < GameConstants.NeedCount; i++) { sum += needs[i] * weights[i]; wsum += weights[i]; }
            float avg = sum / wsum;
            return avg * 2f - 100f;
        }

        /// <summary>Sum of moodlet values (negative ones × 0.7 for Easy-going).</summary>
        public static float MoodletSum(List<Moodlet> moodlets, bool easyGoing)
        {
            float sum = 0f;
            for (int i = 0; i < moodlets.Count; i++)
            {
                float v = moodlets[i].Value;
                if (v < 0f && easyGoing) v *= Balance.EasyGoingNegativeFactor;
                sum += v;
            }
            return sum;
        }

        /// <summary>Mood −100…100: need mood + moodlets (+ Cheerful bonus), clamped.</summary>
        public static float Mood(float[] needs, List<Moodlet> moodlets, bool easyGoing, bool cheerful)
        {
            float m = NeedMood(needs) + MoodletSum(moodlets, easyGoing);
            if (cheerful) m += Balance.CheerfulMoodBonus;
            return Mathf.Clamp(m, -100f, 100f);
        }

        /// <summary>Feeling shown for a need that is the lowest.</summary>
        public static Feeling FeelingOfNeed(NeedType need)
        {
            switch (need)
            {
                case NeedType.Heat: return Feeling.Overheated;
                case NeedType.Hunger: return Feeling.Starving;
                case NeedType.Energy: return Feeling.Exhausted;
                case NeedType.Social: return Feeling.Lonely;
                case NeedType.Fun: return Feeling.Bored;
                case NeedType.Hygiene: return Feeling.Grubby;
                default: return Feeling.Sore;
            }
        }

        /// <summary>
        /// Dominant feeling: the strongest moodlet (by |value|) or the lowest need, whichever is stronger. A need counts once it
        /// is below 50, with strength 0.6 per point below 50 (30 at 0). Ties go to the need. Nothing ⇒ Fine.
        /// </summary>
        public static Feeling Dominant(float[] needs, List<Moodlet> moodlets)
        {
            float lowValue;
            NeedType low = NeedModel.Lowest(needs, out lowValue);
            float needStrength = lowValue < Balance.FeelingNeedThreshold ? (Balance.FeelingNeedThreshold - lowValue) * Balance.FeelingNeedScale : 0f;

            float best = 0f;
            Feeling bestFeeling = Feeling.Fine;
            for (int i = 0; i < moodlets.Count; i++)
            {
                float s = Mathf.Abs(moodlets[i].Value);
                if (s > best) { best = s; bestFeeling = moodlets[i].Feeling; }
            }

            if (needStrength > 0f && needStrength >= best) return FeelingOfNeed(low);
            if (best > 0f) return bestFeeling;
            return Feeling.Fine;
        }
    }
}
