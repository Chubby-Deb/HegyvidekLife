using System;
using System.Collections.Generic;
using UnityEngine;

namespace HL.Contracts
{
    /// <summary>
    /// One species hover card as shown to the student (EDU-1 §1, MECHANICS SP-1). All text is Hungarian, already resolved
    /// from the localization String Table (with the importer's copy as fallback). Facts only, no instruction or judgement.
    /// </summary>
    public sealed class SpeciesCard
    {
        /// <summary>Species id from hover_text_hu.json (e.g. "aesculus_hippocastanum"), or <see cref="UnknownId"/>.</summary>
        public string Id;
        /// <summary>True for the "not recorded" street-tree card (EDU-1 §3.3); such cards never enter the journal.</summary>
        public bool IsUnknown;
        /// <summary>Hungarian name (genus name only for genus-level rows), or the unknown card's title.</summary>
        public string Name;
        /// <summary>Scientific name, empty for the unknown card.</summary>
        public string Scientific;
        /// <summary>Status sentence with its card ids in the source line, or empty.</summary>
        public string Status;
        /// <summary>The A4 sentences in order.</summary>
        public string[] Sentences = new string[0];
        /// <summary>Hungarian names of linked species that have an entry (only medium/high links, EDU-1 §1).</summary>
        public string[] Linked = new string[0];
        /// <summary>"Forrás: …" line (card ids or source references).</summary>
        public string SourceLine;
        /// <summary>Illustration from A5, or null (then no picture and no empty frame).</summary>
        public Sprite Image;

        /// <summary>Id of the "not recorded" street-tree card.</summary>
        public const string UnknownId = "unknown_street_tree";
    }

    /// <summary>The species card under the pointer changed (null = no species card). Published by the species service (EDU-1).</summary>
    public struct SpeciesHoverChanged
    {
        /// <summary>The card to show, or null.</summary>
        public readonly SpeciesCard Card;
        /// <summary>Index into <see cref="IWorldData.Trees"/> of the hovered street tree, or -1.</summary>
        public readonly int TreeIndex;
        /// <summary>Creates the event.</summary>
        public SpeciesHoverChanged(SpeciesCard card, int treeIndex) { Card = card; TreeIndex = treeIndex; }
    }

    /// <summary>A species entered the seen-species journal (EDU-1 §5). No count, no score.</summary>
    public struct SpeciesJournalChanged
    {
        /// <summary>The species id that was added.</summary>
        public readonly string Id;
        /// <summary>Creates the event.</summary>
        public SpeciesJournalChanged(string id) { Id = id; }
    }

    /// <summary>One journal row: a species, in the order found, with where on the street it was first seen.</summary>
    [Serializable]
    public sealed class SpeciesJournalEntry
    {
        /// <summary>Species id.</summary>
        public string Id;
        /// <summary>Nearest house number (e.g. "Böszörményi út 28") where it was first seen.</summary>
        public string FirstSeenAt;
    }

    /// <summary>Seen-species journal part of a save (<see cref="SaveGame.Species"/>).</summary>
    [Serializable]
    public sealed class SpeciesJournalSave
    {
        /// <summary>Entries in the order found.</summary>
        public SpeciesJournalEntry[] Entries = new SpeciesJournalEntry[0];
    }

    /// <summary>
    /// Species hover and journal (EDU-1, MECHANICS SP-1…SP-3). Implemented by HL.Game.Species.SpeciesService (registered by
    /// GameBootstrap). Data comes from the generated SpeciesCatalogue (importer over team/reality/species and
    /// team/mechanics-hover), so new per-tree species are a data change only.
    /// </summary>
    public interface ISpeciesService
    {
        /// <summary>Number of street trees in the catalogue that matched a world tree.</summary>
        int MatchedStreetTrees { get; }
        /// <summary>The card currently hovered, or null.</summary>
        SpeciesCard Hovered { get; }
        /// <summary>The card for world tree <paramref name="treeIndex"/>, or null when it is not a street tree.</summary>
        SpeciesCard CardForTree(int treeIndex);
        /// <summary>The card for a species id (null when the id has no entry).</summary>
        SpeciesCard CardForSpecies(string id);
        /// <summary>Called by the hover system each frame with the nearest tree-crown hit (or none).</summary>
        void SetHoveredCrown(bool hit, Vector3 crownCentre);
        /// <summary>Journal entries in the order found.</summary>
        IReadOnlyList<SpeciesJournalEntry> Journal { get; }
        /// <summary>Copies the journal for a save.</summary>
        SpeciesJournalSave Capture();
        /// <summary>Replaces the journal from a save (null = empty).</summary>
        void Restore(SpeciesJournalSave save);
    }
}
