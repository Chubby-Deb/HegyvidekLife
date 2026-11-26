using System.Globalization;
using HL.Contracts;

namespace HL.Game.UI
{
    /// <summary>English display names for contract enums and small formatting helpers (cached strings, no per-call allocation for names).</summary>
    public static class UiText
    {
        private static readonly string[] needNames = { "Hunger", "Energy", "Social", "Fun", "Hygiene", "Comfort", "Heat comfort" };
        private static readonly string[] moodNames = { "Miserable", "Uncomfortable", "Fine", "Happy", "Delighted" };
        private static readonly string[] feelingNames =
        {
            "Fine", "Overheated", "Starving", "Exhausted", "Lonely", "Bored", "Grubby", "Sore", "Cheerful", "Amused", "Relaxed",
            "Annoyed", "Embarrassed", "Inspired"
        };
        private static readonly string[] traitNames =
        {
            "Chatty", "Shy", "Grumpy", "Cheerful", "Green-thumb", "Foodie", "Sporty", "Bookish", "Heat-sensitive", "Night-owl",
            "Neat", "Easy-going"
        };
        private static readonly string[] levelNames = { "Disliked", "Stranger", "Acquaintance", "Friend", "Close friend" };
        private static readonly string[] categoryNames =
        {
            "Seating", "Beds", "Tables", "Kitchen", "Bathroom", "Storage", "Electronics", "Lighting", "Plants", "Décor", "Rugs"
        };
        private static readonly string[] exposureNames = { "Indoors", "In the shade", "In the sun" };
        private static readonly string[] wallModeNames = { "Walls up", "Walls cut away", "Walls down" };

        /// <summary>Need name.</summary>
        public static string Need(NeedType need) { return Pick(needNames, (int)need); }
        /// <summary>Mood band name.</summary>
        public static string Mood(MoodState state) { return Pick(moodNames, (int)state); }
        /// <summary>Feeling name.</summary>
        public static string Feeling(Feeling feeling) { return Pick(feelingNames, (int)feeling); }
        /// <summary>Trait name.</summary>
        public static string Trait(Trait trait) { return Pick(traitNames, (int)trait); }
        /// <summary>Relationship level name.</summary>
        public static string Level(RelationshipLevel level) { return Pick(levelNames, (int)level); }
        /// <summary>Catalogue category name.</summary>
        public static string Category(CatalogCategory category) { return Pick(categoryNames, (int)category); }
        /// <summary>Sun exposure name.</summary>
        public static string Exposure(SunExposure exposure) { return Pick(exposureNames, (int)exposure); }
        /// <summary>Wall mode name.</summary>
        public static string WallMode(WallViewMode mode) { return Pick(wallModeNames, (int)mode); }

        /// <summary>Why an item cannot be placed (English, for the build panel hint).</summary>
        public static string Issue(PlacementIssue issue)
        {
            switch (issue)
            {
                case PlacementIssue.None: return string.Empty;
                case PlacementIssue.UnknownItem: return "Unknown item.";
                case PlacementIssue.OutsideRoom: return "Must stand fully inside one room.";
                case PlacementIssue.Overlap: return "Overlaps another item.";
                case PlacementIssue.BlocksDoor: return "Would block a doorway.";
                case PlacementIssue.BlocksPath: return "Would block the way.";
                case PlacementIssue.NeedsWall: return "Must hang on a wall.";
                case PlacementIssue.NeedsSurface: return "Needs a table or counter to stand on.";
                case PlacementIssue.NotEnoughMoney: return "Not enough money.";
                default: return issue.ToString();
            }
        }

        /// <summary>Game minutes as "2h 05m" or "45m" (at least "1m").</summary>
        public static string Duration(float minutes)
        {
            if (minutes < 1f) return "1m";
            int total = (int)minutes;
            int h = total / 60;
            int m = total % 60;
            if (h <= 0) return m.ToString(CultureInfo.InvariantCulture) + "m";
            return h.ToString(CultureInfo.InvariantCulture) + "h " + m.ToString("00", CultureInfo.InvariantCulture) + "m";
        }

        /// <summary>Signed integer, e.g. "+8" or "−5".</summary>
        public static string Signed(int value)
        {
            return value > 0 ? "+" + value.ToString(CultureInfo.InvariantCulture)
                : value < 0 ? "−" + (-value).ToString(CultureInfo.InvariantCulture) : "0";
        }

        /// <summary>Temperature, e.g. "31.5 °C".</summary>
        public static string Temperature(float celsius)
        {
            return celsius.ToString("0.0", CultureInfo.InvariantCulture) + " °C";
        }

        private static string Pick(string[] names, int index)
        {
            return index >= 0 && index < names.Length ? names[index] : "?";
        }
    }
}
