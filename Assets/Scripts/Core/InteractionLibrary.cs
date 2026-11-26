using System.Collections.Generic;
using HL.Contracts;

namespace HL.Core
{
    /// <summary>
    /// Every advertised interaction of spec 5.4 (all <see cref="InteractionIds.All"/>) with need gains, duration, animation,
    /// price, pay and finish moodlet, and the default interactions of every <see cref="SmartObjectKind"/>. One place for
    /// balancing. Data-driven modules add their own interactions once with <see cref="Define"/> (EDU-3 street actions).
    /// </summary>
    public sealed class InteractionLibrary : IInteractionLibrary
    {
        private static readonly string[] none = new string[0];
        private readonly Dictionary<string, InteractionDef> defs = new Dictionary<string, InteractionDef>();
        /// <summary>Flat interactions a neighbour guest may pick autonomously (no sleeping in the household's bed, no showers).</summary>
        private readonly HashSet<string> guestAllowed = new HashSet<string>
        {
            InteractionIds.Relax, InteractionIds.WatchTv, InteractionIds.Snack, InteractionIds.ColdDrink, InteractionIds.EatMeal,
            InteractionIds.UseToilet, InteractionIds.WashHands, InteractionIds.Read, InteractionIds.WaterPlant,
        };
        private readonly Dictionary<SmartObjectKind, string[]> defaults = new Dictionary<SmartObjectKind, string[]>();

        /// <summary>Builds the library.</summary>
        public InteractionLibrary()
        {
            float sleepMinutes = 8f * 60f;
            Add(InteractionIds.SitBench, "Sit", 30f, ResidentAnim.Sit, G(NeedType.Comfort, 15f, NeedType.Energy, 4f));
            Add(InteractionIds.WaitShelter, "Wait in the shade", 20f, ResidentAnim.Idle, G(NeedType.Comfort, 4f));
            Add(InteractionIds.CoffeePastry, "Coffee and pastry", 30f, ResidentAnim.Eat, G(NeedType.Hunger, 35f, NeedType.Fun, 15f, NeedType.Energy, 5f),
                cost: Balance.CoffeePastryPrice, finish: MoodletId.Relaxed);
            Add(InteractionIds.IceCream, "Ice cream", 15f, ResidentAnim.Eat, G(NeedType.Heat, Balance.CoolingTreatGain, NeedType.Fun, 10f, NeedType.Hunger, 5f),
                cost: Balance.IceCreamPrice, finish: MoodletId.Refreshed);
            Add(InteractionIds.Sleep, "Sleep", sleepMinutes, ResidentAnim.Lie, G(NeedType.Energy, Balance.SleepEnergyPerHour * 8f),
                finish: MoodletId.WellRested, sleep: true, endWhenRestored: true);
            Add(InteractionIds.Nap, "Nap", 60f, ResidentAnim.Lie, G(NeedType.Energy, Balance.SleepEnergyPerHour), sleep: true, endWhenRestored: true);
            Add(InteractionIds.Relax, "Relax", 45f, ResidentAnim.Sit, G(NeedType.Comfort, 25f, NeedType.Fun, 10f), finish: MoodletId.Relaxed);
            Add(InteractionIds.WatchTv, "Watch TV", 60f, ResidentAnim.Sit, G(NeedType.Fun, 40f, NeedType.Comfort, 10f), finish: MoodletId.Amused);
            Add(InteractionIds.Snack, "Have a snack", 10f, ResidentAnim.Eat, G(NeedType.Hunger, 25f));
            Add(InteractionIds.ColdDrink, "Cold drink", 5f, ResidentAnim.Eat, G(NeedType.Heat, Balance.CoolingTreatGain, NeedType.Hunger, 3f), finish: MoodletId.Refreshed);
            Add(InteractionIds.CookMeal, "Cook a meal", 40f, ResidentAnim.Use, G(NeedType.Hunger, 60f, NeedType.Fun, 5f), finish: MoodletId.GoodMeal);
            Add(InteractionIds.EatMeal, "Eat a meal", 30f, ResidentAnim.Eat, G(NeedType.Hunger, 45f, NeedType.Comfort, 5f), finish: MoodletId.GoodMeal);
            Add(InteractionIds.UseToilet, "Use the toilet", 8f, ResidentAnim.Sit, G(NeedType.Hygiene, 15f, NeedType.Comfort, 10f));
            Add(InteractionIds.Shower, "Shower", 15f, ResidentAnim.Use, G(NeedType.Hygiene, 80f, NeedType.Heat, 15f), finish: MoodletId.Refreshed, endWhenRestored: true);
            Add(InteractionIds.Bath, "Take a bath", 40f, ResidentAnim.Lie, G(NeedType.Hygiene, 90f, NeedType.Comfort, 20f, NeedType.Heat, 10f), finish: MoodletId.Refreshed);
            Add(InteractionIds.WashHands, "Wash hands", 3f, ResidentAnim.Use, G(NeedType.Hygiene, 10f));
            Add(InteractionIds.Read, "Read a book", 45f, ResidentAnim.Use, G(NeedType.Fun, 30f), finish: MoodletId.Inspired);
            Add(InteractionIds.Browse, "Browse the web", 40f, ResidentAnim.Sit, G(NeedType.Fun, 30f));
            Add(InteractionIds.WorkFromHome, "Work from home", 120f, ResidentAnim.Sit, G(NeedType.Fun, -10f, NeedType.Energy, -8f),
                pay: Balance.WorkFromHomePay, autonomy: false);
            Add(InteractionIds.WaterPlant, "Water the plant", 5f, ResidentAnim.Use, G(NeedType.Fun, 8f));
            Add(InteractionIds.ChangeClothes, "Change clothes", 5f, ResidentAnim.Use, G(NeedType.Hygiene, 10f, NeedType.Comfort, 5f));

            Defaults(SmartObjectKind.None);
            Defaults(SmartObjectKind.Bench, InteractionIds.SitBench);
            Defaults(SmartObjectKind.TramShelter, InteractionIds.WaitShelter);
            Defaults(SmartObjectKind.CafeTable, InteractionIds.CoffeePastry, InteractionIds.IceCream);
            Defaults(SmartObjectKind.Bed, InteractionIds.Sleep, InteractionIds.Nap);
            Defaults(SmartObjectKind.Sofa, InteractionIds.Relax, InteractionIds.WatchTv, InteractionIds.Nap);
            Defaults(SmartObjectKind.Armchair, InteractionIds.Relax, InteractionIds.WatchTv);
            Defaults(SmartObjectKind.Tv);
            Defaults(SmartObjectKind.Fridge, InteractionIds.Snack, InteractionIds.ColdDrink);
            Defaults(SmartObjectKind.Cooker, InteractionIds.CookMeal);
            Defaults(SmartObjectKind.Counter);
            Defaults(SmartObjectKind.DiningTable);
            Defaults(SmartObjectKind.DiningChair, InteractionIds.EatMeal);
            Defaults(SmartObjectKind.Toilet, InteractionIds.UseToilet);
            Defaults(SmartObjectKind.Shower, InteractionIds.Shower);
            Defaults(SmartObjectKind.Bath, InteractionIds.Bath);
            Defaults(SmartObjectKind.Washbasin, InteractionIds.WashHands);
            Defaults(SmartObjectKind.Bookshelf, InteractionIds.Read);
            Defaults(SmartObjectKind.Desk, InteractionIds.Browse, InteractionIds.WorkFromHome);
            Defaults(SmartObjectKind.Plant, InteractionIds.WaterPlant);
            Defaults(SmartObjectKind.Wardrobe, InteractionIds.ChangeClothes);

            for (int i = 0; i < InteractionIds.All.Length; i++)
            {
                if (!defs.ContainsKey(InteractionIds.All[i])) HLLog.Error("InteractionLibrary: no definition for " + InteractionIds.All[i]);
            }
        }

        /// <inheritdoc/>
        /// <summary>True when a neighbour visiting the flat may choose this interaction on their own.</summary>
        internal bool GuestAllowed(string interactionId) { return interactionId != null && guestAllowed.Contains(interactionId); }

        public InteractionDef Get(string interactionId)
        {
            if (interactionId == null) return null;
            InteractionDef def;
            return defs.TryGetValue(interactionId, out def) ? def : null;
        }

        /// <inheritdoc/>
        public IReadOnlyList<string> DefaultsFor(SmartObjectKind kind)
        {
            string[] ids;
            return defaults.TryGetValue(kind, out ids) ? ids : none;
        }

        /// <summary>
        /// Adds or replaces a data-driven interaction (EDU-3 street actions). Never autonomous unless the definition says so;
        /// objects list such ids explicitly in <see cref="SmartObject.Interactions"/>.
        /// </summary>
        public void Define(InteractionDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.Id)) { HLLog.Error("InteractionLibrary.Define: definition without id"); return; }
            if (def.Gains == null) def.Gains = new NeedDelta[0];
            if (string.IsNullOrEmpty(def.IconKey)) def.IconKey = IconKeys.Interaction(def.Id);
            defs[def.Id] = def;
        }

        /// <summary>Every defined interaction (for tests and tooling).</summary>
        public IEnumerable<InteractionDef> AllDefinitions { get { return defs.Values; } }

        private void Add(string id, string label, float minutes, ResidentAnim anim, NeedDelta[] gains, int cost = 0, int pay = 0,
            MoodletId finish = MoodletId.None, bool sleep = false, bool endWhenRestored = false, bool autonomy = true)
        {
            defs[id] = new InteractionDef
            {
                Id = id,
                Label = label,
                IconKey = IconKeys.Interaction(id),
                DurationMinutes = minutes,
                Gains = gains,
                Anim = anim,
                Cost = cost,
                Pay = pay,
                FinishMoodlet = finish,
                IsSleep = sleep,
                EndWhenRestored = endWhenRestored,
                AllowAutonomy = autonomy
            };
        }

        private void Defaults(SmartObjectKind kind, params string[] ids) { defaults[kind] = ids; }

        private static NeedDelta[] G(params object[] needAmounts)
        {
            var gains = new NeedDelta[needAmounts.Length / 2];
            for (int i = 0; i < gains.Length; i++) gains[i] = new NeedDelta((NeedType)needAmounts[i * 2], (float)needAmounts[i * 2 + 1]);
            return gains;
        }
    }
}
