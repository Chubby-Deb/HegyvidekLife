using System;
using System.Collections.Generic;
using System.Text;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Species
{
    /// <summary>
    /// Species hover and seen-species journal (EDU-1, MECHANICS SP-1…SP-3). Registered by GameBootstrap as
    /// <see cref="ISpeciesService"/>. The hover system reports the nearest tree crown each frame (no extra raycast); the
    /// service maps it to a street tree of the generated <see cref="SpeciesCatalogue"/> and publishes
    /// <see cref="SpeciesHoverChanged"/>. A species card that stays open ≥ <see cref="JournalSeconds"/> real seconds enters
    /// the journal once. The "not recorded" card never does. No score, no count anywhere.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpeciesService : MonoBehaviour, ISpeciesService
    {
        /// <summary>Minimum time a card must stay open before its species enters the journal (UI threshold, EDU-1 §5).</summary>
        public const float JournalSeconds = 1f;
        /// <summary>XZ distance within which a crown centre belongs to a street tree.</summary>
        public const float MatchRadius = 0.75f;

        private SpeciesCatalogue catalogue;
        private bool catalogueMissing;
        private readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();
        private readonly Dictionary<int, StreetTreeRow> rowByTree = new Dictionary<int, StreetTreeRow>();
        private readonly Dictionary<string, SpeciesCard> cards = new Dictionary<string, SpeciesCard>(StringComparer.Ordinal);
        private readonly List<SpeciesJournalEntry> journal = new List<SpeciesJournalEntry>();
        private readonly HashSet<string> missingIdsLogged = new HashSet<string>();
        private IWorldData world;
        private bool indexed;
        private float nextIndexTry;

        private SpeciesCard hovered;
        private int hoveredTree = -1;
        private float hoverStart;
        private bool hoverJournaled;
        private Action<GameStarted> onGameStarted;

        /// <summary>Time source in real seconds (tests replace it; default Time.unscaledTime).</summary>
        public Func<float> Clock;
        private float Now { get { return Clock != null ? Clock() : Time.unscaledTime; } }

        /// <inheritdoc/>
        public int MatchedStreetTrees { get { return rowByTree.Count; } }
        /// <inheritdoc/>
        public SpeciesCard Hovered { get { return hovered; } }
        /// <inheritdoc/>
        public IReadOnlyList<SpeciesJournalEntry> Journal { get { return journal; } }

        /// <summary>The catalogue in use (tests may replace it with <see cref="UseCatalogue"/>).</summary>
        public SpeciesCatalogue Catalogue { get { EnsureCatalogue(); return catalogue; } }

        // ------------------------------------------------------------------ lifecycle

        private void Start()
        {
            onGameStarted = e => { if (e.IsNewGame) journal.Clear(); };
            Services.Events.Subscribe(onGameStarted);
        }

        private void OnDestroy()
        {
            if (onGameStarted != null) Services.Events.Unsubscribe(onGameStarted);
        }

        private void Update() { Tick(); }

        /// <summary>Journal dwell check (called every frame; tests call it with <see cref="Clock"/> set).</summary>
        public void Tick()
        {
            if (hovered == null || hovered.IsUnknown || hoverJournaled) return;
            if (Now - hoverStart < JournalSeconds) return;
            hoverJournaled = true;
            AddToJournal(hovered.Id, AddressOf(hoveredTree));
        }

        /// <summary>Replaces the catalogue (tests and fixtures) and re-indexes the street trees.</summary>
        public void UseCatalogue(SpeciesCatalogue replacement)
        {
            catalogue = replacement;
            catalogueMissing = replacement == null;
            if (catalogue != null) catalogue.Invalidate();
            cards.Clear();
            indexed = false;
            nextIndexTry = 0f;
            SetHovered(null, -1);
        }

        private void EnsureCatalogue()
        {
            if (catalogue != null || catalogueMissing) return;
            catalogue = Resources.Load<SpeciesCatalogue>(SpeciesCatalogue.ResourcePath);
            if (catalogue == null)
            {
                catalogueMissing = true;
                HLLog.Warn("species: no generated catalogue at Resources/" + SpeciesCatalogue.ResourcePath + " (run the BuildAll / species importer); tree hover stays off");
            }
        }

        private bool EnsureIndex()
        {
            if (indexed) return true;
            if (Time.unscaledTime < nextIndexTry) return false;
            nextIndexTry = Time.unscaledTime + 1f;
            EnsureCatalogue();
            if (catalogue == null) return false;
            if (world == null && !Services.TryGet(out world)) return false;
            grid.Clear();
            rowByTree.Clear();
            int unmatched = 0;
            for (int i = 0; i < catalogue.StreetTrees.Count; i++)
            {
                StreetTreeRow row = catalogue.StreetTrees[i];
                if (row == null || row.WorldIndex < 0 || row.WorldIndex >= world.Trees.Count) { unmatched++; continue; }
                rowByTree[row.WorldIndex] = row;
                Vector3 p = world.Trees[row.WorldIndex].Position;
                long key = Cell(p.x, p.z);
                List<int> list;
                if (!grid.TryGetValue(key, out list)) { list = new List<int>(2); grid[key] = list; }
                list.Add(row.WorldIndex);
            }
            if (unmatched > 0) HLLog.Warn("species: " + unmatched + " street trees of the catalogue have no world tree (re-run the importer after re-exporting the world)");
            indexed = true;
            return true;
        }

        private static long Cell(float x, float z)
        {
            long cx = (long)Mathf.Floor(x), cz = (long)Mathf.Floor(z);
            return (cx << 32) ^ (cz & 0xffffffffL);
        }

        // ------------------------------------------------------------------ hover

        /// <inheritdoc/>
        public void SetHoveredCrown(bool hit, Vector3 crownCentre)
        {
            int tree = -1;
            if (hit && EnsureIndex()) tree = StreetTreeAt(crownCentre);
            if (tree == hoveredTree) return;
            SetHovered(tree >= 0 ? CardForTree(tree) : null, tree);
        }

        /// <summary>World tree index of the street tree whose trunk is within <see cref="MatchRadius"/> (XZ) of p, or -1.</summary>
        public int StreetTreeAt(Vector3 p)
        {
            if (!EnsureIndex()) return -1;
            int best = -1;
            float bestD = MatchRadius * MatchRadius;
            int cx = Mathf.FloorToInt(p.x), cz = Mathf.FloorToInt(p.z);
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    List<int> list;
                    if (!grid.TryGetValue(Cell(cx + dx, cz + dz), out list)) continue;
                    for (int k = 0; k < list.Count; k++)
                    {
                        Vector3 q = world.Trees[list[k]].Position;
                        float d = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z);
                        if (d < bestD) { bestD = d; best = list[k]; }
                    }
                }
            return best;
        }

        /// <summary>Shows a card as hovered directly (tests of the journal threshold); null clears it.</summary>
        public void SetHoveredCard(SpeciesCard card, int tree) { SetHovered(card, tree); }

        private void SetHovered(SpeciesCard card, int tree)
        {
            bool changed = !ReferenceEquals(card, hovered) || tree != hoveredTree;
            hovered = card;
            hoveredTree = card != null ? tree : -1;
            hoverStart = Now;
            hoverJournaled = false;
            if (changed) Services.Events.Publish(new SpeciesHoverChanged(hovered, hoveredTree));
        }

        // ------------------------------------------------------------------ cards

        /// <inheritdoc/>
        public SpeciesCard CardForTree(int treeIndex)
        {
            if (!EnsureIndex()) return null;
            StreetTreeRow row;
            if (!rowByTree.TryGetValue(treeIndex, out row)) return null;   // yard, garden and backdrop trees: no species card
            if (!row.HasSpecies) return UnknownCard();
            SpeciesCard card = CardForSpecies(row.Species);
            if (card != null) return card;
            if (missingIdsLogged.Add(row.Species))
                HLLog.Warn("species: street tree at " + row.Address + " names '" + row.Species + "', which has no entry in hover_text_hu.json; showing the not-recorded card");
            return UnknownCard();
        }

        /// <inheritdoc/>
        public SpeciesCard CardForSpecies(string id)
        {
            EnsureCatalogue();
            if (catalogue == null || string.IsNullOrEmpty(id)) return null;
            if (id == SpeciesCard.UnknownId) return UnknownCard();
            SpeciesCard card;
            if (cards.TryGetValue(id, out card)) return card;
            SpeciesEntry e = catalogue.Find(id);
            if (e == null) return null;
            card = Build(e);
            cards[id] = card;
            return card;
        }

        private SpeciesCard UnknownCard()
        {
            SpeciesCard card;
            if (cards.TryGetValue(SpeciesCard.UnknownId, out card)) return card;
            string id = SpeciesCard.UnknownId;
            var sentences = new string[catalogue.UnknownSentences.Length];
            for (int i = 0; i < sentences.Length; i++)
                sentences[i] = SpeciesText.Get(SpeciesEntry.SentenceKey(id, i + 1), catalogue.UnknownSentences[i]);
            var sources = new List<string>();
            for (int i = 0; i < catalogue.UnknownSources.Length; i++)
                foreach (string s in catalogue.UnknownSources[i].Split(new[] { "; " }, StringSplitOptions.RemoveEmptyEntries))
                    if (!sources.Contains(s)) sources.Add(s);
            card = new SpeciesCard
            {
                Id = id,
                IsUnknown = true,
                Name = SpeciesText.Get(SpeciesEntry.NameKey(id), catalogue.UnknownTitle),
                Scientific = string.Empty,
                Status = string.Empty,
                Sentences = sentences,
                SourceLine = sources.Count > 0 ? "Forrás: " + string.Join("; ", sources.ToArray()) : string.Empty
            };
            cards[id] = card;
            return card;
        }

        private SpeciesCard Build(SpeciesEntry e)
        {
            var sentences = new string[e.SentencesHu.Length];
            for (int i = 0; i < sentences.Length; i++) sentences[i] = SpeciesText.Get(SpeciesEntry.SentenceKey(e.Id, i + 1), e.SentencesHu[i]);
            var linked = new List<string>();
            for (int i = 0; i < e.Linked.Length; i++)
            {
                SpeciesEntry l = catalogue.Find(e.Linked[i]);
                if (l != null) linked.Add(SpeciesText.Get(SpeciesEntry.NameKey(l.Id), l.NameHu));    // only linked ids with an entry
            }
            string[] ids = e.AllCards();
            return new SpeciesCard
            {
                Id = e.Id,
                IsUnknown = false,
                Name = SpeciesText.Get(SpeciesEntry.NameKey(e.Id), e.NameHu),
                Scientific = e.Scientific ?? string.Empty,
                Status = string.IsNullOrEmpty(e.StatusHu) ? string.Empty : SpeciesText.Get(SpeciesEntry.StatusKey(e.Id), e.StatusHu),
                Sentences = sentences,
                Linked = linked.ToArray(),
                SourceLine = ids.Length > 0 ? "Forrás: " + string.Join(", ", ids) : string.Empty,
                Image = e.Image
            };
        }

        /// <summary>Rich text of a card for the tooltip (TextMeshPro/uGUI tags only; no colour that means good or bad).</summary>
        public static string Format(SpeciesCard card)
        {
            if (card == null) return null;
            var sb = new StringBuilder(256);
            sb.Append("<size=130%><b>").Append(card.Name).Append("</b></size>");
            if (!string.IsNullOrEmpty(card.Scientific)) sb.Append("\n<size=88%><i>").Append(card.Scientific).Append("</i></size>");
            sb.Append('\n');
            if (!string.IsNullOrEmpty(card.Status)) sb.Append('\n').Append(card.Status);
            for (int i = 0; i < card.Sentences.Length; i++) sb.Append('\n').Append(card.Sentences[i]);
            if (card.Linked.Length > 0) sb.Append("\n\nEzen a fán élhet: ").Append(string.Join(", ", card.Linked));
            if (!string.IsNullOrEmpty(card.SourceLine)) sb.Append("\n\n<size=80%><color=#9AA3AD>").Append(card.SourceLine).Append("</color></size>");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ journal

        private string AddressOf(int tree)
        {
            StreetTreeRow row;
            return tree >= 0 && rowByTree.TryGetValue(tree, out row) ? row.Address : string.Empty;
        }

        /// <summary>Adds a species once (no-op for unknown ids and repeats). Public for the journal tests.</summary>
        public bool AddToJournal(string id, string firstSeenAt)
        {
            if (string.IsNullOrEmpty(id) || id == SpeciesCard.UnknownId) return false;
            for (int i = 0; i < journal.Count; i++) if (journal[i].Id == id) return false;
            journal.Add(new SpeciesJournalEntry { Id = id, FirstSeenAt = firstSeenAt ?? string.Empty });
            Services.Events.Publish(new SpeciesJournalChanged(id));
            return true;
        }

        /// <inheritdoc/>
        public SpeciesJournalSave Capture()
        {
            var save = new SpeciesJournalSave { Entries = new SpeciesJournalEntry[journal.Count] };
            for (int i = 0; i < journal.Count; i++) save.Entries[i] = new SpeciesJournalEntry { Id = journal[i].Id, FirstSeenAt = journal[i].FirstSeenAt };
            return save;
        }

        /// <inheritdoc/>
        public void Restore(SpeciesJournalSave save)
        {
            journal.Clear();
            if (save == null || save.Entries == null) return;
            for (int i = 0; i < save.Entries.Length; i++)
            {
                SpeciesJournalEntry e = save.Entries[i];
                if (e != null) AddToJournal(e.Id, e.FirstSeenAt);
            }
        }
    }
}
