using System.Collections.Generic;
using System.Text;
using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// "Látott fajok", the seen-species journal (EDU-1 §5, MECHANICS SP-3). Opened with J. Lists the species in the order
    /// found: name, scientific name, picture, the card sentences and where on the street it was first seen. Deliberately no
    /// score, no count, no "x of y", no badge and no celebrating sound: discovery is its own reward. Hungarian only.
    /// </summary>
    public sealed class SpeciesJournalWindow : UiWindow
    {
        /// <summary>Window title.</summary>
        public const string Title = "Látott fajok";

        private RectTransform list;
        private UiLabel emptyLabel;
        private readonly List<UiLabel> rows = new List<UiLabel>();
        private readonly List<Image> pictures = new List<Image>();

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var content = BuildWindow(canvas, "journal", UiModals.MenuReason, false, Title, 760f, 720f, 0.35f);
            RectTransform scrollContent;
            var scroll = Kit.Scroll(content, "Entries", false, out scrollContent);
            UiKit.Fill((RectTransform)scroll.transform, 0f, 70f, 0f, 0f);
            list = scrollContent;
            UiKit.Column(list, 14f, TextAnchor.UpperLeft, 6);
            emptyLabel = Kit.Label(content, "Empty", "Még nincs bejegyzés. Vidd a mutatót egy utcai fa fölé, és olvasd el a kártyáját.",
                UiTheme.BodySize, UiTheme.TextDim, UiAlign.Center, true);
            UiKit.Fill((RectTransform)emptyLabel.transform, 20f, 70f, 20f, 0f);
            var close = Kit.TextButton(content, "Close", "Bezárás (J)", UiSprites.ButtonGrey, UiTheme.Button, UiTheme.Text, UiTheme.BodySize, Close);
            UiKit.Place((RectTransform)close.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(240f, 56f));
        }

        /// <inheritdoc/>
        public override void Open()
        {
            Refresh();
            base.Open();
        }

        /// <summary>Rebuilds the rows from <see cref="ISpeciesService.Journal"/>.</summary>
        public void Refresh()
        {
            ISpeciesService species;
            Services.TryGet(out species);
            IReadOnlyList<SpeciesJournalEntry> entries = species != null ? species.Journal : null;
            int n = entries != null ? entries.Count : 0;
            while (rows.Count < n)
            {
                var pic = Kit.Image(list, "Picture", null, Color.white);
                pic.preserveAspect = true;
                UiKit.Size(pic, 160f, 110f);
                pictures.Add(pic);
                var row = Kit.Label(list, "Entry", string.Empty, UiTheme.BodySize, UiTheme.Text, UiAlign.TopLeft, true);
                var le = row.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 680f;
                rows.Add(row);
            }
            for (int i = 0; i < rows.Count; i++)
            {
                bool show = i < n;
                SpeciesCard card = show ? species.CardForSpecies(entries[i].Id) : null;
                rows[i].gameObject.SetActive(show && card != null);
                pictures[i].sprite = card != null ? card.Image : null;
                pictures[i].gameObject.SetActive(show && card != null && card.Image != null);
                if (show && card != null) rows[i].SetText(Row(card, entries[i].FirstSeenAt));
            }
            emptyLabel.gameObject.SetActive(n == 0);
        }

        private static string Row(SpeciesCard card, string firstSeenAt)
        {
            var sb = new StringBuilder(256);
            sb.Append("<b>").Append(card.Name).Append("</b>");
            if (!string.IsNullOrEmpty(card.Scientific)) sb.Append("  <i>").Append(card.Scientific).Append("</i>");
            if (!string.IsNullOrEmpty(card.Status)) sb.Append('\n').Append(card.Status);
            for (int i = 0; i < card.Sentences.Length; i++) sb.Append('\n').Append(card.Sentences[i]);
            if (!string.IsNullOrEmpty(firstSeenAt)) sb.Append("\n<size=85%>Először itt láttad: ").Append(firstSeenAt).Append("</size>");
            if (!string.IsNullOrEmpty(card.SourceLine)) sb.Append("\n<size=80%><color=#9AA3AD>").Append(card.SourceLine).Append("</color></size>");
            return sb.ToString();
        }

        /// <summary>Every text the window currently shows (tests: no count, no total).</summary>
        public void CollectTexts(List<string> into)
        {
            foreach (var t in GetComponentsInChildren<TMPro.TMP_Text>(true)) into.Add(t.text);
            foreach (var t in GetComponentsInChildren<Text>(true)) into.Add(t.text);
        }
    }
}
