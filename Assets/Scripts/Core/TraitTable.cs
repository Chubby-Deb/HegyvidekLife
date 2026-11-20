using System.Collections.Generic;
using HL.Contracts;

namespace HL.Core
{
    /// <summary>
    /// What each trait does (spec 5.2): need decay factors, autonomy weights per need and per interaction, topic tastes
    /// (through the topics' taste tags) and conversation behaviour. Tables are built once; lookups are allocation-free.
    /// </summary>
    internal static class TraitTable
    {
        public const int TraitCount = 12;

        private static readonly float[,] decay = new float[TraitCount, GameConstants.NeedCount];
        private static readonly float[,] needWeight = new float[TraitCount, GameConstants.NeedCount];
        private static readonly float[,] topicTaste = new float[TraitCount, TopicLibrary.Count];
        private static readonly Dictionary<string, float>[] interactionWeight = new Dictionary<string, float>[TraitCount];

        /// <summary>Pairs that never appear together on one resident.</summary>
        private static readonly Trait[,] conflicts =
        {
            { Trait.Chatty, Trait.Shy },
            { Trait.Grumpy, Trait.Cheerful },
            { Trait.Grumpy, Trait.EasyGoing },
            { Trait.Neat, Trait.EasyGoing }
        };

        static TraitTable()
        {
            for (int t = 0; t < TraitCount; t++)
            {
                for (int n = 0; n < GameConstants.NeedCount; n++) { decay[t, n] = 1f; needWeight[t, n] = 1f; }
                interactionWeight[t] = new Dictionary<string, float>();
            }

            // decay factors
            decay[(int)Trait.Chatty, (int)NeedType.Social] = 1.3f;
            decay[(int)Trait.Shy, (int)NeedType.Social] = 0.8f;
            decay[(int)Trait.Sporty, (int)NeedType.Energy] = 0.85f;
            decay[(int)Trait.Foodie, (int)NeedType.Hunger] = 1.15f;
            decay[(int)Trait.Neat, (int)NeedType.Hygiene] = 1.2f;
            decay[(int)Trait.Bookish, (int)NeedType.Fun] = 1.1f;
            // Heat-sensitive (×1.5 sun loss) and Night-owl (energy by time of day) are applied in NeedModel / HeatMath.

            // autonomy weights per need
            needWeight[(int)Trait.Foodie, (int)NeedType.Hunger] = 1.3f;
            needWeight[(int)Trait.Neat, (int)NeedType.Hygiene] = 1.3f;
            needWeight[(int)Trait.Chatty, (int)NeedType.Social] = 1.4f;
            needWeight[(int)Trait.Shy, (int)NeedType.Social] = 0.7f;
            needWeight[(int)Trait.HeatSensitive, (int)NeedType.Heat] = 1.3f;
            needWeight[(int)Trait.Sporty, (int)NeedType.Energy] = 0.9f;
            needWeight[(int)Trait.Cheerful, (int)NeedType.Fun] = 1.1f;

            // autonomy weights per interaction
            interactionWeight[(int)Trait.Bookish][InteractionIds.Read] = 1.6f;
            interactionWeight[(int)Trait.GreenThumb][InteractionIds.WaterPlant] = 2.0f;
            interactionWeight[(int)Trait.Foodie][InteractionIds.CookMeal] = 1.4f;
            interactionWeight[(int)Trait.Foodie][InteractionIds.CoffeePastry] = 1.3f;
            interactionWeight[(int)Trait.Foodie][InteractionIds.EatMeal] = 1.2f;
            interactionWeight[(int)Trait.Neat][InteractionIds.Shower] = 1.2f;
            interactionWeight[(int)Trait.Neat][InteractionIds.ChangeClothes] = 1.3f;
            interactionWeight[(int)Trait.EasyGoing][InteractionIds.Relax] = 1.2f;
            interactionWeight[(int)Trait.Sporty][InteractionIds.WatchTv] = 1.15f;
            interactionWeight[(int)Trait.NightOwl][InteractionIds.WatchTv] = 1.2f;
            interactionWeight[(int)Trait.HeatSensitive][InteractionIds.ColdDrink] = 1.3f;
            interactionWeight[(int)Trait.HeatSensitive][InteractionIds.IceCream] = 1.3f;
            interactionWeight[(int)Trait.Chatty][InteractionIds.CoffeePastry] = 1.15f;

            // topic tastes from tags
            var likes = new Dictionary<string, float>[TraitCount];
            for (int t = 0; t < TraitCount; t++) likes[t] = new Dictionary<string, float>();
            Like(likes, Trait.Chatty, TopicLibrary.TagPeople, 0.6f, TopicLibrary.TagGossip, 0.8f, TopicLibrary.TagSmallTalk, 0.5f, TopicLibrary.TagJoke, 0.3f);
            Like(likes, Trait.Shy, TopicLibrary.TagGossip, -0.6f, TopicLibrary.TagPraise, -0.3f, TopicLibrary.TagPeople, -0.2f, TopicLibrary.TagBooks, 0.3f, TopicLibrary.TagAnimals, 0.4f);
            Like(likes, Trait.Grumpy, TopicLibrary.TagSmallTalk, -0.6f, TopicLibrary.TagJoke, -0.9f, TopicLibrary.TagPraise, -0.3f, TopicLibrary.TagComplaint, 0.9f, TopicLibrary.TagWeather, 0.3f, TopicLibrary.TagNews, 0.3f);
            Like(likes, Trait.Cheerful, TopicLibrary.TagJoke, 0.8f, TopicLibrary.TagPraise, 0.5f, TopicLibrary.TagPeople, 0.4f, TopicLibrary.TagComplaint, -0.7f);
            Like(likes, Trait.GreenThumb, TopicLibrary.TagNature, 0.8f, TopicLibrary.TagPlants, 1.0f, TopicLibrary.TagCooling, 0.4f);
            Like(likes, Trait.Foodie, TopicLibrary.TagFood, 1.0f, TopicLibrary.TagHome, 0.2f);
            Like(likes, Trait.Sporty, TopicLibrary.TagSport, 1.0f, TopicLibrary.TagOutdoors, 0.5f, TopicLibrary.TagBooks, -0.3f);
            Like(likes, Trait.Bookish, TopicLibrary.TagBooks, 1.0f, TopicLibrary.TagCulture, 0.6f, TopicLibrary.TagSport, -0.5f, TopicLibrary.TagGossip, -0.3f);
            Like(likes, Trait.HeatSensitive, TopicLibrary.TagCooling, 0.8f, TopicLibrary.TagWeather, 0.4f, TopicLibrary.TagOutdoors, -0.4f);
            Like(likes, Trait.NightOwl, TopicLibrary.TagNightlife, 0.8f, TopicLibrary.TagCulture, 0.3f);
            Like(likes, Trait.Neat, TopicLibrary.TagHome, 0.4f, TopicLibrary.TagComplaint, -0.2f, TopicLibrary.TagAnimals, -0.3f);
            Like(likes, Trait.EasyGoing, TopicLibrary.TagComplaint, -0.3f);

            for (int t = 0; t < TraitCount; t++)
            {
                for (int p = 0; p < TopicLibrary.Count; p++)
                {
                    TopicDef topic = TopicLibrary.Get((TopicId)p);
                    float sum = t == (int)Trait.EasyGoing ? 0.2f : 0f; // easy-going: mildly likes everything
                    for (int g = 0; g < topic.Tags.Length; g++)
                    {
                        float w;
                        if (likes[t].TryGetValue(topic.Tags[g], out w)) sum += w;
                    }
                    topicTaste[t, p] = sum;
                }
            }
        }

        private static void Like(Dictionary<string, float>[] likes, Trait trait, params object[] tagWeights)
        {
            for (int i = 0; i + 1 < tagWeights.Length; i += 2) likes[(int)trait][(string)tagWeights[i]] = (float)tagWeights[i + 1];
        }

        /// <summary>True when the two traits never appear together.</summary>
        public static bool Conflicts(Trait a, Trait b)
        {
            if (a == b) return true;
            for (int i = 0; i < conflicts.GetLength(0); i++)
            {
                if ((conflicts[i, 0] == a && conflicts[i, 1] == b) || (conflicts[i, 0] == b && conflicts[i, 1] == a)) return true;
            }
            return false;
        }

        /// <summary>Product of the decay factors of the traits for a need (1 = spec rate).</summary>
        public static float DecayFactor(IReadOnlyList<Trait> traits, NeedType need)
        {
            float f = 1f;
            for (int i = 0; i < traits.Count; i++) f *= decay[(int)traits[i], (int)need];
            return f;
        }

        /// <summary>Product of the autonomy weights of the traits for a need.</summary>
        public static float NeedWeight(IReadOnlyList<Trait> traits, NeedType need)
        {
            float f = 1f;
            for (int i = 0; i < traits.Count; i++) f *= needWeight[(int)traits[i], (int)need];
            return f;
        }

        /// <summary>Product of the autonomy weights of the traits for an interaction id.</summary>
        public static float InteractionWeight(IReadOnlyList<Trait> traits, string interactionId)
        {
            if (interactionId == null) return 1f;
            float f = 1f;
            for (int i = 0; i < traits.Count; i++)
            {
                float w;
                if (interactionWeight[(int)traits[i]].TryGetValue(interactionId, out w)) f *= w;
            }
            return f;
        }

        /// <summary>Sum of the traits' tastes for a topic (before the personal offset), about −1.5…+1.5.</summary>
        public static float TopicTaste(IReadOnlyList<Trait> traits, TopicId topic)
        {
            float sum = 0f;
            for (int i = 0; i < traits.Count; i++) sum += topicTaste[(int)traits[i], (int)topic];
            return sum;
        }

        /// <summary>How eagerly the resident starts chats (autonomy weight of a social advertisement).</summary>
        public static float ChatEagerness(IReadOnlyList<Trait> traits)
        {
            float f = 1f;
            for (int i = 0; i < traits.Count; i++)
            {
                switch (traits[i])
                {
                    case Trait.Chatty: f *= 1.4f; break;
                    case Trait.Shy: f *= 0.6f; break;
                    case Trait.Grumpy: f *= 0.8f; break;
                    case Trait.Cheerful: f *= 1.1f; break;
                }
            }
            return f;
        }

        /// <summary>Listener bias added to every reaction score.</summary>
        public static float ReactionBias(IReadOnlyList<Trait> traits)
        {
            float b = 0f;
            for (int i = 0; i < traits.Count; i++)
            {
                switch (traits[i])
                {
                    case Trait.Cheerful: b += 0.8f; break;
                    case Trait.Grumpy: b -= 0.8f; break;
                    case Trait.EasyGoing: b += 0.4f; break;
                    case Trait.Shy: b -= 0.2f; break;
                }
            }
            return b;
        }

        /// <summary>Weight of a resident as the next speaker in a group.</summary>
        public static float SpeakerWeight(IReadOnlyList<Trait> traits)
        {
            float w = 1f;
            for (int i = 0; i < traits.Count; i++)
            {
                if (traits[i] == Trait.Chatty) w *= 2f;
                else if (traits[i] == Trait.Shy) w *= 0.5f;
            }
            return w;
        }

        /// <summary>English display name of a trait (for M8 lists through the resident's traits).</summary>
        public static string DisplayName(Trait trait)
        {
            switch (trait)
            {
                case Trait.GreenThumb: return "Green-thumb";
                case Trait.HeatSensitive: return "Heat-sensitive";
                case Trait.NightOwl: return "Night-owl";
                case Trait.EasyGoing: return "Easy-going";
                default: return trait.ToString();
            }
        }
    }
}
