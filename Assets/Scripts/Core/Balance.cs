using HL.Contracts;

namespace HL.Core
{
    /// <summary>
    /// Balancing numbers only HL.Core needs (spec 5.1–5.5). Shared numbers live in <see cref="GameConstants"/>.
    /// Everything here is per game hour or per game minute as named.
    /// </summary>
    internal static class Balance
    {
        // ---- needs (spec 5.2), per game hour while awake
        public const float HungerDecayPerHour = 4.5f;
        public const float EnergyDecayPerHour = 3.5f;
        public const float SocialDecayPerHour = 3.0f;
        public const float FunDecayPerHour = 4.0f;
        public const float HygieneDecayPerHour = 3.0f;
        /// <summary>Comfort decay while standing or walking.</summary>
        public const float ComfortDecayPerHour = 5.0f;
        /// <summary>Comfort restored while sitting or lying (objects may add more through their gains).</summary>
        public const float ComfortRestorePerHour = 20f;
        /// <summary>Hunger decay multiplier while asleep.</summary>
        public const float SleepHungerFactor = 0.5f;
        /// <summary>Energy restored per hour of sleep (the sleep interaction's gain is built from it).</summary>
        public const float SleepEnergyPerHour = 12f;

        // ---- heat (spec 5.1), per game minute
        public const float HeatSunLossPerDegree = 0.09f;
        public const float HeatSunThresholdC = 24f;
        public const float HeatShadeGainCool = 0.35f;
        public const float HeatShadeGainHot = 0.15f;
        public const float HeatShadeHotAboveC = 30f;
        public const float HeatIndoorsGain = 1.0f;
        public const float HeatSensitiveLossFactor = 1.5f;
        /// <summary>Cold drink and ice cream restore this much heat comfort.</summary>
        public const float CoolingTreatGain = 25f;

        // ---- temperature curve (spec 5.1)
        public const float TempMinC = 21f;
        public const float TempMaxC = 35f;
        public const float TempMinHour = 5f;
        public const float TempMaxHour = 15f;
        public const float SunriseHour = 5.0f;
        public const float SunsetHour = 20.5f;
        /// <summary>Half-width in hours of the dawn and dusk ramps of <see cref="IWeatherService.Daylight01"/>.</summary>
        public const float TwilightHalfHours = 0.75f;

        // ---- mood (spec 5.2)
        public const float WeightHunger = 1.2f;
        public const float WeightEnergy = 1.2f;
        public const float WeightSocial = 1.0f;
        public const float WeightFun = 1.0f;
        public const float WeightHygiene = 0.8f;
        public const float WeightComfort = 0.7f;
        public const float WeightHeat = 1.3f;
        /// <summary>Permanent mood bonus of the Cheerful trait.</summary>
        public const float CheerfulMoodBonus = 5f;
        /// <summary>Negative moodlets of an Easy-going resident count this much.</summary>
        public const float EasyGoingNegativeFactor = 0.7f;
        /// <summary>Lowest need below which it can become the dominant feeling.</summary>
        public const float FeelingNeedThreshold = 50f;
        /// <summary>Feeling strength of a need per point below <see cref="FeelingNeedThreshold"/> (need 0 ⇒ 30).</summary>
        public const float FeelingNeedScale = 0.6f;

        // ---- moodlet conditions
        public const float OverheatedBelowHeat = 25f;
        public const float CoolShadeAboveC = 30f;
        public const float LovelyRoomMinScore = 2f;
        public const float FilthyRoomMaxScore = -3f;
        public const float WellRestedMinEnergy = 85f;

        // ---- thoughts
        public const float ThoughtIntervalMinutes = 40f;
        public const float ThoughtMinutes = 4f;

        // ---- conversations (spec 5.3)
        public const int TurnsMin = 3;
        public const int TurnsMax = 8;
        public const float RelationshipDeltaMin = -5f;
        public const float RelationshipDeltaMax = 8f;
        /// <summary>Social need gained by the speaker per turn.</summary>
        public const float SocialPerTurnSpeaker = 3f;
        /// <summary>Social need gained by the listener per turn when the reaction is positive (scaled down otherwise).</summary>
        public const float SocialPerTurnListener = 3.5f;
        /// <summary>Social need gained by bystanders of a group conversation per turn.</summary>
        public const float SocialPerTurnBystander = 1.5f;
        /// <summary>A conversation total at or above this gives "Nice chat" to the pair.</summary>
        public const float NiceChatTotal = 6f;
        /// <summary>A conversation total at or below this gives "Awkward chat" to the pair.</summary>
        public const float AwkwardChatTotal = -4f;
        /// <summary>Game minutes a target keeps still for an approaching initiator (RequestWait).</summary>
        public const float WaitForInitiatorMinutes = 5f;
        /// <summary>Game minutes a Social action may perform without a conversation before it completes.</summary>
        public const float SocialOrphanGraceMinutes = 0.5f;

        // ---- autonomy (spec 5.2)
        /// <summary>Score lost per metre between resident and object.</summary>
        public const float DistanceCostPerMetre = 0.05f;
        /// <summary>Game minutes between two autonomy decisions of one resident.</summary>
        public const float DecisionIntervalMinutes = 1f;
        /// <summary>Game minutes to idle when nothing is worth doing.</summary>
        public const float IdleMinutes = 12f;
        /// <summary>Game minutes autonomy avoids an object or resident it just failed to reach (no path, stuck, taken, busy).</summary>
        public const float FailMemoryMinutes = 30f;
        /// <summary>Game minutes a resident pauses before the next autonomous pick after such a failure.</summary>
        public const float FailRetryIdleMinutes = 2f;
        /// <summary>Most recent failures a resident remembers.</summary>
        public const int FailMemoryCapacity = 6;
        /// <summary>Game minutes within which a repeated "failed" warning for the same resident and action is not posted again.</summary>
        public const float FailNoticeThrottleMinutes = 10f;
        /// <summary>Best scores below this mean "nothing worth doing".</summary>
        public const float MinUsefulScore = 1.5f;
        /// <summary>Among the top 3, candidates below this share of the best score are dropped before the weighted pick.</summary>
        public const float TopPickRelativeCutoff = 0.5f;
        /// <summary>
        /// Smart objects further away than this (metres) are not advertised to autonomy. Walking covers only ~1.3 m per game
        /// minute (1 game minute = 1 real second), so 90 m is already over an hour away, mostly in the sun on the street.
        /// </summary>
        public const float ObjectSearchRadius = 90f;
        /// <summary>
        /// Street objects further than this (metres) from a neighbour's own door are not advertised to that neighbour, so
        /// autonomy does not drift them along the street, hours away from home at walking pace.
        /// </summary>
        public const float NeighbourHomeRadius = 90f;
        /// <summary>Residents further away than this (metres) are not considered for a chat.</summary>
        public const float SocialSearchRadius = 30f;
        /// <summary>Advertised social gain of a chat.</summary>
        public const float SocialAdvertGain = 30f;
        /// <summary>Advertised fun gain of a chat for Chatty residents.</summary>
        public const float SocialAdvertFunChatty = 10f;
        /// <summary>Minutes of shade the autonomy assumes when it rates a shaded seat or going home.</summary>
        public const float ShadeAdvertMinutes = 30f;
        /// <summary>Game minutes a neighbour stays as a guest in the flat before going outside.</summary>
        public const float GuestMinutes = 120f;

        // ---- décor (spec 5.5)
        public const float DecorMinArea = 6f;
        /// <summary>Score per décor point per 10 m² (5 points per 10 m² ⇒ +2.5).</summary>
        public const float DecorDensityFactor = 0.5f;
        public const float DecorNoLightPenalty = 1f;
        public const float DecorOneLightBonus = 1f;
        public const float DecorTwoLightBonus = 1.5f;
        public const float DecorClutterPenalty = 1.5f;
        public const float DecorMin = -10f;
        public const float DecorMax = 10f;

        // ---- economy
        public const int CoffeePastryPrice = 1200;
        public const int IceCreamPrice = 600;
        public const int WorkFromHomePay = 6000;

        // ---- start of a game
        public const float StartHouseholdRelationship = 60f;
        public const int StartNeighbourPairs = 4;
    }
}
