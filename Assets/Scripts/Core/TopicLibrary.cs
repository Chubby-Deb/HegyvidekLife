using HL.Contracts;

namespace HL.Core
{
    /// <summary>One conversation topic: icon, lines and taste tags (spec 5.3).</summary>
    internal sealed class TopicDef
    {
        public readonly TopicId Id;
        public readonly string IconKey;
        /// <summary>Base chance weight when a speaker picks freely.</summary>
        public readonly float BaseWeight;
        /// <summary>Taste tags; traits like or dislike tags (see <see cref="TraitTable"/>).</summary>
        public readonly string[] Tags;
        /// <summary>Short English lines, at least three.</summary>
        public readonly string[] Lines;

        public TopicDef(TopicId id, float baseWeight, string[] tags, string[] lines)
        {
            Id = id;
            IconKey = IconKeys.Topic(id);
            BaseWeight = baseWeight;
            Tags = tags;
            Lines = lines;
        }
    }

    /// <summary>
    /// The sixteen topics of spec 5.3 with their lines and taste tags, plus the opening lines of the directed socials and
    /// the goodbye lines. Data only, built once.
    /// </summary>
    internal static class TopicLibrary
    {
        public const string TagWeather = "weather";
        public const string TagOutdoors = "outdoors";
        public const string TagNature = "nature";
        public const string TagPlants = "plants";
        public const string TagCooling = "cooling";
        public const string TagCity = "city";
        public const string TagNews = "news";
        public const string TagSmallTalk = "smalltalk";
        public const string TagFood = "food";
        public const string TagAnimals = "animals";
        public const string TagPeople = "people";
        public const string TagSport = "sport";
        public const string TagCulture = "culture";
        public const string TagNightlife = "nightlife";
        public const string TagBooks = "books";
        public const string TagGossip = "gossip";
        public const string TagJoke = "joke";
        public const string TagPraise = "praise";
        public const string TagComplaint = "complaint";
        public const string TagHome = "home";

        /// <summary>Every tag, for the trait taste table.</summary>
        public static readonly string[] AllTags =
        {
            TagWeather, TagOutdoors, TagNature, TagPlants, TagCooling, TagCity, TagNews, TagSmallTalk, TagFood, TagAnimals,
            TagPeople, TagSport, TagCulture, TagNightlife, TagBooks, TagGossip, TagJoke, TagPraise, TagComplaint, TagHome
        };

        /// <summary>Number of topics.</summary>
        public const int Count = 16;

        private static readonly TopicDef[] topics = BuildTopics();

        /// <summary>Topic data by id.</summary>
        public static TopicDef Get(TopicId id)
        {
            int i = (int)id;
            return i >= 0 && i < topics.Length ? topics[i] : topics[0];
        }

        /// <summary>Opening lines of "Ask about their day".</summary>
        public static readonly string[] AskAboutDayLines =
        {
            "So, how has your day been?",
            "Busy day so far?",
            "Anything nice happen today?",
            "You look like you've had a day. Tell me!"
        };

        /// <summary>Opening lines of "Invite in".</summary>
        public static readonly string[] InviteInLines =
        {
            "Come in for a bit, I'll put the kettle on.",
            "It's cooler inside. Want to come over?",
            "Fancy a cold drink at ours?",
            "Pop in for a while, the flat is just here."
        };

        /// <summary>Lines of "Complain about the heat" (topic Heat, complaining).</summary>
        public static readonly string[] HeatComplaintLines =
        {
            "This heat is unbearable today.",
            "I melted on the way to the tram stop.",
            "Thirty-five degrees again! Who ordered this?",
            "My flat is an oven by the afternoon."
        };

        /// <summary>Goodbye lines.</summary>
        public static readonly string[] GoodbyeLines =
        {
            "Well, see you around!",
            "Nice talking to you. Bye!",
            "I'd better get going. Take care!",
            "Catch you later!",
            "Right, off I go. Stay cool!"
        };

        private static TopicDef[] BuildTopics()
        {
            var t = new TopicDef[Count];
            t[(int)TopicId.Heat] = new TopicDef(TopicId.Heat, 1.0f,
                new[] { TagWeather, TagComplaint, TagOutdoors },
                new[]
                {
                    "Can you believe this heat?",
                    "They say it'll hit thirty-five again.",
                    "I've been drinking water all day.",
                    "Even the pigeons are hiding from the sun."
                });
            t[(int)TopicId.ShadeAndTrees] = new TopicDef(TopicId.ShadeAndTrees, 1.0f,
                new[] { TagNature, TagCooling, TagOutdoors },
                new[]
                {
                    "The new trees make such nice shade.",
                    "I walk on the shady side now, always.",
                    "Those plane trees will be huge one day.",
                    "It's five degrees cooler under the leaves."
                });
            t[(int)TopicId.Tram] = new TopicDef(TopicId.Tram, 1.0f,
                new[] { TagCity, TagSmallTalk },
                new[]
                {
                    "The tram was packed this morning.",
                    "At least the tram stop has shade now.",
                    "I nearly missed the tram again.",
                    "The new trams are so quiet."
                });
            t[(int)TopicId.StreetRenovation] = new TopicDef(TopicId.StreetRenovation, 0.9f,
                new[] { TagCity, TagNews, TagNature },
                new[]
                {
                    "The street looks so different now.",
                    "Remember when this was all asphalt?",
                    "I like the new benches and flower beds.",
                    "The renovation took forever, but it was worth it."
                });
            t[(int)TopicId.FoodAndCafes] = new TopicDef(TopicId.FoodAndCafes, 1.0f,
                new[] { TagFood, TagCity },
                new[]
                {
                    "Have you tried the café by the corner?",
                    "Their poppy-seed pastry is unreal.",
                    "I'm making lecsó tonight.",
                    "Nothing beats a cold lemonade outside."
                });
            t[(int)TopicId.Pets] = new TopicDef(TopicId.Pets, 0.9f,
                new[] { TagAnimals, TagPeople },
                new[]
                {
                    "Did you see the new puppy upstairs?",
                    "My cat sleeps on the cool tiles all day.",
                    "Dogs love the shady side of the street.",
                    "I'm thinking of getting a dog."
                });
            t[(int)TopicId.Football] = new TopicDef(TopicId.Football, 0.8f,
                new[] { TagSport },
                new[]
                {
                    "Did you watch the match last night?",
                    "What a goal in the last minute!",
                    "Our team needs a new striker.",
                    "Five-a-side in the park on Sunday?"
                });
            t[(int)TopicId.Music] = new TopicDef(TopicId.Music, 0.9f,
                new[] { TagCulture, TagNightlife },
                new[]
                {
                    "There's a concert in the park this week.",
                    "I've had this song stuck in my head all day.",
                    "Someone upstairs practises the violin.",
                    "Do you still play the guitar?"
                });
            t[(int)TopicId.Books] = new TopicDef(TopicId.Books, 0.8f,
                new[] { TagBooks, TagCulture },
                new[]
                {
                    "I just finished a wonderful novel.",
                    "The library has a reading corner now.",
                    "Any good book for the summer?",
                    "I read on the balcony every evening."
                });
            t[(int)TopicId.Gardening] = new TopicDef(TopicId.Gardening, 0.9f,
                new[] { TagPlants, TagNature },
                new[]
                {
                    "My tomatoes finally turned red.",
                    "The flower beds need watering in this heat.",
                    "I'm growing basil on the windowsill.",
                    "Lavender loves this weather."
                });
            t[(int)TopicId.Gossip] = new TopicDef(TopicId.Gossip, 0.8f,
                new[] { TagGossip, TagPeople },
                new[]
                {
                    "Did you hear who moved in at number twenty?",
                    "Apparently the baker is getting married!",
                    "Guess who I saw at the café yesterday.",
                    "Don't tell anyone, but..."
                });
            t[(int)TopicId.Joke] = new TopicDef(TopicId.Joke, 0.7f,
                new[] { TagJoke },
                new[]
                {
                    "Why did the tram blush? It saw the bus stop!",
                    "It's so hot the trees are looking for shade.",
                    "I told my plant a joke. It didn't leaf.",
                    "My fridge is the most popular one in the flat."
                });
            t[(int)TopicId.Compliment] = new TopicDef(TopicId.Compliment, 0.6f,
                new[] { TagPraise, TagPeople },
                new[]
                {
                    "That colour really suits you.",
                    "You always know the best places.",
                    "You look well rested, lucky you!",
                    "Your balcony flowers are the prettiest."
                });
            t[(int)TopicId.Complaint] = new TopicDef(TopicId.Complaint, 0.6f,
                new[] { TagComplaint },
                new[]
                {
                    "The neighbours were loud again last night.",
                    "Prices at the market keep going up.",
                    "Someone parked across the bike lane.",
                    "My knee hurts after all those stairs."
                });
            t[(int)TopicId.Family] = new TopicDef(TopicId.Family, 0.9f,
                new[] { TagPeople, TagHome },
                new[]
                {
                    "My sister is visiting this weekend.",
                    "The grandkids are coming for lunch.",
                    "My mum called three times today.",
                    "We're planning a family trip to the Balaton."
                });
            t[(int)TopicId.WeekendPlans] = new TopicDef(TopicId.WeekendPlans, 1.0f,
                new[] { TagOutdoors, TagNightlife, TagSmallTalk },
                new[]
                {
                    "Any plans for the weekend?",
                    "I'm hiking up János-hegy on Saturday.",
                    "A lazy Sunday, that's my plan.",
                    "We might go swimming at the lido."
                });
            return t;
        }
    }
}
