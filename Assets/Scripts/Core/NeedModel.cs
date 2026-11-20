using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>
    /// Need decay and environmental change per step (spec 5.1, 5.2). Pure functions over a resident's need array;
    /// allocation-free.
    /// </summary>
    internal static class NeedModel
    {
        /// <summary>Spec decay per game hour while awake (Comfort: while standing). Heat is driven by <see cref="HeatMath"/>.</summary>
        public static float BaseDecayPerHour(NeedType need)
        {
            switch (need)
            {
                case NeedType.Hunger: return Balance.HungerDecayPerHour;
                case NeedType.Energy: return Balance.EnergyDecayPerHour;
                case NeedType.Social: return Balance.SocialDecayPerHour;
                case NeedType.Fun: return Balance.FunDecayPerHour;
                case NeedType.Hygiene: return Balance.HygieneDecayPerHour;
                case NeedType.Comfort: return Balance.ComfortDecayPerHour;
                default: return 0f;
            }
        }

        /// <summary>Night-owl energy factor by hour: tires slower late in the evening, faster in the morning.</summary>
        public static float NightOwlEnergyFactor(float hourOfDay)
        {
            if (hourOfDay >= 20f || hourOfDay < 4f) return 0.7f;
            if (hourOfDay >= 6f && hourOfDay < 12f) return 1.2f;
            return 1f;
        }

        /// <summary>
        /// Change of every need over <paramref name="minutes"/> for a resident who is present in the world.
        /// Awake: hunger, energy, social, fun, hygiene decay at their spec rates × trait factors; comfort −5/h while standing,
        /// +20/h while sitting or lying. Asleep: hunger ×0.5, no other decay (energy comes from the sleep interaction).
        /// Heat follows <see cref="HeatMath.HeatRatePerMinute"/>.
        /// </summary>
        public static void ApplyPresent(float[] needs, float[] decayFactors, float minutes, bool asleep, Posture posture,
            SunExposure exposure, float temperatureC, bool sunUp, bool heatSensitive, bool nightOwl, float hourOfDay)
        {
            float hours = minutes / 60f;
            float hunger = Balance.HungerDecayPerHour * decayFactors[(int)NeedType.Hunger] * hours;
            if (asleep) hunger *= Balance.SleepHungerFactor;
            Add(needs, NeedType.Hunger, -hunger);

            if (!asleep)
            {
                float energy = Balance.EnergyDecayPerHour * decayFactors[(int)NeedType.Energy] * hours;
                if (nightOwl) energy *= NightOwlEnergyFactor(hourOfDay);
                Add(needs, NeedType.Energy, -energy);
                Add(needs, NeedType.Social, -Balance.SocialDecayPerHour * decayFactors[(int)NeedType.Social] * hours);
                Add(needs, NeedType.Fun, -Balance.FunDecayPerHour * decayFactors[(int)NeedType.Fun] * hours);
                Add(needs, NeedType.Hygiene, -Balance.HygieneDecayPerHour * decayFactors[(int)NeedType.Hygiene] * hours);
            }

            if (posture == Posture.Standing && !asleep)
                Add(needs, NeedType.Comfort, -Balance.ComfortDecayPerHour * decayFactors[(int)NeedType.Comfort] * hours);
            else
                Add(needs, NeedType.Comfort, Balance.ComfortRestorePerHour * hours);

            Add(needs, NeedType.Heat, HeatMath.HeatRatePerMinute(exposure, temperatureC, sunUp, heatSensitive) * minutes);
        }

        /// <summary>Rate per hour at which an away neighbour's needs settle towards <see cref="AwayTarget"/> (they live off-screen at home).</summary>
        public const float AwayRecoveryPerHour = 8f;
        /// <summary>Level an away neighbour's needs settle at.</summary>
        public const float AwayTarget = 85f;

        /// <summary>
        /// A neighbour inside their own building (no view): needs settle towards 85 at 8/h (energy at the sleep rate, social
        /// keeps decaying slowly), heat recovers as indoors.
        /// </summary>
        public static void ApplyAway(float[] needs, float minutes)
        {
            float hours = minutes / 60f;
            for (int i = 0; i < GameConstants.NeedCount; i++)
            {
                NeedType n = (NeedType)i;
                if (n == NeedType.Heat) { Add(needs, n, Balance.HeatIndoorsGain * minutes); continue; }
                if (n == NeedType.Social) { Add(needs, n, -Balance.SocialDecayPerHour * 0.5f * hours); continue; }
                float rate = n == NeedType.Energy ? Balance.SleepEnergyPerHour : AwayRecoveryPerHour;
                float v = needs[i];
                if (v < AwayTarget) needs[i] = Mathf.Min(AwayTarget, v + rate * hours);
            }
        }

        /// <summary>Adds to a need and clamps it to 0…100.</summary>
        public static void Add(float[] needs, NeedType need, float delta)
        {
            int i = (int)need;
            float v = needs[i] + delta;
            needs[i] = v < 0f ? 0f : (v > 100f ? 100f : v);
        }

        /// <summary>The need with the lowest value (ties: lower enum value).</summary>
        public static NeedType Lowest(float[] needs, out float value)
        {
            int best = 0;
            for (int i = 1; i < GameConstants.NeedCount; i++) if (needs[i] < needs[best]) best = i;
            value = needs[best];
            return (NeedType)best;
        }
    }
}
