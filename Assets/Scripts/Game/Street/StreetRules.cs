using System;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Street
{
    /// <summary>NS-2 state words of EDU-3: few / some / many.</summary>
    public enum StreetLevel { Keves = 0, Nehany = 1, Sok = 2 }

    /// <summary>The three days of an episode (GAME_SPINE §2).</summary>
    public enum StreetSeason { Spring, Summer, Autumn }

    /// <summary>Mowing regime of a grass strip (EDU-3 §2.1).</summary>
    public enum MowRegime { MowAll, Mosaic, None }

    /// <summary>
    /// EDU-3 rules as pure functions (no scene, no randomness): mowing state, runoff, rain barrel, boar visit chance and the
    /// "Kertemben a természet" voucher. Numbers come from <see cref="StreetData"/>; nothing here is an evidence value itself.
    /// </summary>
    public static class StreetRules
    {
        /// <summary>Hungarian state word as shown on hover.</summary>
        public static string Word(StreetLevel level)
        {
            switch (level) { case StreetLevel.Keves: return "kevés"; case StreetLevel.Nehany: return "néhány"; default: return "sok"; }
        }

        /// <summary>Parses a state word of the data file.</summary>
        public static StreetLevel Parse(string word)
        {
            if (word == "sok") return StreetLevel.Sok;
            if (word == "néhány") return StreetLevel.Nehany;
            return StreetLevel.Keves;
        }

        /// <summary>
        /// Season of a game day until the episode structure (GAME_SPINE §2) exists: day 1 is the July prologue (summer),
        /// then spring, summer, autumn repeat.
        /// </summary>
        public static StreetSeason SeasonOfDay(int day)
        {
            if (day <= 1) return StreetSeason.Summer;
            switch ((day - 2) % 3) { case 0: return StreetSeason.Spring; case 1: return StreetSeason.Summer; default: return StreetSeason.Autumn; }
        }

        /// <summary>Target state of a regime (data: interactions[mowing].state.target).</summary>
        public static StreetLevel MowTarget(StreetData.Interaction mowing, MowRegime regime)
        {
            StreetData.StateTargets t = mowing != null && mowing.state != null ? mowing.state.target : null;
            if (t == null) return regime == MowRegime.MowAll ? StreetLevel.Keves : regime == MowRegime.Mosaic ? StreetLevel.Nehany : StreetLevel.Sok;
            return Parse(regime == MowRegime.MowAll ? t.mow_all : regime == MowRegime.Mosaic ? t.mow_mosaic : t.mow_none);
        }

        /// <summary>Mowing everything drops the state to its target at once (the cut removes flowers the same day).</summary>
        public static StreetLevel AfterMowing(StreetLevel current, StreetData.Interaction mowing, MowRegime regime)
        {
            return regime == MowRegime.MowAll ? MowTarget(mowing, regime) : current;
        }

        /// <summary>One played day: the state moves at most stepPerDay steps towards the regime's target (NS-2).</summary>
        public static StreetLevel NextDay(StreetLevel current, StreetData.Interaction mowing, MowRegime regime)
        {
            int target = (int)MowTarget(mowing, regime);
            int step = mowing != null && mowing.state != null ? Mathf.Max(1, mowing.state.stepPerDay) : 1;
            int c = (int)current;
            c = c < target ? Mathf.Min(target, c + step) : Mathf.Max(target, c - step);
            return (StreetLevel)c;
        }

        /// <summary>Whether flower visitors show on a day of this season (data: visitorsSeasons; default spring + summer).</summary>
        public static bool VisitorsShown(StreetData.Interaction mowing, StreetSeason season)
        {
            string[] seasons = mowing != null && mowing.state != null ? mowing.state.visitorsSeasons : null;
            if (seasons == null || seasons.Length == 0) return season != StreetSeason.Autumn;
            string s = season.ToString().ToLowerInvariant();
            return Array.IndexOf(seasons, s) >= 0;
        }

        /// <summary>Litres running off a surface: rain (mm) × area (m²) × runoff share (EDU-3 §2.2).</summary>
        public static float RunoffLitres(float rainMm, float areaM2, float share)
        {
            return Mathf.Max(0f, rainMm) * Mathf.Max(0f, areaM2) * Mathf.Clamp01(share);
        }

        /// <summary>Roof water into the barrel first, capped by its free space; the rest to the drain.</summary>
        public static void Barrel(float rainMm, float roofM2, float capacityL, float alreadyL, out float barrelL, out float drainL)
        {
            float roof = Mathf.Max(0f, rainMm) * Mathf.Max(0f, roofM2);
            float free = Mathf.Max(0f, capacityL - Mathf.Max(0f, alreadyL));
            float into = Mathf.Min(roof, free);
            barrelL = Mathf.Max(0f, alreadyL) + into;
            drainL = roof - into;
        }

        /// <summary>
        /// Chance of a boar visit on a plot for one night: base + per attractant (on the plot and its neighbours), times the
        /// fence factor when fenced; clamped to 0…1. Game balance values, never shown (no population number anywhere, NS-2).
        /// </summary>
        public static float BoarChance(StreetData.Balance balance, int attractants, bool fenced)
        {
            if (balance == null) return 0f;
            float p = balance.visitChanceBase + balance.visitChancePerAttractant * Mathf.Max(0, attractants);
            if (fenced) p *= balance.fenceFactor;
            return Mathf.Clamp01(p);
        }

        /// <summary>
        /// "Kertemben a természet" voucher (FLORA-021): the three modelled criteria; 2 met → 25,000 Ft, 3 → 50,000 Ft, never the
        /// 100,000 Ft tier; plots under the minimum area get nothing.
        /// </summary>
        public static int Voucher(StreetData.Kertemben rule, float plotM2, StreetLevel flowering, StreetLevel visitors, bool rainKept)
        {
            float min = rule != null ? rule.minPlotM2 : 50f;
            if (plotM2 < min) return 0;
            int met = (flowering >= StreetLevel.Nehany ? 1 : 0) + (visitors >= StreetLevel.Nehany ? 1 : 0) + (rainKept ? 1 : 0);
            return met >= 3 ? 50000 : met == 2 ? 25000 : 0;
        }

        /// <summary>Rain kept on site in an episode: the barrel was used, or the yard's runoff share is at most 0.3.</summary>
        public static bool RainKept(bool barrelUsed, float yardRunoffShare)
        {
            return barrelUsed || yardRunoffShare <= 0.3f + 1e-4f;
        }
    }
}
