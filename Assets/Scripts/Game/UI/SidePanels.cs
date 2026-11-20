using System.Collections.Generic;
using System.Globalization;
using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Bottom-right tabbed panel (spec 5.6): "Relationships" of the selected resident and "Household". Hidden in build mode.
    /// The two tab bodies are <see cref="RelationshipsPanel"/> and <see cref="HouseholdPanel"/>.
    /// </summary>
    public sealed class SideTabs : UiPanel
    {
        private RectTransform root;
        private Button relTab;
        private Button homeTab;
        private RelationshipsPanel relationships;
        private HouseholdPanel household;
        private int tab;

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var bg = Kit.Image(canvas, "SideTabs", UiSprites.Panel, UiTheme.Panel, true);
            root = UiKit.Place((RectTransform)bg.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-UiTheme.Margin, UiTheme.Margin), new Vector2(UiTheme.SidePanelWidth, UiTheme.SidePanelHeight));

            relTab = Kit.TextButton(root, "RelationshipsTab", "Relationships", UiSprites.ButtonGrey, UiTheme.Button, UiTheme.Text, UiTheme.BodySize, () => Show(0));
            UiKit.At(relTab, 12f, 10f, 182f, 44f);
            homeTab = Kit.TextButton(root, "HouseholdTab", "Household", UiSprites.ButtonGrey, UiTheme.Button, UiTheme.Text, UiTheme.BodySize, () => Show(1));
            UiKit.At(homeTab, 204f, 10f, 182f, 44f);

            var relBody = UiKit.Rect("RelationshipsBody", root);
            UiKit.Fill(relBody, 10f, 10f, 10f, 64f);
            relationships = relBody.gameObject.AddComponent<RelationshipsPanel>();
            relationships.Init(Ctx, relBody);

            var homeBody = UiKit.Rect("HouseholdBody", root);
            UiKit.Fill(homeBody, 10f, 10f, 10f, 64f);
            household = homeBody.gameObject.AddComponent<HouseholdPanel>();
            household.Init(Ctx, homeBody);

            Show(1);
        }

        private void Start()
        {
            On<BuildModeChanged>(OnBuildMode);
            root.gameObject.SetActive(!Ctx.IsBuildMode);
        }

        private void OnBuildMode(BuildModeChanged e) { root.gameObject.SetActive(!e.Active); }

        /// <summary>Shows tab 0 (relationships) or 1 (household).</summary>
        public void Show(int index)
        {
            tab = index;
            relationships.gameObject.SetActive(tab == 0);
            household.gameObject.SetActive(tab == 1);
            ((Image)relTab.targetGraphic).color = tab == 0 ? UiTheme.Accent : UiTheme.Button;
            ((Image)homeTab.targetGraphic).color = tab == 1 ? UiTheme.Accent : UiTheme.Button;
        }
    }

    /// <summary>
    /// Relationships of the selected resident (spec 5.3): other resident's name, level and a bar −100…100, highest first.
    /// Click a row to select that resident. Rebuilt on <see cref="RelationshipChanged"/> (at most twice a second).
    /// </summary>
    public sealed class RelationshipsPanel : UiPanel
    {
        private const float RowHeight = 54f;
        private const float MinRebuildSeconds = 0.5f;

        private sealed class Row
        {
            public GameObject Go;
            public UiLabel Name;
            public UiLabel Level;
            public UiLabel Value;
            public UiBar Bar;
            public int OtherId;
        }

        private readonly List<Row> rows = new List<Row>();
        private readonly List<RelationshipEntry> entries = new List<RelationshipEntry>();
        private RectTransform listContent;
        private UiLabel header;
        private UiLabel emptyLabel;
        private int residentId;
        private bool dirty = true;
        private float cooldown;

        /// <inheritdoc/>
        protected override void Build(RectTransform body)
        {
            header = Kit.Label(body, "Header", string.Empty, UiTheme.SmallSize, UiTheme.TextDim);
            UiKit.At(header, 4f, 0f, UiTheme.SidePanelWidth - 28f, 24f);
            var scroll = Kit.Scroll(body, "List", false, out listContent);
            UiKit.Fill((RectTransform)scroll.transform, 0f, 0f, 0f, 28f);
            UiKit.Column(listContent, 4f, TextAnchor.UpperLeft);
            emptyLabel = Kit.Label(body, "Empty", string.Empty, UiTheme.SmallSize + 1f, UiTheme.TextDim, UiAlign.Center, true);
            UiKit.Fill((RectTransform)emptyLabel.transform, 16f, 16f, 16f, 40f);
        }

        private void Start()
        {
            On<SelectionChanged>(OnSelection);
            On<RelationshipChanged>(OnRelationship);
            On<ResidentsReset>(OnReset);
            var sel = Ctx.Selection;
            residentId = sel != null ? sel.SelectedId : 0;
            dirty = true;
        }

        private void OnEnable() { dirty = true; }
        private void OnSelection(SelectionChanged e) { residentId = e.ResidentId; dirty = true; cooldown = 0f; }
        private void OnReset(ResidentsReset e) { residentId = 0; dirty = true; cooldown = 0f; }

        private void OnRelationship(RelationshipChanged e)
        {
            if (e.ResidentA == residentId || e.ResidentB == residentId) dirty = true;
        }

        private void Update()
        {
            if (Ctx == null) return;
            cooldown -= Time.unscaledDeltaTime;
            if (!dirty || cooldown > 0f) return;
            dirty = false;
            cooldown = MinRebuildSeconds;
            Rebuild();
        }

        private void Rebuild()
        {
            entries.Clear();
            var reg = Ctx.Residents;
            var rel = Ctx.Relationships;
            IResident r = residentId != 0 && reg != null ? reg.Get(residentId) : null;
            if (r != null && rel != null) rel.GetAll(residentId, entries);

            header.SetText(r != null ? r.GivenName + "'s relationships" : string.Empty);
            if (r == null) emptyLabel.SetText("Select a resident to see whom they know.");
            else if (entries.Count == 0) emptyLabel.SetText(r.GivenName + " does not know anyone yet. Chatting builds relationships.");
            emptyLabel.gameObject.SetActive(r == null || entries.Count == 0);

            while (rows.Count < entries.Count) rows.Add(CreateRow(rows.Count));
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                bool show = i < entries.Count;
                if (row.Go.activeSelf != show) row.Go.SetActive(show);
                if (!show) continue;
                var e = entries[i];
                row.OtherId = e.OtherId;
                var other = reg != null ? reg.Get(e.OtherId) : null;
                row.Name.SetText(other != null ? other.FullName + (other.IsHousehold ? " (household)" : string.Empty) : "Someone");
                Color c = UiTheme.RelationshipColor(e.Value);
                row.Level.SetText(UiText.Level(e.Level));
                row.Level.SetColor(c);
                row.Value.SetText(Mathf.RoundToInt(e.Value).ToString(CultureInfo.InvariantCulture));
                row.Bar.Set(e.Value / 100f, c);
            }
        }

        private Row CreateRow(int index)
        {
            var row = new Row();
            var b = Kit.Button(listContent, "Row" + index, UiSprites.Panel, UiTheme.PanelInner, null);
            b.onClick.AddListener(() => Ctx.SelectAndFocus(row.OtherId));
            UiKit.Size(b, -1f, RowHeight, 1f);
            row.Go = b.gameObject;
            row.Name = Kit.Label(b.transform, "Name", string.Empty, UiTheme.SmallSize + 1f, UiTheme.Text);
            UiKit.At(row.Name, 10f, 3f, 220f, 26f);
            row.Level = Kit.Label(b.transform, "Level", string.Empty, UiTheme.SmallSize, UiTheme.TextDim, UiAlign.Right);
            UiKit.At(row.Level, 230f, 3f, 120f, 26f);
            row.Bar = Kit.Bar(b.transform, "Bar", true);
            UiKit.At(row.Bar, 10f, 33f, 290f, 12f);
            row.Value = Kit.Label(b.transform, "Value", string.Empty, UiTheme.SmallSize - 1f, UiTheme.TextDim, UiAlign.Right);
            UiKit.At(row.Value, 304f, 27f, 46f, 22f);
            Kit.Tip(b, "Click to select. Levels: Disliked < −30, Acquaintance ≥ 10, Friend ≥ 40, Close friend ≥ 75.");
            return row;
        }
    }

    /// <summary>
    /// Household list (spec 5.6): one row per household member with a mood dot, name, feeling and current action. Click to
    /// select the member and move the camera to them. Refreshed twice a second.
    /// </summary>
    public sealed class HouseholdPanel : UiPanel
    {
        private const float RefreshSeconds = 0.5f;

        private sealed class Row
        {
            public GameObject Go;
            public Image Frame;
            public Image Dot;
            public UiLabel Name;
            public UiLabel Status;
            public int ResidentId;
            public string ShownStatus;
        }

        private readonly List<Row> rows = new List<Row>();
        private RectTransform listContent;
        private UiLabel emptyLabel;
        private float timer;

        /// <inheritdoc/>
        protected override void Build(RectTransform body)
        {
            var title = Kit.Label(body, "Header", "Your household (click to select)", UiTheme.SmallSize, UiTheme.TextDim);
            UiKit.At(title, 4f, 0f, UiTheme.SidePanelWidth - 28f, 24f);
            var scroll = Kit.Scroll(body, "List", false, out listContent);
            UiKit.Fill((RectTransform)scroll.transform, 0f, 0f, 0f, 28f);
            UiKit.Column(listContent, 6f, TextAnchor.UpperLeft);
            emptyLabel = Kit.Label(body, "Empty", "No game running.", UiTheme.SmallSize + 1f, UiTheme.TextDim, UiAlign.Center, true);
            UiKit.Fill((RectTransform)emptyLabel.transform, 16f);
        }

        private void Start()
        {
            On<SelectionChanged>(OnChanged);
            On<ResidentsReset>(OnReset);
            On<GameStarted>(OnStarted);
            On<MoodChanged>(OnMood);
        }

        private void OnEnable() { timer = 0f; }
        private void OnChanged(SelectionChanged e) { timer = 0f; }
        private void OnReset(ResidentsReset e) { timer = 0f; }
        private void OnStarted(GameStarted e) { timer = 0f; }
        private void OnMood(MoodChanged e) { timer = 0f; }

        private void Update()
        {
            if (Ctx == null) return;
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            var reg = Ctx.Residents;
            var members = reg != null ? reg.Household : null;
            int count = members != null ? members.Count : 0;
            emptyLabel.gameObject.SetActive(count == 0);
            while (rows.Count < count) rows.Add(CreateRow(rows.Count));
            var sel = Ctx.Selection;
            int selected = sel != null ? sel.SelectedId : 0;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                bool show = i < count;
                if (row.Go.activeSelf != show) row.Go.SetActive(show);
                if (!show) continue;
                var r = members[i];
                if (row.ResidentId != r.Id) { row.ResidentId = r.Id; row.ShownStatus = null; row.Name.SetText(r.FullName); }
                row.Dot.color = MoodPalette.For(r.MoodState);
                row.Frame.color = r.Id == selected ? UiTheme.RowSelected : UiTheme.PanelInner;
                var current = r.CurrentAction;
                string action = r.IsAway ? "away" : current != null ? current.Label : r.IsAsleep ? "asleep" : "idle";
                string status = UiText.Mood(r.MoodState) + ", " + UiText.Feeling(r.Feeling).ToLowerInvariant() + " · " + action;
                if (status != row.ShownStatus) { row.ShownStatus = status; row.Status.SetText(status); }
            }
        }

        private Row CreateRow(int index)
        {
            var row = new Row();
            var b = Kit.Button(listContent, "Member" + index, UiSprites.Panel, UiTheme.PanelInner, null);
            b.onClick.AddListener(() => Ctx.SelectAndFocus(row.ResidentId));
            UiKit.Size(b, -1f, 62f, 1f);
            row.Go = b.gameObject;
            row.Frame = (Image)b.targetGraphic;
            row.Dot = Kit.Image(b.transform, "MoodDot", UiSprites.RoundGrey, Color.white);
            UiKit.At(row.Dot, 12f, 19f, 24f, 24f);
            row.Name = Kit.Label(b.transform, "Name", string.Empty, UiTheme.BodySize, UiTheme.Text);
            row.Name.SetBold(true);
            UiKit.At(row.Name, 46f, 4f, 310f, 28f);
            row.Status = Kit.Label(b.transform, "Status", string.Empty, UiTheme.SmallSize - 1f, UiTheme.TextDim);
            UiKit.At(row.Status, 46f, 32f, 314f, 24f);
            Kit.Tip(b, "Click to select and look at them (Tab cycles, F follows).");
            return row;
        }
    }
}
