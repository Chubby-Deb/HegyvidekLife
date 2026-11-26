using System.Globalization;
using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Bottom-left resident panel (spec 5.6): name, traits, mood face with mood band and dominant feeling, the seven need
    /// bars with icons and a red→amber→green ramp, moodlets with remaining time, and the action queue (click or right-click
    /// an item to cancel it; household members only). Polls the selected resident at 4 Hz (ARCHITECTURE 8.6) and rebuilds
    /// the queue and moodlet rows on their events. Hidden in build mode.
    /// </summary>
    public sealed class ResidentPanel : UiPanel
    {
        private const float PollSeconds = 0.25f;
        private const int MoodletRows = 6;
        /// <summary>Widest the header name may get before it shrinks; the traits take the rest of the row.</summary>
        private const float NameMaxWidth = 240f;
        private const float HeaderGap = 14f;
        private const float HeaderRight = 586f;
        private const float TraitsMinSize = 11f;
        /// <summary>Time column text for an untimed moodlet (fits the 72-unit column; the tooltip has the full wording).</summary>
        public const string UntimedMoodletText = "ongoing";

        private RectTransform root;
        private GameObject content;
        private UiLabel emptyLabel;
        private Image moodDisc;
        private Image moodFace;
        private Image feelingIcon;
        private UiLabel nameLabel;
        private UiLabel moodLabel;
        private UiLabel traitsLabel;
        private UiLabel roleLabel;

        private readonly Image[] needIcons = new Image[GameConstants.NeedCount];
        private readonly UiBar[] needBars = new UiBar[GameConstants.NeedCount];
        private readonly int[] shownNeeds = new int[GameConstants.NeedCount];

        private readonly GameObject[] moodletRows = new GameObject[MoodletRows];
        private readonly Image[] moodletIcons = new Image[MoodletRows];
        private readonly UiLabel[] moodletNames = new UiLabel[MoodletRows];
        private readonly UiLabel[] moodletValues = new UiLabel[MoodletRows];
        private readonly UiLabel[] moodletTimes = new UiLabel[MoodletRows];
        private readonly int[] shownMoodletMinutes = new int[MoodletRows];
        private UiLabel noMoodlets;

        private readonly Button[] queueButtons = new Button[GameConstants.QueueMax];
        private readonly int[] queueIds = new int[GameConstants.QueueMax];
        private readonly string[] queueTips = new string[GameConstants.QueueMax];
        private UiLabel currentLabel;
        private UiBar currentBar;
        // Sentinel distinct from every value RefreshProgress computes (-3 asleep, -2 idle, -1 moving, 0..100 progress).
        private const int ProgressUnset = int.MinValue;
        private int shownProgress = ProgressUnset;

        private int residentId;
        private float pollTimer;
        private bool queueDirty = true;
        private bool moodletsDirty = true;
        private MoodState shownMood = (MoodState)(-1);
        private Feeling shownFeeling = (Feeling)(-1);

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var bg = Kit.Image(canvas, "ResidentPanel", UiSprites.Panel, UiTheme.Panel, true);
            root = UiKit.Place((RectTransform)bg.transform, Vector2.zero, Vector2.zero, Vector2.zero,
                new Vector2(UiTheme.Margin, UiTheme.Margin), new Vector2(UiTheme.ResidentPanelWidth, UiTheme.ResidentPanelHeight));

            emptyLabel = Kit.Label(root, "Empty", "Click a resident to see their needs and mood.\nTab cycles through your household.",
                UiTheme.BodySize, UiTheme.TextDim, UiAlign.Center, true);
            UiKit.Fill((RectTransform)emptyLabel.transform, 24f);

            var c = UiKit.Rect("Content", root);
            UiKit.Fill(c, 0f);
            content = c.gameObject;

            // header
            moodDisc = Kit.Image(c, "MoodDisc", UiSprites.RoundGrey, MoodPalette.For(MoodState.Fine), true);
            UiKit.At(moodDisc, 14f, 12f, 54f, 54f);
            Kit.Tip(moodDisc, MoodTip);
            moodFace = Kit.Icon(moodDisc.transform, "Face", null, UiTheme.TextDark, 36f);
            UiKit.Place((RectTransform)moodFace.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f));

            nameLabel = Kit.Label(c, "Name", string.Empty, UiTheme.HeaderSize, UiTheme.Text);
            nameLabel.SetBold(true);
            nameLabel.SetAutoSize(UiTheme.SmallSize + 1f, UiTheme.HeaderSize);
            UiKit.At(nameLabel, 80f, 8f, NameMaxWidth, 34f);
            feelingIcon = Kit.Icon(c, "FeelingIcon", null, UiTheme.Icon, 22f);
            UiKit.At(feelingIcon, 80f, 44f, 22f, 22f);
            moodLabel = Kit.Label(c, "Mood", string.Empty, UiTheme.SmallSize + 1f, UiTheme.Text);
            UiKit.At(moodLabel, 108f, 42f, 290f, 26f);
            Kit.Tip(moodLabel, MoodTip);

            traitsLabel = Kit.Label(c, "Traits", string.Empty, UiTheme.SmallSize, UiTheme.TextDim, UiAlign.Right);
            traitsLabel.SetAutoSize(TraitsMinSize, UiTheme.SmallSize);
            UiKit.At(traitsLabel, 80f + NameMaxWidth + HeaderGap, 12f, HeaderRight - 80f - NameMaxWidth - HeaderGap, 26f);
            Kit.Tip(traitsLabel, "Traits change how fast needs drop and which conversation topics they enjoy.");
            roleLabel = Kit.Label(c, "Role", string.Empty, UiTheme.SmallSize, UiTheme.Accent, UiAlign.Right);
            UiKit.At(roleLabel, 380f, 42f, 206f, 26f);

            var div = Kit.Image(c, "Divider", UiSprites.Divider, new Color(1f, 1f, 1f, 0.18f));
            UiKit.At(div, 14f, 76f, UiTheme.ResidentPanelWidth - 28f, 2f);

            // needs
            for (int i = 0; i < GameConstants.NeedCount; i++)
            {
                NeedType need = (NeedType)i;
                float y = 88f + i * 30f;
                var rowHit = Kit.Image(c, "Need" + need, null, new Color(0f, 0f, 0f, 0f), true);
                UiKit.At(rowHit, 10f, y - 2f, 306f, 28f);
                Kit.Tip(rowHit, () => NeedTip(need));
                needIcons[i] = Kit.Icon(rowHit.transform, "Icon", null, UiTheme.Icon, 24f);
                UiKit.At(needIcons[i], 4f, 2f, 24f, 24f);
                var label = Kit.Label(rowHit.transform, "Name", UiText.Need(need), UiTheme.SmallSize, UiTheme.Text);
                UiKit.At(label, 34f, 0f, 112f, 28f);
                needBars[i] = Kit.Bar(rowHit.transform, "Bar", false);
                UiKit.At(needBars[i], 150f, 7f, 152f, 14f);
                shownNeeds[i] = -1;
            }

            // moodlets
            var title = Kit.Label(c, "MoodletsTitle", "Moodlets", UiTheme.SmallSize, UiTheme.TextDim);
            UiKit.At(title, 330f, 84f, 256f, 22f);
            noMoodlets = Kit.Label(c, "NoMoodlets", "Nothing special right now.", UiTheme.SmallSize, UiTheme.TextDim);
            UiKit.At(noMoodlets, 330f, 110f, 256f, 24f);
            for (int i = 0; i < MoodletRows; i++)
            {
                var row = Kit.Image(c, "Moodlet" + i, null, new Color(1f, 1f, 1f, 0.04f), true);
                UiKit.At(row, 326f, 108f + i * 31f, 262f, 28f);
                int index = i;
                Kit.Tip(row, () => MoodletTip(index));
                moodletIcons[i] = Kit.Icon(row.transform, "Icon", null, UiTheme.Icon, 22f);
                UiKit.At(moodletIcons[i], 4f, 3f, 22f, 22f);
                moodletNames[i] = Kit.Label(row.transform, "Name", string.Empty, UiTheme.SmallSize, UiTheme.Text);
                UiKit.At(moodletNames[i], 30f, 0f, 112f, 28f);
                // value right-aligned against x 178, time left-aligned from x 186: there is always an 8-unit gap, so
                // "+10" and "3h 36m" can never run together into "+103h 36m"
                moodletValues[i] = Kit.Label(row.transform, "Value", string.Empty, UiTheme.SmallSize, UiTheme.Good, UiAlign.Right);
                UiKit.At(moodletValues[i], 144f, 0f, 34f, 28f);
                moodletTimes[i] = Kit.Label(row.transform, "Time", string.Empty, UiTheme.SmallSize - 1f, UiTheme.TextDim, UiAlign.Left);
                UiKit.At(moodletTimes[i], 186f, 0f, 72f, 28f);
                moodletRows[i] = row.gameObject;
                row.gameObject.SetActive(false);
            }

            // queue
            var qTitle = Kit.Label(c, "QueueTitle", "Actions (click to cancel)", UiTheme.SmallSize, UiTheme.TextDim);
            UiKit.At(qTitle, 14f, 300f, 360f, 22f);
            for (int i = 0; i < GameConstants.QueueMax; i++)
            {
                int index = i;
                var b = Kit.IconButton(c, "Queue" + i, UiSprites.Tile, UiTheme.PanelInner, null, UiTheme.Icon, 9f, () => CancelSlot(index), false);
                UiKit.At(b, 14f + i * 58f, 326f, 52f, 52f);
                var rc = b.gameObject.AddComponent<UiRightClick>();
                rc.Clicked = () => CancelSlot(index);
                Kit.Tip(b, () => queueTips[index]);
                queueButtons[i] = b;
                b.gameObject.SetActive(false);
            }
            currentLabel = Kit.Label(c, "Current", string.Empty, UiTheme.SmallSize, UiTheme.Text);
            UiKit.At(currentLabel, 370f, 328f, 216f, 24f);
            currentBar = Kit.Bar(c, "Progress", false);
            UiKit.At(currentBar, 370f, 358f, 214f, 12f);

            content.SetActive(false);
        }

        private void Start()
        {
            On<SelectionChanged>(OnSelection);
            On<QueueChanged>(OnQueue);
            On<ActionStarted>(OnActionStarted);
            On<ActionEnded>(OnActionEnded);
            On<MoodletAdded>(OnMoodletAdded);
            On<MoodletRemoved>(OnMoodletRemoved);
            On<MoodChanged>(OnMood);
            On<ResidentsReset>(OnReset);
            On<BuildModeChanged>(OnBuildMode);
            On<ResidentAwayChanged>(OnAway);
            var sel = Ctx.Selection;
            Bind(sel != null ? sel.SelectedId : 0);
            root.gameObject.SetActive(!Ctx.IsBuildMode);
        }

        private void OnBuildMode(BuildModeChanged e) { root.gameObject.SetActive(!e.Active); }
        private void OnSelection(SelectionChanged e) { Bind(e.ResidentId); }
        private void OnReset(ResidentsReset e) { Bind(0); }
        private void OnQueue(QueueChanged e) { if (e.ResidentId == residentId) queueDirty = true; }
        private void OnActionStarted(ActionStarted e) { if (e.ResidentId == residentId) queueDirty = true; }
        private void OnActionEnded(ActionEnded e) { if (e.ResidentId == residentId) queueDirty = true; }
        private void OnMoodletAdded(MoodletAdded e) { if (e.ResidentId == residentId) moodletsDirty = true; }
        private void OnMoodletRemoved(MoodletRemoved e) { if (e.ResidentId == residentId) moodletsDirty = true; }
        private void OnMood(MoodChanged e) { if (e.ResidentId == residentId) pollTimer = 0f; }
        private void OnAway(ResidentAwayChanged e) { if (e.ResidentId == residentId && e.IsAway) Bind(0); }

        private IResident Resident
        {
            get
            {
                if (residentId == 0) return null;
                var reg = Ctx.Residents;
                return reg != null ? reg.Get(residentId) : null;
            }
        }

        private void Bind(int id)
        {
            residentId = id;
            var r = Resident;
            if (r == null) residentId = 0;
            content.SetActive(r != null);
            emptyLabel.gameObject.SetActive(r == null);
            if (r == null) return;

            nameLabel.SetText(r.FullName);
            var traits = r.Traits;
            string t = string.Empty;
            for (int i = 0; i < traits.Count; i++) t += (i > 0 ? " · " : string.Empty) + UiText.Trait(traits[i]);
            traitsLabel.SetText(t);
            // The traits take whatever the name leaves of the header row (at least 586-334 = 252 units), and shrink to
            // TraitsMinSize if still too long, so all three traits stay readable ("Heat-sensitive · Green-thumb ·
            // Easy-going" fits at that size).
            float traitsX = 80f + Mathf.Min(nameLabel.PreferredWidth, NameMaxWidth) + HeaderGap;
            UiKit.At(traitsLabel, traitsX, 12f, HeaderRight - traitsX, 26f);
            roleLabel.SetText(r.IsHousehold ? "Household" : "Neighbour (view only)");
            roleLabel.SetColor(r.IsHousehold ? UiTheme.Accent : UiTheme.TextDim);
            for (int i = 0; i < GameConstants.NeedCount; i++)
            {
                shownNeeds[i] = -1;
                UiKit.SetIcon(needIcons[i], Ctx.Icon(IconKeys.Need((NeedType)i)));
            }
            shownMood = (MoodState)(-1);
            shownFeeling = (Feeling)(-1);
            queueDirty = true;
            moodletsDirty = true;
            pollTimer = 0f;
        }

        private void Update()
        {
            if (residentId == 0) return;
            var r = Resident;
            if (r == null) { Bind(0); return; }
            if (queueDirty) { queueDirty = false; RebuildQueue(r); }
            if (moodletsDirty) { moodletsDirty = false; RebuildMoodlets(r); }

            pollTimer -= Time.unscaledDeltaTime;
            if (pollTimer > 0f) return;
            pollTimer = PollSeconds;

            for (int i = 0; i < GameConstants.NeedCount; i++)
            {
                float v = r.GetNeed((NeedType)i);
                int shown = Mathf.RoundToInt(v * 2f);
                if (shown == shownNeeds[i]) continue;
                shownNeeds[i] = shown;
                needBars[i].Set(v / 100f, UiTheme.NeedRamp(v));
                if (needIcons[i].sprite == null) UiKit.SetIcon(needIcons[i], Ctx.Icon(IconKeys.Need((NeedType)i)));
            }

            if (r.MoodState != shownMood || r.Feeling != shownFeeling)
            {
                shownMood = r.MoodState;
                shownFeeling = r.Feeling;
                Color c = MoodPalette.For(shownMood);
                moodDisc.color = c;
                UiKit.SetIcon(moodFace, Ctx.Icon(IconKeys.Mood(shownMood)));
                UiKit.SetIcon(feelingIcon, Ctx.Icon(IconKeys.ForFeeling(shownFeeling)));
                moodLabel.SetText(UiText.Mood(shownMood) + " · feeling " + UiText.Feeling(shownFeeling).ToLowerInvariant());
                moodLabel.SetColor(Color.Lerp(c, Color.white, 0.25f));
            }

            RefreshMoodletTimes(r);
            RefreshProgress(r);
        }

        private void RebuildMoodlets(IResident r)
        {
            var list = r.Moodlets;
            int n = Mathf.Min(list.Count, MoodletRows);
            noMoodlets.gameObject.SetActive(n == 0);
            for (int i = 0; i < MoodletRows; i++)
            {
                bool show = i < n;
                if (moodletRows[i].activeSelf != show) moodletRows[i].SetActive(show);
                shownMoodletMinutes[i] = int.MinValue;
                if (!show) continue;
                var m = list[i];
                UiKit.SetIcon(moodletIcons[i], Ctx.Icon(m.IconKey));
                moodletNames[i].SetText(m.Name);
                moodletValues[i].SetText(UiText.Signed(m.Value));
                moodletValues[i].SetColor(m.Value >= 0 ? UiTheme.Good : UiTheme.Bad);
            }
            RefreshMoodletTimes(r);
        }

        private void RefreshMoodletTimes(IResident r)
        {
            var list = r.Moodlets;
            int n = Mathf.Min(list.Count, MoodletRows);
            for (int i = 0; i < n; i++)
            {
                var m = list[i];
                int minutes = m.IsTimed ? Mathf.CeilToInt(m.RemainingMinutes) : -1;
                if (minutes == shownMoodletMinutes[i]) continue;
                shownMoodletMinutes[i] = minutes;
                moodletTimes[i].SetText(minutes < 0 ? UntimedMoodletText : UiText.Duration(minutes));
            }
            if (n != CountActiveRows()) moodletsDirty = true;
        }

        private int CountActiveRows()
        {
            int n = 0;
            for (int i = 0; i < MoodletRows; i++) if (moodletRows[i].activeSelf) n++;
            return Mathf.Min(n, MoodletRows);
        }

        private void RebuildQueue(IResident r)
        {
            var queue = r.Queue;
            for (int i = 0; i < queueButtons.Length; i++)
            {
                bool show = i < queue.Count;
                var b = queueButtons[i];
                if (b.gameObject.activeSelf != show) b.gameObject.SetActive(show);
                if (!show) { queueIds[i] = 0; continue; }
                var item = queue[i];
                queueIds[i] = item.Id;
                UiKit.SetIcon(UiKit.IconOf(b), Ctx.Icon(item.IconKey));
                bool current = item.State == ActionState.Moving || item.State == ActionState.Performing;
                ((Image)b.targetGraphic).color = current ? UiTheme.Accent : UiTheme.PanelInner;
                string verb = r.IsHousehold ? "\nClick to cancel." : "\nNeighbours act on their own.";
                queueTips[i] = (item.Label ?? "Action") + (current ? (item.State == ActionState.Moving ? " (on the way)" : " (now)") : " (queued)") + verb;
            }
            shownProgress = ProgressUnset;
            RefreshProgress(r);
        }

        private void RefreshProgress(IResident r)
        {
            var item = r.CurrentAction;
            int p = item == null ? (r.IsAsleep ? -3 : -2) : item.State == ActionState.Moving ? -1 : Mathf.RoundToInt(item.Progress01 * 100f);
            if (p == shownProgress) return;
            shownProgress = p;
            if (item == null)
            {
                currentLabel.SetText(r.IsAsleep ? "Asleep" : "Idle");
                currentBar.gameObject.SetActive(false);
                return;
            }
            string label = item.Label ?? "Action";
            if (p < 0)
            {
                currentLabel.SetText(label + ": on the way");
                currentBar.gameObject.SetActive(false);
            }
            else
            {
                currentLabel.SetText(item.DurationMinutes > 0f ? label + " " + p.ToString(CultureInfo.InvariantCulture) + "%" : label);
                currentBar.gameObject.SetActive(item.DurationMinutes > 0f);
                currentBar.Set(item.Progress01, UiTheme.Accent);
            }
        }

        private void CancelSlot(int index)
        {
            var r = Resident;
            var sel = Ctx.Selection;
            if (r == null || index < 0 || index >= queueIds.Length || queueIds[index] == 0) return;
            if (!r.IsHousehold || sel == null || !sel.CanControlSelected || sel.SelectedId != r.Id)
            {
                Ctx.Play(UiSound.Error);
                return;
            }
            if (r.CancelAction(queueIds[index])) Ctx.Play(UiSound.Close);
            else Ctx.Play(UiSound.Error);
            queueDirty = true;
        }

        private string NeedTip(NeedType need)
        {
            var r = Resident;
            if (r == null) return null;
            int v = Mathf.RoundToInt(r.GetNeed(need));
            string hint;
            switch (need)
            {
                case NeedType.Hunger: hint = "Eat: fridge, cooker, café."; break;
                case NeedType.Energy: hint = "Sleep or nap in a bed or on the sofa."; break;
                case NeedType.Social: hint = "Chat with someone."; break;
                case NeedType.Fun: hint = "TV, books, computer, jokes, ice cream."; break;
                case NeedType.Hygiene: hint = "Shower, bath, washbasin, toilet."; break;
                case NeedType.Comfort: hint = "Sit or lie down."; break;
                default: hint = "Get out of the sun: tree shade, tram shelters, home; cold drinks and ice cream help."; break;
            }
            return UiText.Need(need) + ": " + v.ToString(CultureInfo.InvariantCulture) + " / 100\n" + hint;
        }

        private string MoodletTip(int index)
        {
            var r = Resident;
            if (r == null || index >= r.Moodlets.Count) return null;
            var m = r.Moodlets[index];
            return m.Name + " (" + UiText.Signed(m.Value) + " mood)" + (m.IsTimed ? "\n" + UiText.Duration(m.RemainingMinutes) + " left" : "\nLasts while the cause lasts");
        }

        private string MoodTip()
        {
            var r = Resident;
            if (r == null) return null;
            return "Mood " + Mathf.RoundToInt(r.Mood).ToString(CultureInfo.InvariantCulture) + " (" + UiText.Mood(r.MoodState)
                + "): weighted needs plus moodlets.";
        }
    }
}
