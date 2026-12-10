using System;
using System.Collections.Generic;
using HL.Contracts;
using HL.Game.Street;
using UnityEngine;

namespace HL.Game.Neighbours
{
    /// <summary>
    /// EDU-2 state without scene or services (EditMode-testable): which neighbour lives with which situation, Ask / Help /
    /// Invite rules, wishes against the EDU-3 street state, the memory for the next episode and the journal notes.
    /// <see cref="NeighbourService"/> drives it from game events.
    /// </summary>
    public sealed class NeighbourModel
    {
        /// <summary>Result of a wish check: the world matches, the opposite is visible, or neither.</summary>
        public enum WishState { None, Met, Broken }

        private readonly NeighbourData data;
        private readonly StreetPlots layout;
        private readonly List<NeighbourSave> neighbours = new List<NeighbourSave>();
        private readonly List<NeighbourNoteSave> notes = new List<NeighbourNoteSave>();

        /// <summary>Invite answers drawn so far (with the seed gives a reproducible sequence).</summary>
        public int Rolls;
        /// <summary>Seed of assignment and invite answers.</summary>
        public int Seed;

        /// <summary>Creates an empty model (call <see cref="Assign"/> at a new game).</summary>
        public NeighbourModel(NeighbourData data, StreetPlots layout, int seed = 16)
        {
            this.data = data;
            this.layout = layout ?? new StreetPlots();
            Seed = seed;
        }

        /// <summary>The data (null when the file is missing: neighbours behave as before).</summary>
        public NeighbourData Data { get { return data; } }
        /// <summary>Situation neighbours.</summary>
        public IReadOnlyList<NeighbourSave> Neighbours { get { return neighbours; } }
        /// <summary>Journal notes, oldest first.</summary>
        public IReadOnlyList<NeighbourNoteSave> Notes { get { return notes; } }

        /// <summary>The state of a neighbour, or null when they have no situation.</summary>
        public NeighbourSave Of(int residentId)
        {
            for (int i = 0; i < neighbours.Count; i++) if (neighbours[i].ResidentId == residentId) return neighbours[i];
            return null;
        }

        /// <summary>A neighbour's situation, or null.</summary>
        public NeighbourData.Situation SituationOf(int residentId)
        {
            NeighbourSave n = Of(residentId);
            return n != null && data != null ? data.Find(n.Situation) : null;
        }

        // ---------- assignment ----------

        /// <summary>
        /// Gives every situation to one neighbour (seeded draw). Situations with a trait requirement go first to a neighbour who
        /// has it; when nobody has it, a neighbour is drawn and the trait is returned in <paramref name="traitsToAdd"/>.
        /// </summary>
        public void Assign(IList<int> neighbourIds, Func<int, Trait, bool> hasTrait, List<KeyValuePair<int, Trait>> traitsToAdd)
        {
            neighbours.Clear();
            notes.Clear();
            Rolls = 0;
            if (traitsToAdd != null) traitsToAdd.Clear();
            if (data == null || neighbourIds == null) return;
            var pool = new List<int>(neighbourIds);
            var rng = new System.Random(Seed * 31 + 7);
            for (int i = pool.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); int t = pool[i]; pool[i] = pool[j]; pool[j] = t; }

            var order = new List<NeighbourData.Situation>();
            foreach (NeighbourData.Situation s in data.situations) if (s != null && !string.IsNullOrEmpty(s.requiresTrait)) order.Add(s);
            foreach (NeighbourData.Situation s in data.situations) if (s != null && string.IsNullOrEmpty(s.requiresTrait)) order.Add(s);
            foreach (NeighbourData.Situation s in order)
            {
                if (pool.Count == 0) { HLLog.Warn("EDU-2: too few neighbours for situation " + s.id); break; }
                int pick = 0;
                Trait trait;
                bool needs = TryTrait(s.requiresTrait, out trait);
                if (needs)
                {
                    int found = pool.FindIndex(id => hasTrait != null && hasTrait(id, trait));
                    if (found >= 0) pick = found;
                    else
                    {
                        // keep holders of another required trait for their own situation
                        int free = pool.FindIndex(id => !HoldsRequired(id, hasTrait));
                        pick = free >= 0 ? free : 0;
                        if (traitsToAdd != null) traitsToAdd.Add(new KeyValuePair<int, Trait>(pool[pick], trait));
                    }
                }
                neighbours.Add(new NeighbourSave { Situation = s.id, ResidentId = pool[pick] });
                pool.RemoveAt(pick);
            }
        }

        private bool HoldsRequired(int id, Func<int, Trait, bool> hasTrait)
        {
            if (hasTrait == null) return false;
            foreach (NeighbourData.Situation s in data.situations)
            {
                Trait t;
                if (s != null && TryTrait(s.requiresTrait, out t) && hasTrait(id, t)) return true;
            }
            return false;
        }

        /// <summary>Parses a trait name of the data ("HeatSensitive", "Neat").</summary>
        public static bool TryTrait(string name, out Trait trait)
        {
            trait = Trait.Chatty;
            return !string.IsNullOrEmpty(name) && Enum.TryParse(name, out trait);
        }

        // ---------- Ask ----------

        /// <summary>Ask is offered once per day to a situation neighbour.</summary>
        public bool CanAsk(int residentId, int day) { NeighbourSave n = Of(residentId); return n != null && n.LastAskDay != day; }

        /// <summary>
        /// The neighbour tells their situation: returns the line (also a journal note) or null when not offered today.
        /// </summary>
        public string Ask(int residentId, int day, string name, string when)
        {
            if (!CanAsk(residentId, day)) return null;
            NeighbourSave n = Of(residentId);
            n.LastAskDay = day;
            Remember(n, day, "ask");
            string line = Pick(Lines(n).ask, day);
            AddNote(name, line, when);
            return line;
        }

        // ---------- Help ----------

        /// <summary>
        /// What Help does for a situation: the EDU-3 action and the plot and target kind it runs on. False when the wish is not
        /// an EDU-3 action (heat_night: the existing Invite in social is the help).
        /// </summary>
        public bool HelpPlan(int residentId, StreetModel street, out int plot, out SmartObjectKind kind, out string action)
        {
            plot = -1; kind = SmartObjectKind.None; action = null;
            NeighbourSave n = Of(residentId);
            if (n == null || street == null) return false;
            int own = layout.PlotOfSituation(n.Situation);
            switch (n.Situation)
            {
                case "boar_garden": plot = NextPlot(own, street); kind = SmartObjectKind.Attractant; action = "collect_fruit"; break;
                case "fruit_tree": plot = own; kind = SmartObjectKind.Attractant; action = "collect_fruit"; break;
                case "tidy_strip": plot = street.HouseholdPlot; kind = SmartObjectKind.GrassStrip; action = "mow_all"; break;
                case "paved_yard": plot = own; kind = SmartObjectKind.Gutter; action = "rain_barrel"; break;
                default: return false;
            }
            return plot >= 0;
        }

        /// <summary>The plot next to a plot that carries the boar attractant (fallen fruit first, else the plot towards the household).</summary>
        public int NextPlot(int own, StreetModel street)
        {
            if (own < 0 || street == null) return -1;
            int a = own - 1, b = own + 1;
            bool aOk = a >= 0, bOk = b < street.Count;
            if (aOk && layout.plots[a].fruit && !layout.plots[a].household) return a;
            if (bOk && layout.plots[b].fruit && !layout.plots[b].household) return b;
            int h = street.HouseholdPlot;
            if (aOk && bOk) return Mathf.Abs(a - h) < Mathf.Abs(b - h) ? a : b;
            return aOk ? a : bOk ? b : -1;
        }

        /// <summary>After the helped action completed: the neighbour's help_done line (also a journal note).</summary>
        public string Helped(int residentId, int day, string name, string when)
        {
            NeighbourSave n = Of(residentId);
            if (n == null) return null;
            Remember(n, day, "help");
            n.HelpCount++;
            string line = Pick(Lines(n).help_done, day);
            AddNote(name, line, when);
            return line;
        }

        // ---------- Invite ----------

        /// <summary>Accept chance: base + relWeight × relationship/100 + trait bonus, clamped (EDU-2 §4).</summary>
        public float AcceptChance(string scheme, float relationship, IReadOnlyList<Trait> traits)
        {
            if (data == null) return 0f;
            float p = data.AcceptBase + data.AcceptRelWeight * relationship / 100f;
            if (traits != null)
            {
                for (int i = 0; i < traits.Count; i++)
                {
                    if (traits[i] == Trait.GreenThumb) p += data.GreenThumbBonus;
                    if (traits[i] == Trait.Neat && scheme == "kertemben") p += data.NeatKertembenBonus;
                }
            }
            return Mathf.Clamp(p, data.AcceptMin, data.AcceptMax);
        }

        /// <summary>
        /// Invite is offered for a situation with a scheme not yet accepted, not after a refusal the same day, and with
        /// O1 = A only to the Green Office partner.
        /// </summary>
        public bool CanInvite(int residentId, int day, bool actorIsGreenOffice)
        {
            NeighbourData.Situation s = SituationOf(residentId);
            NeighbourSave n = Of(residentId);
            if (s == null || string.IsNullOrEmpty(s.scheme) || n.SchemeEpisode >= 0 || n.RefusedDay == day) return false;
            return actorIsGreenOffice || !data.InviteNeedsGreenOffice;
        }

        /// <summary>Draws the answer (seeded). Returns the neighbour's line; <paramref name="accepted"/> tells the answer.</summary>
        public string Invite(int residentId, int day, float relationship, IReadOnlyList<Trait> traits, string name, string when, out bool accepted)
        {
            accepted = false;
            NeighbourData.Situation s = SituationOf(residentId);
            NeighbourSave n = Of(residentId);
            if (s == null || string.IsNullOrEmpty(s.scheme)) return null;
            var rng = new System.Random(unchecked(Seed * 7919 + Rolls * 104729 + 3));
            Rolls++;
            accepted = rng.NextDouble() < AcceptChance(s.scheme, relationship, traits);
            int episode = StreetModel.EpisodeOfDay(day);
            if (accepted) n.SchemeEpisode = episode;
            else n.RefusedDay = day;
            Remember(n, day, accepted ? "invite_yes" : "invite_no");
            string line = Pick(accepted ? s.lines_hu.invite_yes : s.lines_hu.invite_no, day);
            AddNote(name, line, when);
            return line;
        }

        /// <summary>Whether an accepted scheme still acts: the episode it was accepted in and the next (EDU-2 §2).</summary>
        public static bool SchemeActive(NeighbourSave n, int episode) { return n != null && n.SchemeEpisode >= 0 && episode <= n.SchemeEpisode + 1; }

        /// <summary>
        /// Keeps accepted schemes acting on the neighbours' own plots: fence grant builds a fence (stays); "Kertemben a
        /// természet" keeps a barrel on paved_yard's plot. A neighbour without a scheme who keeps collecting (fruit_tree)
        /// clears fruit and green waste on their plot once helped and at <c>relationshipMin</c> with the household
        /// (<paramref name="relationship"/>: best household relationship, null = 0). Returns the plots changed.
        /// </summary>
        public List<int> ApplySchemes(StreetModel street, int day, Func<int, float> relationship = null)
        {
            var changed = new List<int>();
            if (street == null || data == null) return changed;
            int episode = StreetModel.EpisodeOfDay(day);
            foreach (NeighbourSave n in neighbours)
            {
                NeighbourData.Situation s = data.Find(n.Situation);
                int plot = layout.PlotOfSituation(n.Situation);
                if (s == null || plot < 0 || plot >= street.Count) continue;
                StreetPlotSave p = street.Plot(plot);
                if (s.KeepsCollecting)
                {
                    float rel = relationship != null ? relationship(n.ResidentId) : 0f;
                    if (n.HelpCount >= 1 && rel >= s.keepsCollecting.relationshipMin && (p.Fruit || p.GreenWaste))
                    { p.Fruit = false; p.GreenWaste = false; changed.Add(plot); }
                    continue;
                }
                if (n.SchemeEpisode < 0) continue;
                if (s.scheme == "fence_grant") { if (!p.GrantFence) { p.GrantFence = true; changed.Add(plot); } continue; }
                if (!SchemeActive(n, episode)) continue;
                if (n.Situation == "paved_yard" && !p.HasBarrel) { p.HasBarrel = true; changed.Add(plot); }
            }
            return changed;
        }

        /// <summary>
        /// The hover readout of a neighbour's situation (heat_night: "Évente várható trópusi éjszakák: N", the episode's fixed
        /// CLIM-2 value); null when the situation has none or the climate has no value.
        /// </summary>
        public string HoverLine(int residentId, int day, EpisodeClimate climate)
        {
            NeighbourData.Situation s = SituationOf(residentId);
            if (s == null || s.hoverReadout == null || climate == null || s.hoverReadout.quantity != "tropical_nights_year") return null;
            int n = climate.TropicalNights(StreetModel.EpisodeOfDay(day));
            if (n < 0) return null;
            string label = string.IsNullOrEmpty(s.hoverReadout.label_hu) ? "Évente várható trópusi éjszakák: {N}" : s.hoverReadout.label_hu;
            return label.Replace("{N}", n.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        // ---------- wishes ----------

        /// <summary>Whether the world matches a neighbour's wish today, shows its opposite, or neither (EDU-2 §4).</summary>
        public WishState Wish(NeighbourSave n, StreetModel street, int day)
        {
            if (n == null || street == null) return WishState.None;
            int own = layout.PlotOfSituation(n.Situation);
            switch (n.Situation)
            {
                case "heat_night": return n.WishMetDay == day && day > 0 ? WishState.Met : WishState.None;
                case "boar_garden":
                {
                    int next = NextPlot(own, street);
                    return next >= 0 && !street.Plot(next).Fruit ? WishState.Met : WishState.None;
                }
                case "tidy_strip":
                {
                    int h = street.HouseholdPlot;
                    if (h < 0) return WishState.None;
                    return street.Flowering(h) == StreetLevel.Keves ? WishState.Met : WishState.Broken;
                }
                case "paved_yard":
                {
                    if (own < 0) return WishState.None;
                    StreetPlotSave p = street.Plot(own);
                    return p.HasBarrel || street.RunoffShare(p.Surface) <= 0.3f + 1e-4f ? WishState.Met : WishState.None;
                }
                default: return WishState.None;
            }
        }

        /// <summary>Records that heat_night was invited in on a heatwave day (its wish).</summary>
        public void InvitedIn(int residentId, int day)
        {
            NeighbourSave n = Of(residentId);
            if (n != null && n.Situation == "heat_night" && StreetModel.IsStormDay(day)) n.WishMetDay = day;
        }

        /// <summary>The once-per-episode relationship bonus for a met wish: true the first time in an episode.</summary>
        public bool TakeWishBonus(NeighbourSave n, int day)
        {
            int episode = StreetModel.EpisodeOfDay(day);
            if (n == null || n.WishBonusEpisode == episode) return false;
            n.WishBonusEpisode = episode;
            return true;
        }

        /// <summary>A wish_met or wish_broken line for a bubble (null when the data has none).</summary>
        public string WishLine(NeighbourSave n, WishState state, int day)
        {
            if (n == null || state == WishState.None) return null;
            NeighbourData.Lines l = Lines(n);
            return Pick(state == WishState.Met ? l.wish_met : l.wish_broken, day);
        }

        // ---------- memory ----------

        /// <summary>
        /// The greeting of the first meeting in a new episode: a remember line when the last event is from an earlier episode,
        /// once per episode. Null otherwise.
        /// </summary>
        public string Greeting(int residentId, int day)
        {
            NeighbourSave n = Of(residentId);
            if (n == null || n.Events == null || n.Events.Length == 0) return null;
            int episode = StreetModel.EpisodeOfDay(day);
            NeighbourEventSave last = n.Events[n.Events.Length - 1];
            if (last.Episode >= episode || n.GreetedEpisode == episode) return null;
            n.GreetedEpisode = episode;
            return Pick(Lines(n).remember, day);
        }

        private static void Remember(NeighbourSave n, int day, string action)
        {
            var list = new List<NeighbourEventSave>(n.Events ?? new NeighbourEventSave[0])
            {
                new NeighbourEventSave { Episode = StreetModel.EpisodeOfDay(day), Day = day, Action = action }
            };
            while (list.Count > 8) list.RemoveAt(0);
            n.Events = list.ToArray();
        }

        // ---------- journal ----------

        private void AddNote(string name, string line, string when)
        {
            if (string.IsNullOrEmpty(line)) return;
            notes.Add(new NeighbourNoteSave { Name = name ?? "", Line = line, When = when ?? "" });
        }

        // ---------- helpers ----------

        private NeighbourData.Lines Lines(NeighbourSave n)
        {
            NeighbourData.Situation s = data != null ? data.Find(n.Situation) : null;
            return s != null && s.lines_hu != null ? s.lines_hu : new NeighbourData.Lines();
        }

        private static string Pick(string[] lines, int day)
        {
            if (lines == null || lines.Length == 0) return null;
            return lines[Mathf.Abs(day) % lines.Length];
        }

        // ---------- save ----------

        /// <summary>The state for a save (copies).</summary>
        public NeighbourStateSave Capture()
        {
            var save = new NeighbourStateSave { Rolls = Rolls, Neighbours = new NeighbourSave[neighbours.Count], Notes = new NeighbourNoteSave[notes.Count] };
            for (int i = 0; i < neighbours.Count; i++) save.Neighbours[i] = JsonUtility.FromJson<NeighbourSave>(JsonUtility.ToJson(neighbours[i]));
            for (int i = 0; i < notes.Count; i++) save.Notes[i] = new NeighbourNoteSave { Name = notes[i].Name, Line = notes[i].Line, When = notes[i].When };
            return save;
        }

        /// <summary>Replaces the state. Returns false when the save has no neighbours (the caller assigns afresh).</summary>
        public bool Restore(NeighbourStateSave save)
        {
            neighbours.Clear();
            notes.Clear();
            Rolls = 0;
            if (save == null || save.Neighbours == null || save.Neighbours.Length == 0) return false;
            Rolls = save.Rolls;
            foreach (NeighbourSave n in save.Neighbours)
                if (n != null && !string.IsNullOrEmpty(n.Situation)) neighbours.Add(JsonUtility.FromJson<NeighbourSave>(JsonUtility.ToJson(n)));
            if (save.Notes != null)
                foreach (NeighbourNoteSave n in save.Notes) if (n != null) notes.Add(new NeighbourNoteSave { Name = n.Name, Line = n.Line, When = n.When });
            return neighbours.Count > 0;
        }
    }
}
