using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Notification feed under the top bar on the right (spec 5.6). Shows every <see cref="NotificationPosted"/> (income,
    /// friendships, failed orders, purchases…) for a few seconds with a coloured strip and icon, newest on top, at most
    /// five; plays <see cref="UiSound.Notify"/> (or <see cref="UiSound.Coin"/> for money). Clicking an entry selects the
    /// resident it is about and dismisses it. M8 itself posts "need critical" warnings for household members and save
    /// results (<see cref="GameSaved"/>).
    /// </summary>
    public sealed class NotificationFeed : UiPanel
    {
        private const int MaxVisible = 5;
        private const float LifeSeconds = 6.5f;
        private const float WarningLifeSeconds = 9f;
        private const float FadeSeconds = 0.6f;
        private const float CheckNeedsSeconds = 1f;
        private const float RearmMargin = 10f;

        private sealed class Item
        {
            public GameObject Go;
            public CanvasGroup Group;
            public Image Strip;
            public Image Icon;
            public UiLabel Text;
            public float Life;
            public int ResidentId;
            public string Message;
        }

        private readonly List<Item> pool = new List<Item>();
        private readonly List<Item> active = new List<Item>();
        private readonly Dictionary<int, int> criticalFlags = new Dictionary<int, int>();
        private RectTransform list;
        private float needTimer;

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            list = UiKit.Rect("NotificationFeed", canvas);
            UiKit.Place(list, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-UiTheme.Margin, -(UiTheme.Margin + UiTheme.TopBarHeight + 10f)), new Vector2(UiTheme.FeedWidth, 0f));
            var col = UiKit.Column(list, 6f, TextAnchor.UpperRight);
            col.childForceExpandWidth = true;
            var fitter = list.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            for (int i = 0; i < MaxVisible; i++) pool.Add(CreateItem(i));
        }

        private Item CreateItem(int index)
        {
            var item = new Item();
            var b = Kit.Button(list, "Notification" + index, UiSprites.Panel, UiTheme.Panel, null, false);
            b.onClick.AddListener(() => OnItemClicked(item));
            UiKit.Size(b, -1f, 62f, 1f);
            item.Go = b.gameObject;
            item.Group = b.gameObject.AddComponent<CanvasGroup>();
            item.Strip = Kit.Image(b.transform, "Strip", null, UiTheme.Accent);
            UiKit.At(item.Strip, 0f, 0f, 6f, 62f);
            item.Icon = Kit.Icon(b.transform, "Icon", null, UiTheme.Icon, 32f);
            UiKit.At(item.Icon, 16f, 15f, 32f, 32f);
            item.Text = Kit.Label(b.transform, "Text", string.Empty, UiTheme.SmallSize + 1f, UiTheme.Text, UiAlign.Left, true);
            UiKit.Fill((RectTransform)item.Text.transform, 58f, 4f, 10f, 4f);
            item.Go.SetActive(false);
            return item;
        }

        private void Start()
        {
            On<NotificationPosted>(OnNotification);
            On<GameSaved>(OnSaved);
            On<ResidentsReset>(OnReset);
        }

        private void OnReset(ResidentsReset e) { criticalFlags.Clear(); }

        private void OnSaved(GameSaved e)
        {
            if (!e.Success) Ctx.Notify("Saving failed. See the log for details.", NotificationKind.Warning, IconKeys.Fallback);
            else if (e.Slot == GameConstants.AutoSaveSlot) Ctx.Notify("Autosaved.", NotificationKind.Info);
            else Ctx.Notify("Game saved.", NotificationKind.Good);
        }

        private void OnNotification(NotificationPosted e)
        {
            if (string.IsNullOrEmpty(e.Text)) return;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].Message == e.Text)
                {
                    active[i].Life = LifeFor(e.Kind);
                    active[i].Group.alpha = 1f;
                    return;
                }
            }

            Item item;
            if (pool.Count > 0) { item = pool[pool.Count - 1]; pool.RemoveAt(pool.Count - 1); }
            else { item = active[active.Count - 1]; active.RemoveAt(active.Count - 1); }

            item.Message = e.Text;
            item.ResidentId = e.ResidentId;
            item.Life = LifeFor(e.Kind);
            item.Text.SetText(e.Text);
            item.Strip.color = UiTheme.ForNotification(e.Kind);
            Sprite icon = Ctx.Icon(string.IsNullOrEmpty(e.IconKey) ? null : e.IconKey);
            if (icon == null) icon = Kit.Sprite(e.Kind == NotificationKind.Warning ? UiSprites.IconWarning : UiSprites.IconInfo);
            UiKit.SetIcon(item.Icon, icon);
            item.Icon.color = e.Kind == NotificationKind.Warning ? UiTheme.Bad : UiTheme.Icon;
            item.Group.alpha = 1f;
            item.Go.SetActive(true);
            item.Go.transform.SetAsFirstSibling();
            active.Insert(0, item);
            Ctx.Play(e.Kind == NotificationKind.Money ? UiSound.Coin : UiSound.Notify);
        }

        private static float LifeFor(NotificationKind kind)
        {
            return kind == NotificationKind.Warning ? WarningLifeSeconds : LifeSeconds;
        }

        private void OnItemClicked(Item item)
        {
            if (item.ResidentId != 0) Ctx.SelectAndFocus(item.ResidentId);
            Ctx.Play(UiSound.Click);
            Remove(item);
        }

        private void Remove(Item item)
        {
            if (!active.Remove(item)) return;
            item.Go.SetActive(false);
            item.Message = null;
            pool.Add(item);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var item = active[i];
                item.Life -= dt;
                if (item.Life <= 0f) { Remove(item); continue; }
                float a = item.Life < FadeSeconds ? item.Life / FadeSeconds : 1f;
                if (!Mathf.Approximately(item.Group.alpha, a)) item.Group.alpha = a;
            }

            needTimer -= dt;
            if (needTimer > 0f) return;
            needTimer = CheckNeedsSeconds;
            CheckCriticalNeeds();
        }

        private void CheckCriticalNeeds()
        {
            var reg = Ctx.Residents;
            var flow = Ctx.Flow;
            if (reg == null || (flow != null && flow.Phase != GamePhase.Playing)) return;
            var members = reg.Household;
            for (int m = 0; m < members.Count; m++)
            {
                var r = members[m];
                int flags;
                criticalFlags.TryGetValue(r.Id, out flags);
                int before = flags;
                for (int n = 0; n < GameConstants.NeedCount; n++)
                {
                    NeedType need = (NeedType)n;
                    float v = r.GetNeed(need);
                    int bit = 1 << n;
                    if ((flags & bit) == 0 && v < GameConstants.CriticalNeed && !(need == NeedType.Energy && r.IsAsleep))
                    {
                        flags |= bit;
                        Ctx.Notify(r.GivenName + " " + CriticalPhrase(need), NotificationKind.Warning, IconKeys.Need(need), r.Id);
                    }
                    else if ((flags & bit) != 0 && v > GameConstants.CriticalNeed + RearmMargin)
                    {
                        flags &= ~bit;
                    }
                }
                if (flags != before) criticalFlags[r.Id] = flags;
            }
        }

        private static string CriticalPhrase(NeedType need)
        {
            switch (need)
            {
                case NeedType.Hunger: return "is very hungry.";
                case NeedType.Energy: return "is exhausted and needs sleep.";
                case NeedType.Social: return "feels lonely; time for a chat.";
                case NeedType.Fun: return "is bored stiff.";
                case NeedType.Hygiene: return "badly needs a wash.";
                case NeedType.Comfort: return "needs to sit down.";
                default: return "is overheating; get into the shade or indoors!";
            }
        }
    }
}
