using HL.Contracts;

namespace HL.Core
{
    /// <summary>Static data of one kind of moodlet.</summary>
    internal struct MoodletDef
    {
        public MoodletId Id;
        public string Name;
        /// <summary>Default mood value (conditional room moodlets compute theirs).</summary>
        public int Value;
        /// <summary>Length in game minutes; 0 = conditional.</summary>
        public float Minutes;
        public Feeling Feeling;
    }

    /// <summary>Every moodlet of spec 5.2 with its name, value, duration and feeling.</summary>
    internal static class MoodletCatalog
    {
        private static readonly MoodletDef[] defs = Build();

        /// <summary>Definition of a moodlet id (None for unknown ids).</summary>
        public static MoodletDef Get(MoodletId id)
        {
            int i = (int)id;
            return i >= 0 && i < defs.Length ? defs[i] : defs[0];
        }

        /// <summary>Number of moodlet ids.</summary>
        public static int Count { get { return defs.Length; } }

        /// <summary>A new moodlet instance from the catalogue (value may be overridden).</summary>
        public static Moodlet Create(MoodletId id, int valueOverride = int.MinValue)
        {
            MoodletDef d = Get(id);
            return new Moodlet
            {
                Id = d.Id,
                Name = d.Name,
                Value = valueOverride == int.MinValue ? d.Value : valueOverride,
                RemainingMinutes = d.Minutes,
                TotalMinutes = d.Minutes,
                Feeling = d.Feeling,
                IconKey = IconKeys.Moodlet(d.Id)
            };
        }

        private static MoodletDef[] Build()
        {
            var d = new MoodletDef[19];
            d[0] = Def(MoodletId.None, "", 0, 0f, Feeling.Fine);
            d[(int)MoodletId.NiceChat] = Def(MoodletId.NiceChat, "Nice chat", 10, 240f, Feeling.Cheerful);
            d[(int)MoodletId.AwkwardChat] = Def(MoodletId.AwkwardChat, "Awkward chat", -8, 180f, Feeling.Embarrassed);
            d[(int)MoodletId.Overheated] = Def(MoodletId.Overheated, "Overheated", -15, 0f, Feeling.Overheated);
            d[(int)MoodletId.CoolInTheShade] = Def(MoodletId.CoolInTheShade, "Cool in the shade", 6, 0f, Feeling.Relaxed);
            d[(int)MoodletId.WellRested] = Def(MoodletId.WellRested, "Well rested", 10, 360f, Feeling.Cheerful);
            d[(int)MoodletId.GoodMeal] = Def(MoodletId.GoodMeal, "Good meal", 8, 180f, Feeling.Cheerful);
            d[(int)MoodletId.LovelyRoom] = Def(MoodletId.LovelyRoom, "Lovely room", 2, 0f, Feeling.Relaxed);
            d[(int)MoodletId.FilthySurroundings] = Def(MoodletId.FilthySurroundings, "Filthy surroundings", -4, 0f, Feeling.Annoyed);
            d[(int)MoodletId.NewFriend] = Def(MoodletId.NewFriend, "New friend", 12, 480f, Feeling.Cheerful);
            d[(int)MoodletId.Refreshed] = Def(MoodletId.Refreshed, "Refreshed", 6, 120f, Feeling.Relaxed);
            d[(int)MoodletId.Amused] = Def(MoodletId.Amused, "Amused", 6, 120f, Feeling.Amused);
            d[(int)MoodletId.Inspired] = Def(MoodletId.Inspired, "Inspired", 6, 180f, Feeling.Inspired);
            d[(int)MoodletId.Embarrassed] = Def(MoodletId.Embarrassed, "Embarrassed", -6, 120f, Feeling.Embarrassed);
            d[(int)MoodletId.Annoyed] = Def(MoodletId.Annoyed, "Annoyed", -6, 120f, Feeling.Annoyed);
            d[(int)MoodletId.Relaxed] = Def(MoodletId.Relaxed, "Relaxed", 5, 120f, Feeling.Relaxed);
            // EDU-2 (values and durations are overridden from team/mechanics-npc/neighbour_situations.json balance)
            d[(int)MoodletId.HelpedEachOther] = Def(MoodletId.HelpedEachOther, "Segítettünk egymásnak", 8, 360f, Feeling.Cheerful);
            d[(int)MoodletId.Finally] = Def(MoodletId.Finally, "Végre!", 10, 0f, Feeling.Cheerful);
            d[(int)MoodletId.Bothered] = Def(MoodletId.Bothered, "Bosszant", -6, 0f, Feeling.Annoyed);
            return d;
        }

        private static MoodletDef Def(MoodletId id, string name, int value, float minutes, Feeling feeling)
        {
            return new MoodletDef { Id = id, Name = name, Value = value, Minutes = minutes, Feeling = feeling };
        }
    }
}
