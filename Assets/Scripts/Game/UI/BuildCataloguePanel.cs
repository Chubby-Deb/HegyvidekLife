using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Build-mode panel along the bottom (spec 5.5/5.6): tools (move, sell, eyedropper, undo, redo, done), category tabs
    /// (11 catalogue categories plus Walls and Floors), a horizontally scrolling grid of tiles with thumbnail, name, price
    /// and décor, the budget, the active item or finish, and a live hint (invalid-placement reason from M7, room paint
    /// cost, décor of the room under the pointer). Uses <see cref="IBuildService"/>, <see cref="ICatalogue"/>,
    /// <see cref="IEconomy"/> and <see cref="BuildServiceExtras"/>. Visible only while build mode is on.
    /// </summary>
    public sealed class BuildCataloguePanel : UiPanel
    {
        private const int CategoryCount = 11;
        private const int WallsTab = 11;
        private const int FloorsTab = 12;
        private const float TileWidth = 150f;
        private const float TileHeight = 122f;
        private const float InfoWidth = 310f;
        private const float ToolsWidth = 232f;
        private const float TileSpacing = 8f;
        private const float GridBarHeight = 8f;
        private const float HintSeconds = 0.1f;

        private sealed class Tile
        {
            public Button Button;
            public Image Thumb;
            public UiLabel Name;
            public UiLabel Price;
            public string ItemId;
            public string FinishId;
            public int Cost;
        }

        private static readonly BuildTool[] ToolOrder = { BuildTool.Select, BuildTool.Sell, BuildTool.Eyedropper };

        private RectTransform root;
        private readonly Button[] tabs = new Button[13];
        private readonly Button[] toolButtons = new Button[3];
        private Button undoButton;
        private Button redoButton;
        private RectTransform gridContent;
        private ScrollRect gridScroll;
        private Scrollbar gridBar;
        private float fittedGridWidth = -1f;
        private readonly List<Tile> tiles = new List<Tile>();
        private readonly List<CatalogItem> items = new List<CatalogItem>();
        private UiLabel budgetLabel;
        private UiLabel selectedName;
        private UiLabel selectedDetail;
        private UiLabel hintLabel;
        private UiLabel roomLabel;
        private UiLabel emptyLabel;
        private readonly StringBuilder sb = new StringBuilder(128);

        private int tab;
        private float hintTimer;
        private int shownMoney = int.MinValue;
        private PlacementIssue shownIssue = (PlacementIssue)(-1);
        private BuildTool shownTool = (BuildTool)(-1);
        private int shownRoom = int.MinValue;
        private string shownActive;

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var bg = Kit.Image(canvas, "BuildPanel", UiSprites.Panel, UiTheme.Panel, true);
            root = UiKit.Place((RectTransform)bg.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, UiTheme.Margin), new Vector2(-2f * UiTheme.Margin, UiTheme.BuildPanelHeight));

            // ---------------------------------------------------------------- tools (left)
            var title = Kit.Label(root, "Title", "Build mode", UiTheme.HeaderSize, UiTheme.Text);
            title.SetBold(true);
            UiKit.At(title, 16f, 8f, ToolsWidth - 16f, 34f);
            string[] toolIcons = { UiSprites.IconMove, UiSprites.IconSell, UiSprites.IconEyedropper };
            string[] toolNames = { "Move", "Sell", "Copy" };
            string[] toolTips =
            {
                "Move: click an item to pick it up, click again to put it down. R rotates.",
                "Sell: click an item to sell it for " + Mathf.RoundToInt(GameConstants.SellRefund * 100f).ToString(CultureInfo.InvariantCulture) + " % of its price (Delete sells the item under the pointer).",
                "Eyedropper: click an item to buy another one like it."
            };
            for (int i = 0; i < 3; i++)
            {
                BuildTool tool = ToolOrder[i];
                var b = Kit.IconButton(root, "Tool" + tool, UiSprites.Tile, UiTheme.Button, Kit.Sprite(toolIcons[i]), UiTheme.Icon, 13f, () => SetTool(tool));
                UiKit.At(b, 16f + i * 72f, 50f, 62f, 62f);
                AddCaption(b.transform, toolNames[i]);
                Kit.Tip(b, toolTips[i]);
                toolButtons[i] = b;
            }
            undoButton = Kit.IconButton(root, "Undo", UiSprites.Tile, UiTheme.Button, Kit.Sprite(UiSprites.IconUndo), UiTheme.Icon, 13f, Undo);
            UiKit.At(undoButton, 16f, 140f, 62f, 62f);
            AddCaption(undoButton.transform, "Undo");
            Kit.Tip(undoButton, "Undo (Ctrl/Cmd+Z), money included");
            redoButton = Kit.IconButton(root, "Redo", UiSprites.Tile, UiTheme.Button, Kit.Sprite(UiSprites.IconUndo), UiTheme.Icon, 13f, Redo);
            UiKit.At(redoButton, 88f, 140f, 62f, 62f);
            var redoIcon = UiKit.IconOf(redoButton);
            if (redoIcon != null) redoIcon.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            AddCaption(redoButton.transform, "Redo");
            Kit.Tip(redoButton, "Redo (Ctrl/Cmd+Shift+Z)");
            var done = Kit.IconButton(root, "Done", UiSprites.Tile, UiTheme.Good, Kit.Sprite(UiSprites.IconCheck), Color.white, 13f, Done);
            UiKit.At(done, 160f, 140f, 62f, 62f);
            AddCaption(done.transform, "Done");
            Kit.Tip(done, "Leave build mode (B or Esc). Purchases become final.");

            var budgetTitle = Kit.Label(root, "BudgetTitle", "Budget", UiTheme.SmallSize, UiTheme.TextDim);
            UiKit.At(budgetTitle, 16f, 236f, ToolsWidth - 16f, 22f);
            budgetLabel = Kit.Label(root, "Budget", string.Empty, UiTheme.HeaderSize, UiTheme.Warn);
            budgetLabel.SetBold(true);
            UiKit.At(budgetLabel, 16f, 258f, ToolsWidth - 16f, 36f);

            // ---------------------------------------------------------------- tabs + grid (middle)
            var middle = UiKit.Rect("Middle", root);
            UiKit.Fill(middle, ToolsWidth + 12f, 10f, InfoWidth + 22f, 8f);
            var tabRow = UiKit.Rect("Tabs", middle);
            UiKit.Place(tabRow, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 40f));
            var tabGroup = UiKit.Row(tabRow, 4f, TextAnchor.MiddleLeft);
            tabGroup.childForceExpandWidth = true;
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                string text = i < CategoryCount ? UiText.Category((CatalogCategory)i) : i == WallsTab ? "Walls" : "Floors";
                var b = Kit.TextButton(tabRow, "Tab" + text, text, UiSprites.ButtonGrey, UiTheme.Button, UiTheme.Text, UiTheme.SmallSize - 2f, () => ShowTab(index));
                UiKit.Size(b, -1f, 40f, 1f);
                Kit.Tip(b, i == WallsTab ? "Wall paints and wallpapers (price per m² of wall)" : i == FloorsTab ? "Floors (price per m²)" : text);
                tabs[i] = b;
            }

            gridScroll = Kit.Scroll(middle, "Grid", true, out gridContent);
            UiKit.Fill((RectTransform)gridScroll.transform, 0f, 0f, 0f, 48f);
            // Two tile rows (2 x 122 + 8 = 252) sit above a thin scrollbar that shows there is more to the right.
            UiKit.Fill(gridScroll.viewport, 0f, GridBarHeight + 4f, 0f, 0f);
            gridBar = BuildGridScrollbar((RectTransform)gridScroll.transform);
            gridScroll.horizontalScrollbar = gridBar;
            gridScroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            var grid = gridContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(TileWidth, TileHeight);
            grid.spacing = new Vector2(TileSpacing, TileSpacing);
            grid.startAxis = GridLayoutGroup.Axis.Vertical;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            grid.constraintCount = 2;
            emptyLabel = Kit.Label(middle, "Empty", string.Empty, UiTheme.BodySize, UiTheme.TextDim, UiAlign.Center, true);
            UiKit.Fill((RectTransform)emptyLabel.transform, 20f, 20f, 20f, 60f);

            // ---------------------------------------------------------------- info (right)
            var info = Kit.Image(root, "Info", UiSprites.Panel, UiTheme.PanelInner);
            UiKit.Place((RectTransform)info.transform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(InfoWidth, -20f));
            selectedName = Kit.Label(info.transform, "Selected", string.Empty, UiTheme.BodySize, UiTheme.Text, UiAlign.Left);
            selectedName.SetBold(true);
            UiKit.At(selectedName, 14f, 10f, InfoWidth - 28f, 30f);
            selectedDetail = Kit.Label(info.transform, "Detail", string.Empty, UiTheme.SmallSize, UiTheme.TextDim, UiAlign.TopLeft, true);
            UiKit.At(selectedDetail, 14f, 42f, InfoWidth - 28f, 70f);
            hintLabel = Kit.Label(info.transform, "Hint", string.Empty, UiTheme.SmallSize, UiTheme.Text, UiAlign.TopLeft, true);
            UiKit.At(hintLabel, 14f, 116f, InfoWidth - 28f, 96f);
            roomLabel = Kit.Label(info.transform, "Room", string.Empty, UiTheme.SmallSize, UiTheme.Accent, UiAlign.TopLeft, true);
            UiKit.At(roomLabel, 14f, 216f, InfoWidth - 28f, 76f);

            root.gameObject.SetActive(false);
        }

        private void AddCaption(Transform button, string text)
        {
            var label = Kit.Label(button, "Caption", text, UiTheme.SmallSize - 3f, UiTheme.TextDim, UiAlign.Center);
            UiKit.Place((RectTransform)label.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(76f, 20f));
        }

        private void Start()
        {
            On<BuildModeChanged>(OnBuildMode);
            On<BuildToolChanged>(OnTool);
            On<BuildHistoryChanged>(OnHistory);
            On<MoneyChanged>(OnMoney);
            On<HomeLayoutChanged>(OnLayout);
            ShowTab(0);
            root.gameObject.SetActive(Ctx.IsBuildMode);
        }

        private void OnBuildMode(BuildModeChanged e)
        {
            root.gameObject.SetActive(e.Active);
            if (!e.Active) return;
            shownMoney = int.MinValue;
            shownActive = null;
            shownTool = (BuildTool)(-1);
            RefreshTabContent();
            RefreshHistory();
        }

        private void OnTool(BuildToolChanged e) { shownTool = (BuildTool)(-1); shownRoom = int.MinValue; RefreshSelection(); }
        private void OnHistory(BuildHistoryChanged e) { undoButton.interactable = e.CanUndo; redoButton.interactable = e.CanRedo; }
        private void OnMoney(MoneyChanged e) { shownMoney = int.MinValue; }
        private void OnLayout(HomeLayoutChanged e) { shownRoom = int.MinValue; }

        private void RefreshHistory()
        {
            var b = Ctx.Build;
            undoButton.interactable = b != null && b.CanUndo;
            redoButton.interactable = b != null && b.CanRedo;
        }

        private void SetTool(BuildTool tool)
        {
            var b = Ctx.Build;
            if (b == null) { Ctx.Play(UiSound.Error); return; }
            b.SetTool(tool);
        }

        private void Undo()
        {
            var b = Ctx.Build;
            if (b == null || !b.CanUndo) { Ctx.Play(UiSound.Error); return; }
            b.Undo();
        }

        private void Redo()
        {
            var b = Ctx.Build;
            if (b == null || !b.CanRedo) { Ctx.Play(UiSound.Error); return; }
            b.Redo();
        }

        private void Done()
        {
            var b = Ctx.Build;
            if (b != null) b.SetActive(false);
        }

        /// <summary>Thin horizontal scrollbar along the bottom of the catalogue grid (hidden when everything fits).</summary>
        private static Scrollbar BuildGridScrollbar(RectTransform gridRoot)
        {
            var track = UiKit.Rect("Scrollbar", gridRoot);
            UiKit.Place(track, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, GridBarHeight));
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = UiTheme.PanelInner;
            var area = UiKit.Rect("SlidingArea", track);
            UiKit.Fill(area, 0f);
            var handle = UiKit.Rect("Handle", area);
            UiKit.Fill(handle, 0f);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = UiTheme.Accent;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle;
            bar.targetGraphic = handleImage;
            bar.direction = Scrollbar.Direction.LeftToRight;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            return bar;
        }

        /// <summary>
        /// Narrows the grid viewport (and its scrollbar) to a whole number of tile columns, so no tile is cut mid-word
        /// against the info panel. Runs whenever the available width changes (resolution or UI scale).
        /// </summary>
        private void FitGridToColumns()
        {
            var gridRoot = (RectTransform)gridScroll.transform;
            float available = gridRoot.rect.width;
            if (available <= 0f || Mathf.Approximately(available, fittedGridWidth)) return;
            fittedGridWidth = available;
            float step = TileWidth + TileSpacing;
            int columns = Mathf.Max(1, Mathf.FloorToInt((available + TileSpacing) / step));
            float width = Mathf.Min(available, columns * step - TileSpacing);
            float cut = available - width;
            var viewport = gridScroll.viewport;
            viewport.offsetMax = new Vector2(-cut, viewport.offsetMax.y);
            var bar = (RectTransform)gridBar.transform;
            bar.offsetMax = new Vector2(-cut, bar.offsetMax.y);
        }

        private void ShowTab(int index)
        {
            tab = Mathf.Clamp(index, 0, tabs.Length - 1);
            for (int i = 0; i < tabs.Length; i++) ((Image)tabs[i].targetGraphic).color = i == tab ? UiTheme.Accent : UiTheme.Button;
            RefreshTabContent();
            gridScroll.horizontalNormalizedPosition = 0f;
        }

        private void RefreshTabContent()
        {
            var cat = Ctx.Catalogue;
            int count = 0;
            if (cat == null)
            {
                emptyLabel.SetText("The catalogue is not available (build mode module missing).");
            }
            else if (tab < CategoryCount)
            {
                items.Clear();
                cat.GetByCategory((CatalogCategory)tab, items);
                for (int i = 0; i < items.Count; i++)
                {
                    var it = items[i];
                    if (it == null) continue;
                    var tile = TileAt(count++);
                    tile.ItemId = it.Id;
                    tile.FinishId = null;
                    tile.Cost = it.Price;
                    UiKit.SetIcon(tile.Thumb, it.Thumbnail != null ? it.Thumbnail : Kit.Sprite(UiSprites.IconCart));
                    tile.Name.SetText(it.DisplayName);
                    tile.Price.SetText(GameConstants.FormatMoney(it.Price) + "  ·  Décor " + it.Decor.ToString(CultureInfo.InvariantCulture));
                }
                emptyLabel.SetText("Nothing in this category.");
            }
            else
            {
                var list = tab == WallsTab ? cat.WallFinishes : cat.FloorFinishes;
                for (int i = 0; i < list.Count; i++)
                {
                    var f = list[i];
                    if (f == null) continue;
                    var tile = TileAt(count++);
                    tile.ItemId = null;
                    tile.FinishId = f.Id;
                    tile.Cost = f.Price;
                    UiKit.SetIcon(tile.Thumb, f.Thumbnail != null ? f.Thumbnail : Kit.Sprite(UiSprites.IconGrid));
                    tile.Name.SetText(f.DisplayName);
                    tile.Price.SetText(GameConstants.FormatMoney(f.Price) + "/m²  ·  Décor " + f.Decor.ToString(CultureInfo.InvariantCulture));
                }
                emptyLabel.SetText("No finishes available.");
            }
            for (int i = 0; i < tiles.Count; i++)
            {
                bool show = i < count;
                if (tiles[i].Button.gameObject.activeSelf != show) tiles[i].Button.gameObject.SetActive(show);
            }
            emptyLabel.gameObject.SetActive(count == 0);
            shownMoney = int.MinValue;
            RefreshSelection();
        }

        private Tile TileAt(int index)
        {
            while (tiles.Count <= index) tiles.Add(CreateTile(tiles.Count));
            return tiles[index];
        }

        private Tile CreateTile(int index)
        {
            var tile = new Tile();
            tile.Button = Kit.Button(gridContent, "Tile" + index, UiSprites.Tile, UiTheme.PanelInner, () => OnTileClicked(tile), false);
            tile.Thumb = Kit.Icon(tile.Button.transform, "Thumb", null, Color.white, 70f);
            UiKit.Place((RectTransform)tile.Thumb.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(70f, 70f));
            tile.Name = Kit.Label(tile.Button.transform, "Name", string.Empty, UiTheme.SmallSize - 2f, UiTheme.Text, UiAlign.Center);
            UiKit.At(tile.Name, 6f, 78f, TileWidth - 12f, 20f);
            tile.Price = Kit.Label(tile.Button.transform, "Price", string.Empty, UiTheme.SmallSize - 4f, UiTheme.Warn, UiAlign.Center);
            UiKit.At(tile.Price, 4f, 98f, TileWidth - 8f, 18f);
            Kit.Tip(tile.Button, () => TileTip(tile));
            return tile;
        }

        private void OnTileClicked(Tile tile)
        {
            var b = Ctx.Build;
            if (b == null) { Ctx.Play(UiSound.Error); return; }
            var economy = Ctx.Economy;
            if (tile.ItemId != null)
            {
                if (economy != null && !economy.CanAfford(tile.Cost))
                {
                    Ctx.Play(UiSound.Error);
                    var it = Ctx.Catalogue != null ? Ctx.Catalogue.Find(tile.ItemId) : null;
                    Ctx.Notify("Cannot afford " + (it != null ? it.DisplayName : "that") + " (" + GameConstants.FormatMoney(tile.Cost) + ").",
                        NotificationKind.Warning, IconKeys.Money);
                    return;
                }
                Ctx.Play(UiSound.Click);
                b.BeginPlacement(tile.ItemId);
            }
            else if (tile.FinishId != null)
            {
                Ctx.Play(UiSound.Click);
                b.BeginPaint(tile.FinishId);
            }
        }

        private string TileTip(Tile tile)
        {
            var cat = Ctx.Catalogue;
            if (cat == null) return null;
            sb.Length = 0;
            if (tile.ItemId != null)
            {
                var it = cat.Find(tile.ItemId);
                if (it == null) return null;
                sb.Append(it.DisplayName).Append('\n').Append(GameConstants.FormatMoney(it.Price)).Append(", décor ").Append(it.Decor);
                sb.Append("\nSize ").Append(it.Footprint.x.ToString("0.##", CultureInfo.InvariantCulture)).Append(" × ")
                    .Append(it.Footprint.y.ToString("0.##", CultureInfo.InvariantCulture)).Append(" m");
                if (it.Placement == PlacementKind.Wall) sb.Append(", hangs on a wall");
                else if (it.Placement == PlacementKind.Rug) sb.Append(", goes under furniture");
                else if (it.Placement == PlacementKind.Surface) sb.Append(", stands on a table or counter");
                if (it.IsLight) sb.Append("\nLights the room at night");
                AppendUses(sb, it.Kind);
                var economy = Ctx.Economy;
                if (economy != null && !economy.CanAfford(it.Price)) sb.Append("\nYou cannot afford it.");
            }
            else
            {
                var f = cat.FindFinish(tile.FinishId);
                if (f == null) return null;
                sb.Append(f.DisplayName).Append('\n').Append(GameConstants.FormatMoney(f.Price)).Append(" per m², décor ").Append(f.Decor);
                sb.Append(f.Kind == FinishKind.Wall ? "\nClick a room to paint all its walls." : "\nClick a room to lay this floor.");
            }
            return sb.ToString();
        }

        private static void AppendUses(StringBuilder into, SmartObjectKind kind)
        {
            if (kind == SmartObjectKind.None) { into.Append("\nDecoration"); return; }
            IInteractionLibrary lib;
            if (!Services.TryGet(out lib)) return;
            var ids = lib.DefaultsFor(kind);
            if (ids == null || ids.Count == 0) return;
            into.Append("\nUse: ");
            for (int i = 0; i < ids.Count; i++)
            {
                var def = lib.Get(ids[i]);
                if (i > 0) into.Append(", ");
                into.Append(def != null ? def.Label : ids[i]);
            }
        }

        private void RefreshSelection()
        {
            var b = Ctx.Build;
            string activeItem = b != null ? b.ActiveItemId : null;
            string activeFinish = b != null ? b.ActiveFinishId : null;
            BuildTool tool = b != null ? b.Tool : BuildTool.Select;
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i];
                if (!t.Button.gameObject.activeSelf) continue;
                bool selected = (t.ItemId != null && t.ItemId == activeItem && tool == BuildTool.Place)
                    || (t.FinishId != null && t.FinishId == activeFinish && (tool == BuildTool.PaintWall || tool == BuildTool.PaintFloor));
                ((Image)t.Button.targetGraphic).color = selected ? UiTheme.RowSelected : UiTheme.PanelInner;
            }
            for (int i = 0; i < toolButtons.Length; i++)
                ((Image)toolButtons[i].targetGraphic).color = tool == ToolOrder[i] ? UiTheme.Accent : UiTheme.Button;
            RefreshInfo(b, tool, activeItem, activeFinish);
        }

        private void RefreshInfo(IBuildService b, BuildTool tool, string activeItem, string activeFinish)
        {
            string key = tool + "|" + activeItem + "|" + activeFinish;
            if (key == shownActive) return;
            shownActive = key;
            var cat = Ctx.Catalogue;
            switch (tool)
            {
                case BuildTool.Place:
                    var it = cat != null && activeItem != null ? cat.Find(activeItem) : null;
                    selectedName.SetText(it != null ? it.DisplayName : "Place");
                    selectedDetail.SetText(it != null
                        ? GameConstants.FormatMoney(it.Price) + " · décor " + it.Decor.ToString(CultureInfo.InvariantCulture)
                          + "\nClick to place, R rotates, Shift places more, right click cancels."
                        : string.Empty);
                    break;
                case BuildTool.PaintWall:
                case BuildTool.PaintFloor:
                    var f = cat != null && activeFinish != null ? cat.FindFinish(activeFinish) : null;
                    selectedName.SetText(f != null ? f.DisplayName : tool == BuildTool.PaintWall ? "Paint walls" : "Lay floor");
                    selectedDetail.SetText(f != null
                        ? GameConstants.FormatMoney(f.Price) + " per m²\nClick a room to " + (tool == BuildTool.PaintWall ? "paint its walls." : "lay the floor.")
                        : string.Empty);
                    break;
                case BuildTool.Sell:
                    selectedName.SetText("Sell");
                    selectedDetail.SetText("Click an item to sell it for " + Mathf.RoundToInt(GameConstants.SellRefund * 100f).ToString(CultureInfo.InvariantCulture) + " % of its price.");
                    break;
                case BuildTool.Eyedropper:
                    selectedName.SetText("Eyedropper");
                    selectedDetail.SetText("Click an item to buy another one like it.");
                    break;
                default:
                    selectedName.SetText("Move");
                    selectedDetail.SetText("Click an item to pick it up, click again to put it down. R rotates. Pick something from the catalogue to buy it.");
                    break;
            }
        }

        private void Update()
        {
            if (!root.gameObject.activeSelf) return;
            FitGridToColumns();
            hintTimer -= Time.unscaledDeltaTime;
            if (hintTimer > 0f) return;
            hintTimer = HintSeconds;

            var economy = Ctx.Economy;
            int money = economy != null ? economy.Money : 0;
            if (money != shownMoney)
            {
                shownMoney = money;
                budgetLabel.SetText(economy != null ? GameConstants.FormatMoney(money) : "--");
                RefreshAffordability(money, economy != null);
            }

            var b = Ctx.Build;
            if (b == null) return;
            var extras = Ctx.BuildExtras;
            BuildTool tool = b.Tool;
            PlacementIssue issue = extras != null ? extras.CurrentIssue : PlacementIssue.None;
            if (issue != shownIssue || tool != shownTool)
            {
                shownIssue = issue;
                shownTool = tool;
                if (issue != PlacementIssue.None)
                {
                    hintLabel.SetText("Can't place here: " + UiText.Issue(issue));
                    hintLabel.SetColor(UiTheme.Bad);
                }
                else
                {
                    hintLabel.SetText(tool == BuildTool.Place ? "Looks good: click to place." : string.Empty);
                    hintLabel.SetColor(UiTheme.Good);
                }
                RefreshSelection();
            }

            int room = extras != null ? extras.HoverRoomId : -1;
            if (room != shownRoom)
            {
                shownRoom = room;
                RefreshRoom(b, room);
            }
        }

        private void RefreshAffordability(int money, bool known)
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                var t = tiles[i];
                if (!t.Button.gameObject.activeSelf) continue;
                bool affordable = !known || t.FinishId != null || money >= t.Cost;
                t.Price.SetColor(affordable ? UiTheme.Warn : UiTheme.Bad);
                t.Thumb.color = affordable ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
        }

        private void RefreshRoom(IBuildService b, int roomId)
        {
            var home = Ctx.Home;
            if (home == null || roomId < 0 || roomId >= home.Rooms.Count)
            {
                roomLabel.SetText(string.Empty);
                return;
            }
            var room = home.Rooms[roomId];
            sb.Length = 0;
            sb.Append(room.Name).Append(", ").Append(room.AreaM2.ToString("0", CultureInfo.InvariantCulture)).Append(" m²");
            var decor = Ctx.Decor;
            if (decor != null) sb.Append("\nDécor score ").Append(decor.GetScore(roomId).ToString("+0.0;-0.0;0", CultureInfo.InvariantCulture));
            string finish = b.ActiveFinishId;
            if ((b.Tool == BuildTool.PaintWall || b.Tool == BuildTool.PaintFloor) && finish != null)
            {
                int cost = Ctx.BuildExtras != null ? Ctx.BuildExtras.PaintCost(roomId, finish) : -1;
                if (cost < 0 && b.Tool == BuildTool.PaintFloor && Ctx.Catalogue != null)
                {
                    var f = Ctx.Catalogue.FindFinish(finish);
                    if (f != null) cost = Mathf.RoundToInt(f.Price * room.AreaM2 / 100f) * 100;
                }
                if (cost >= 0)
                {
                    var economy = Ctx.Economy;
                    sb.Append("\nThis room: ").Append(GameConstants.FormatMoney(cost));
                    if (economy != null && !economy.CanAfford(cost)) sb.Append(" (cannot afford)");
                }
            }
            roomLabel.SetText(sb.ToString());
        }
    }
}
