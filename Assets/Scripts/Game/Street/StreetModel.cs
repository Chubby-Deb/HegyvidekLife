using System;
using System.Collections.Generic;
using System.Text;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Street
{
    /// <summary>
    /// EDU-3 state of every plot and its transitions, without scene or services (EditMode-testable). The rules themselves are
    /// in <see cref="StreetRules"/>; numbers in <see cref="StreetData"/>; plot areas in <see cref="StreetPlots"/>.
    /// <see cref="StreetService"/> drives it from game events and shows it.
    /// </summary>
    public sealed class StreetModel
    {
        /// <summary>Prefix of every EDU-3 interaction id (the data's action id follows).</summary>
        public const string Prefix = "street.";
        /// <summary>Game hour of the storm on a summer day.</summary>
        public const int StormHour = 17;
        /// <summary>Game hour the voucher letter arrives on the autumn day.</summary>
        public const int VoucherHour = 19;
        /// <summary>Nights counted for the boar visit level.</summary>
        public const int BoarWindowNights = 3;

        private readonly StreetData data;
        private readonly StreetPlots layout;
        private StreetPlotSave[] plots;

        /// <summary>Seed of the nightly boar roll (set before a run for reproducible tests).</summary>
        public int RngSeed;
        /// <summary>Nights rolled so far.</summary>
        public int NightsRolled;
        /// <summary>Last episode whose voucher was decided.</summary>
        public int VoucherEpisode = -1;

        /// <summary>Creates the model in its start state.</summary>
        public StreetModel(StreetData data, StreetPlots layout, int seed = 16)
        {
            this.data = data;
            this.layout = layout ?? new StreetPlots();
            RngSeed = seed;
            Reset();
        }

        /// <summary>Numbers and labels.</summary>
        public StreetData Data { get { return data; } }
        /// <summary>Plot areas.</summary>
        public StreetPlots Layout { get { return layout; } }
        /// <summary>Number of plots.</summary>
        public int Count { get { return plots.Length; } }
        /// <summary>Index of the household's plot, or -1.</summary>
        public int HouseholdPlot { get { return layout.HouseholdIndex; } }
        /// <summary>A plot's live state (do not keep).</summary>
        public StreetPlotSave Plot(int i) { return plots[i]; }
        /// <summary>A plot's layout entry.</summary>
        public StreetPlots.Plot Area(int i) { return layout.plots[i]; }

        private StreetData.Interaction Mowing { get { return data != null ? data.Find("mowing") : null; } }
        private StreetData.Interaction Rain { get { return data != null ? data.Find("rainwater") : null; } }
        private StreetData.Interaction Boar { get { return data != null ? data.Find("boar_attractants") : null; } }

        /// <summary>Start state from the layout.</summary>
        public void Reset()
        {
            int n = layout.plots != null ? layout.plots.Length : 0;
            plots = new StreetPlotSave[n];
            for (int i = 0; i < n; i++)
            {
                StreetPlots.Plot a = layout.plots[i];
                MowRegime regime = ParseRegime(a.regime);
                plots[i] = new StreetPlotSave
                {
                    Id = a.id,
                    Regime = (int)regime,
                    Flowering = (int)StreetRules.MowTarget(Mowing, regime),
                    Surface = string.IsNullOrEmpty(a.surface) ? "unpaved" : a.surface,
                    Fruit = a.fruit,
                    GreenWaste = a.greenWaste,
                    PetBowl = a.petBowl,
                    RecentVisits = new int[0]
                };
            }
            NightsRolled = 0;
            VoucherEpisode = -1;
        }

        // ---------- queries ----------

        /// <summary>Episode of a day: 0 for the prologue (day 1), then one per three days.</summary>
        public static int EpisodeOfDay(int day) { return day <= 1 ? 0 : 1 + (day - 2) / 3; }

        /// <summary>Flowering level of a plot's grass strip.</summary>
        public StreetLevel Flowering(int plot) { return (StreetLevel)plots[plot].Flowering; }

        /// <summary>Whether flower visitors show on this day (season of the day, EDU-3 §2.1).</summary>
        public bool VisitorsShown(int day) { return StreetRules.VisitorsShown(Mowing, StreetRules.SeasonOfDay(day)); }

        /// <summary>Visitor level of a plot's strip on this day; follows flowering while shown, kevés otherwise.</summary>
        public StreetLevel Visitors(int plot, int day) { return VisitorsShown(day) ? Flowering(plot) : StreetLevel.Keves; }

        /// <summary>Runoff share of a surface id (data number runoff_&lt;surface&gt;).</summary>
        public float RunoffShare(string surface)
        {
            StreetData.Number n = data != null ? data.FindNumber("runoff_" + surface) : null;
            if (n != null) return n.value;
            HLLog.Warn("EDU-3: no runoff share for surface '" + surface + "'");
            return 0f;
        }

        /// <summary>Card id of a surface's runoff share.</summary>
        public string RunoffCard(string surface)
        {
            StreetData.Number n = data != null ? data.FindNumber("runoff_" + surface) : null;
            return n != null ? n.cardId : "";
        }

        /// <summary>Barrel capacity in litres (data barrel_volume).</summary>
        public float BarrelCapacity
        {
            get { StreetData.Number n = data != null ? data.FindNumber("barrel_volume") : null; return n != null ? n.value : 300f; }
        }

        /// <summary>Rain of the storm in mm (game balance).</summary>
        public float StormMm { get { StreetData.Interaction r = Rain; return r != null && r.balance != null && r.balance.stormMm > 0f ? r.balance.stormMm : 10f; } }

        /// <summary>Attractants lying on the plot and on its neighbours (data neighbourPlotsCounted, split both sides).</summary>
        public int AttractantsAround(int plot)
        {
            StreetData.Interaction b = Boar;
            int reach = b != null && b.balance != null ? Mathf.Max(0, b.balance.neighbourPlotsCounted / 2) : 1;
            int count = 0;
            for (int i = Mathf.Max(0, plot - reach); i <= Mathf.Min(plots.Length - 1, plot + reach); i++) count += Attractants(i);
            return count;
        }

        /// <summary>Attractants lying on one plot.</summary>
        public int Attractants(int plot)
        {
            StreetPlotSave p = plots[plot];
            return (p.Fruit ? 1 : 0) + (p.GreenWaste ? 1 : 0) + (p.PetBowl ? 1 : 0);
        }

        /// <summary>Tonight's visit chance of a plot (game balance; never shown).</summary>
        public float BoarChance(int plot)
        {
            StreetData.Interaction b = Boar;
            return StreetRules.BoarChance(b != null ? b.balance : null, AttractantsAround(plot), Fenced(plot));
        }

        /// <summary>Whether a plot is fenced (layout fence or one built with the fence grant).</summary>
        public bool Fenced(int plot) { return layout.plots[plot].fenced || plots[plot].GrantFence; }

        /// <summary>Boar visit level of a plot.</summary>
        public StreetLevel BoarLevel(int plot) { return (StreetLevel)plots[plot].BoarLevel; }

        // ---------- actions ----------

        /// <summary>The data action of an interaction id ("street.mow_all" → mow_all), or null.</summary>
        public StreetData.Action ActionOf(string interactionId)
        {
            if (data == null || interactionId == null || !interactionId.StartsWith(Prefix, StringComparison.Ordinal)) return null;
            string id = interactionId.Substring(Prefix.Length);
            foreach (StreetData.Interaction i in data.interactions)
                if (i != null && i.actions != null)
                    foreach (StreetData.Action a in i.actions) if (a != null && a.id == id) return a;
            return null;
        }

        /// <summary>Forint price of an action on a plot (per 10 m² prices use the yard area, rounded up).</summary>
        public int Price(int plot, StreetData.Action action)
        {
            if (action == null) return 0;
            if (action.priceFtPer10m2 > 0f) return Mathf.RoundToInt(action.priceFtPer10m2 * Mathf.Ceil(layout.plots[plot].yardM2 / 10f));
            return Mathf.RoundToInt(action.priceFt);
        }

        /// <summary>Whether the action makes sense now (e.g. no "collect fruit" when none lies there).</summary>
        public bool Available(int plot, string actionId)
        {
            StreetPlotSave p = plots[plot];
            switch (actionId)
            {
                case "mow_all": case "mow_mosaic": case "mow_none": return true;
                case "rain_barrel": return !p.HasBarrel;
                case "water_from_barrel": return p.HasBarrel && p.BarrelLitres > 0f;
                case "unseal_gravel": return RunoffShare(p.Surface) > RunoffShare("gravel") + 1e-4f;
                case "unseal_grassgrid": return RunoffShare(p.Surface) > RunoffShare("grassgrid") + 1e-4f;
                case "collect_fruit": return p.Fruit;
                case "remove_green_waste": return p.GreenWaste;
                case "take_bowl_in": return p.PetBowl;
                case "open_fence_call": return false; // O1 = A: only the Green Office partner (not in the household yet)
                default: return false;
            }
        }

        /// <summary>Applies a completed action. Returns false for unknown ids.</summary>
        public bool Apply(int plot, string actionId)
        {
            StreetPlotSave p = plots[plot];
            switch (actionId)
            {
                case "mow_all":
                    p.Regime = (int)MowRegime.MowAll;
                    p.Flowering = (int)StreetRules.AfterMowing(Flowering(plot), Mowing, MowRegime.MowAll);
                    return true;
                case "mow_mosaic": p.Regime = (int)MowRegime.Mosaic; return true;
                case "mow_none": p.Regime = (int)MowRegime.None; return true;
                case "rain_barrel": p.HasBarrel = true; return true;
                case "water_from_barrel": p.BarrelLitres = 0f; p.BarrelUsedThisEpisode = true; return true;
                case "unseal_gravel": p.Surface = "gravel"; return true;
                case "unseal_grassgrid": p.Surface = "grassgrid"; return true;
                case "collect_fruit": p.Fruit = false; return true;
                case "remove_green_waste": p.GreenWaste = false; return true;
                case "take_bowl_in": p.PetBowl = false; return true;
                default: return false;
            }
        }

        // ---------- time ----------

        /// <summary>
        /// A new day began. The night after a spring or autumn day rolls boar visits; every strip moves one step towards its
        /// regime's target; fruit and green waste reappear on spring and autumn days, the pet bowl every day; a spring day
        /// starts a new episode for the barrel use.
        /// </summary>
        public void NewDay(int newDay)
        {
            StreetSeason yesterday = StreetRules.SeasonOfDay(newDay - 1);
            bool night = newDay > 1 && yesterday != StreetSeason.Summer;
            if (night) RollNight();
            else for (int i = 0; i < plots.Length; i++) { plots[i].RootedToday = false; PushVisit(plots[i], 0); }

            StreetSeason today = StreetRules.SeasonOfDay(newDay);
            for (int i = 0; i < plots.Length; i++)
            {
                StreetPlotSave p = plots[i];
                p.Flowering = (int)StreetRules.NextDay(Flowering(i), Mowing, (MowRegime)p.Regime);
                StreetPlots.Plot a = layout.plots[i];
                if (today != StreetSeason.Summer)
                {
                    if (a.fruit) p.Fruit = true;
                    if (a.greenWaste) p.GreenWaste = true;
                }
                if (a.petBowl) p.PetBowl = true;
                if (today == StreetSeason.Spring) p.BarrelUsedThisEpisode = false;
            }
        }

        private void RollNight()
        {
            var rng = new System.Random(unchecked(RngSeed * 7919 + NightsRolled * 104729 + 1));
            NightsRolled++;
            for (int i = 0; i < plots.Length; i++)
            {
                float chance = BoarChance(i);
                bool visit = rng.NextDouble() < chance;
                plots[i].RootedToday = visit;
                PushVisit(plots[i], visit ? 1 : 0);
            }
        }

        private static void PushVisit(StreetPlotSave p, int visit)
        {
            var list = new List<int>(p.RecentVisits ?? new int[0]) { visit };
            while (list.Count > BoarWindowNights) list.RemoveAt(0);
            p.RecentVisits = list.ToArray();
            int sum = 0;
            foreach (int v in p.RecentVisits) sum += v;
            p.BoarLevel = sum <= 0 ? (int)StreetLevel.Keves : sum == 1 ? (int)StreetLevel.Nehany : (int)StreetLevel.Sok;
        }

        /// <summary>The 17:00 storm: yard runoff to the drain, roof water into the barrel first, the rest to the drain.</summary>
        public void Storm(int day)
        {
            float mm = StormMm;
            for (int i = 0; i < plots.Length; i++)
            {
                StreetPlotSave p = plots[i];
                StreetPlots.Plot a = layout.plots[i];
                p.LastYardDrainL = StreetRules.RunoffLitres(mm, a.yardM2, RunoffShare(p.Surface));
                float barrel, drain;
                if (p.HasBarrel)
                {
                    float before = p.BarrelLitres;
                    StreetRules.Barrel(mm, a.roofM2, BarrelCapacity, before, out barrel, out drain);
                    p.BarrelLitres = barrel;
                    p.LastBarrelInL = barrel - before;
                }
                else
                {
                    drain = StreetRules.RunoffLitres(mm, a.roofM2, 1f);
                    p.LastBarrelInL = 0f;
                }
                p.LastRoofDrainL = drain;
                p.LastStormDay = day;
            }
        }

        /// <summary>Whether a day has the storm (summer days, EDU-3 §2.2).</summary>
        public static bool IsStormDay(int day) { return StreetRules.SeasonOfDay(day) == StreetSeason.Summer; }

        /// <summary>
        /// The voucher of the household plot for this autumn day: decided once per episode. Returns the amount (0 = none).
        /// </summary>
        public int DecideVoucher(int day, out int criteria)
        {
            criteria = 0;
            int plot = HouseholdPlot;
            int episode = EpisodeOfDay(day);
            if (plot < 0 || StreetRules.SeasonOfDay(day) != StreetSeason.Autumn || VoucherEpisode == episode) return 0;
            VoucherEpisode = episode;
            StreetPlotSave p = plots[plot];
            StreetLevel visitors = Flowering(plot); // the strip's visitor state of the episode (autumn shows none on screen)
            bool rainKept = StreetRules.RainKept(p.BarrelUsedThisEpisode, RunoffShare(p.Surface));
            criteria = (Flowering(plot) >= StreetLevel.Nehany ? 1 : 0) + (visitors >= StreetLevel.Nehany ? 1 : 0) + (rainKept ? 1 : 0);
            StreetData.Kertemben rule = data != null && data.rewards != null ? data.rewards.kertemben : null;
            return StreetRules.Voucher(rule, layout.plots[plot].naturalSoilM2, Flowering(plot), visitors, rainKept);
        }

        // ---------- text ----------

        /// <summary>Hungarian name of a surface id.</summary>
        public static string SurfaceWord(string surface)
        {
            switch (surface)
            {
                case "asphalt": return "aszfalt";
                case "paving_on_sand": return "térkő homokágyon";
                case "gravel": return "stabilizált murva";
                case "grassgrid": return "gyeprács";
                default: return "burkolatlan";
            }
        }

        /// <summary>Hover text of a target: state words and card ids (no judgement, CHARTER 1.3).</summary>
        public string Hover(int plot, SmartObjectKind kind, int day)
        {
            StreetPlotSave p = plots[plot];
            var sb = new StringBuilder();
            switch (kind)
            {
                case SmartObjectKind.GrassStrip:
                    sb.Append("Fűsáv\nVirágzó növények: ").Append(StreetRules.Word(Flowering(plot)));
                    if (VisitorsShown(day)) sb.Append(" · Viráglátogatók: ").Append(StreetRules.Word(Visitors(plot, day)));
                    else sb.Append(" · Viráglátogatók: ebben az évszakban nincsenek");
                    AppendCards(sb, Mowing);
                    break;
                case SmartObjectKind.YardSurface:
                    sb.Append("Udvar: ").Append(SurfaceWord(p.Surface)).Append(", lefolyás ")
                      .Append(RunoffShare(p.Surface).ToString("0.###", System.Globalization.CultureInfo.GetCultureInfo("hu-HU")))
                      .Append(" (").Append(RunoffCard(p.Surface)).Append(')');
                    AppendStorm(sb, p);
                    break;
                case SmartObjectKind.Gutter:
                    sb.Append("Ereszcsatorna");
                    if (p.HasBarrel) sb.Append("\nEsővizes hordó: ").Append(Mathf.RoundToInt(p.BarrelLitres)).Append(" / ")
                                       .Append(Mathf.RoundToInt(BarrelCapacity)).Append(" liter (HOME-021)");
                    AppendStorm(sb, p);
                    break;
                case SmartObjectKind.Attractant:
                    sb.Append("Kint maradt: ");
                    var items = new List<string>();
                    if (p.Fruit) items.Add("lehullott gyümölcs");
                    if (p.GreenWaste) items.Add("zöldhulladék");
                    if (p.PetBowl) items.Add("tál állateledellel");
                    sb.Append(items.Count > 0 ? string.Join(", ", items) : "semmi");
                    sb.Append("\nVaddisznó-látogatás: ").Append(StreetRules.Word(BoarLevel(plot)));
                    AppendCards(sb, Boar);
                    break;
            }
            return sb.ToString();
        }

        private static void AppendStorm(StringBuilder sb, StreetPlotSave p)
        {
            if (p.LastStormDay <= 0) return;
            int drain = Mathf.RoundToInt(p.LastYardDrainL + p.LastRoofDrainL);
            sb.Append("\nA csatornába folyt: ").Append(drain).Append(" liter (udvar ").Append(Mathf.RoundToInt(p.LastYardDrainL))
              .Append(", tető ").Append(Mathf.RoundToInt(p.LastRoofDrainL)).Append(") · Hordóban: ").Append(Mathf.RoundToInt(p.BarrelLitres))
              .Append(" liter\nHOME-017 · WATER-014 · HOME-021 · SSP-011");
        }

        private static void AppendCards(StringBuilder sb, StreetData.Interaction i)
        {
            if (i == null || i.cards == null || i.cards.Length == 0) return;
            sb.Append('\n').Append(string.Join(" · ", i.cards));
        }

        // ---------- save ----------

        /// <summary>The state for a save (copies).</summary>
        public StreetStateSave Capture()
        {
            var save = new StreetStateSave { RngSeed = RngSeed, NightsRolled = NightsRolled, VoucherEpisode = VoucherEpisode, Plots = new StreetPlotSave[plots.Length] };
            for (int i = 0; i < plots.Length; i++) save.Plots[i] = JsonUtility.FromJson<StreetPlotSave>(JsonUtility.ToJson(plots[i]));
            return save;
        }

        /// <summary>Replaces the state; plots are matched by id, missing ones keep their start state.</summary>
        public void Restore(StreetStateSave save)
        {
            Reset();
            if (save == null || save.Plots == null || save.Plots.Length == 0) return;
            RngSeed = save.RngSeed;
            NightsRolled = save.NightsRolled;
            VoucherEpisode = save.VoucherEpisode;
            foreach (StreetPlotSave s in save.Plots)
            {
                if (s == null) continue;
                for (int i = 0; i < plots.Length; i++)
                    if (plots[i].Id == s.Id) { plots[i] = JsonUtility.FromJson<StreetPlotSave>(JsonUtility.ToJson(s)); break; }
            }
        }

        private static MowRegime ParseRegime(string s)
        {
            if (s == "mow_none") return MowRegime.None;
            if (s == "mow_mosaic") return MowRegime.Mosaic;
            return MowRegime.MowAll;
        }
    }
}
