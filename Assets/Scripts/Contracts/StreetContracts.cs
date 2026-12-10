using System;

namespace HL.Contracts
{
    /// <summary>One plot's EDU-3 state in a save (<see cref="StreetStateSave"/>). Levels: 0 kevés, 1 néhány, 2 sok.</summary>
    [Serializable]
    public sealed class StreetPlotSave
    {
        /// <summary>Plot id of street_plots.json.</summary>
        public string Id;
        /// <summary>Mowing regime: 0 mow all, 1 mosaic, 2 none.</summary>
        public int Regime;
        /// <summary>Flowering level of the grass strip.</summary>
        public int Flowering;
        /// <summary>Yard surface id (asphalt, paving_on_sand, gravel, grassgrid, unpaved).</summary>
        public string Surface;
        /// <summary>A rain barrel stands under the gutter.</summary>
        public bool HasBarrel;
        /// <summary>Litres in the barrel.</summary>
        public float BarrelLitres;
        /// <summary>The barrel was used to water the garden in this episode.</summary>
        public bool BarrelUsedThisEpisode;
        /// <summary>Attractants lying out: fallen fruit, green waste, pet bowl.</summary>
        public bool Fruit, GreenWaste, PetBowl;
        /// <summary>Boar visit level (derived from recent nights).</summary>
        public int BoarLevel;
        /// <summary>A visit last night: rooted turf shows today.</summary>
        public bool RootedToday;
        /// <summary>Visits in each of the last nights, newest last (for the level).</summary>
        public int[] RecentVisits = new int[0];
        /// <summary>Last storm: litres to the drain from the yard, from the roof, and into the barrel; day of that storm (0 = none).</summary>
        public float LastYardDrainL, LastRoofDrainL, LastBarrelInL;
        /// <summary>Day of the last storm on this plot (0 = none yet).</summary>
        public int LastStormDay;
        /// <summary>A fence built with the fence grant (EDU-2 invite; counts like a layout fence).</summary>
        public bool GrantFence;
    }

    /// <summary>EDU-3 street part of a save (<see cref="SaveGame.Street"/>).</summary>
    [Serializable]
    public sealed class StreetStateSave
    {
        /// <summary>Plots in street_plots.json order. Empty = start state.</summary>
        public StreetPlotSave[] Plots = new StreetPlotSave[0];
        /// <summary>Random state for the nightly boar roll.</summary>
        public int RngSeed;
        /// <summary>Nights rolled so far (with the seed gives a reproducible sequence).</summary>
        public int NightsRolled;
        /// <summary>Last episode whose voucher was decided.</summary>
        public int VoucherEpisode = -1;
    }

    /// <summary>
    /// EDU-3 street interactions (mowing, rainwater, boar attractants). Implemented by HL.Game.Street.StreetService (registered
    /// by GameBootstrap). Saved through <see cref="SaveGame.Street"/>.
    /// </summary>
    public interface IStreetService
    {
        /// <summary>The state for a save.</summary>
        StreetStateSave Capture();
        /// <summary>Replaces the state from a save (null or empty = start state).</summary>
        void Restore(StreetStateSave save);
    }

    /// <summary>A plot's EDU-3 state changed (action, night, storm). Published by HL.Game.Street; consumed by its visuals.</summary>
    public struct StreetPlotChanged
    {
        /// <summary>Index of the plot in street_plots.json.</summary>
        public readonly int Plot;
        /// <summary>Creates the event.</summary>
        public StreetPlotChanged(int plot) { Plot = plot; }
    }

    /// <summary>The "Kertemben a természet" voucher arrived (EDU-3 §3, letter on the autumn evening). Amount 0 is never published.</summary>
    public struct StreetVoucherGranted
    {
        /// <summary>Forint amount (25,000 or 50,000).</summary>
        public readonly int Amount;
        /// <summary>Criteria met (2 or 3).</summary>
        public readonly int Criteria;
        /// <summary>Creates the event.</summary>
        public StreetVoucherGranted(int amount, int criteria) { Amount = amount; Criteria = criteria; }
    }
}
