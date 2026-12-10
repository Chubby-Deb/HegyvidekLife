using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>
    /// Root of the simulation (spec 5.1–5.5, 5.7): owns the clock, weather, economy, residents, smart objects,
    /// relationships, conversations, interactions, menu, décor and autonomy, and advances them in <see cref="Tick"/> in the
    /// order fixed by docs/ARCHITECTURE.md section 6. Plain C#; deterministic for a seed and the same calls; never reads
    /// Unity time, input or physics. Created by M9's GameBootstrap with the shared event hub.
    /// </summary>
    public sealed class Simulation : ISimulation
    {
        /// <summary>Largest step inside a tick, in game minutes (keeps hour events, gains and timers exact).</summary>
        public const float MaxStepMinutes = 1f;
        /// <summary>Largest tick accepted in one call (one game day); longer ticks are clamped with a warning.</summary>
        public const float MaxTickMinutes = 1440f;

        private const string ExtraPrefix = "hlcore1";

        private readonly IEventHub hub;
        private readonly GameClock clock;
        private readonly Weather weather;
        private readonly Economy economy;
        private readonly InteractionLibrary library;
        private readonly SmartObjectRegistry smartObjects;
        private readonly RelationshipService relationships;
        private readonly ConversationEngine conversations;
        private readonly ResidentRegistry residents;
        private readonly InteractionMenu menu;
        private readonly DecorService decor;
        private readonly Autonomy autonomy;
        private readonly SimRandom rng;
        private int seed;
        private int nextActionId = 1;
        private bool householdAutonomy = true;
        private bool warnedLongTick;

        /// <summary>Creates an empty simulation (no residents until <see cref="NewGame"/> or <see cref="Restore"/>) publishing on <paramref name="hub"/>.</summary>
        public Simulation(IEventHub hub)
        {
            if (hub == null)
            {
                HLLog.Warn("Simulation created without an event hub; using a private one (nobody will hear its events)");
                hub = new EventHub();
            }
            this.hub = hub;
            rng = new SimRandom(12345);
            seed = 12345;
            clock = new GameClock(hub);
            weather = new Weather(clock);
            economy = new Economy(hub);
            library = new InteractionLibrary();
            smartObjects = new SmartObjectRegistry(hub, library);
            relationships = new RelationshipService(hub);
            residents = new ResidentRegistry();
            conversations = new ConversationEngine(this);
            menu = new InteractionMenu(this);
            decor = new DecorService(hub);
            autonomy = new Autonomy(this);

            clock.HourBegan = OnHourBegan;
            relationships.LevelChanged = OnLevelChanged;
            smartObjects.Removing = OnSmartObjectRemoving;
        }

        // ------------------------------------------------------------------ ISimulation

        /// <inheritdoc/>
        public IClock Clock { get { return clock; } }
        /// <inheritdoc/>
        public IWeatherService Weather { get { return weather; } }
        /// <inheritdoc/>
        public IEconomy Economy { get { return economy; } }
        /// <inheritdoc/>
        public IResidentRegistry Residents { get { return residents; } }
        /// <inheritdoc/>
        public ISmartObjectRegistry SmartObjects { get { return smartObjects; } }
        /// <inheritdoc/>
        public IRelationshipService Relationships { get { return relationships; } }
        /// <inheritdoc/>
        public IConversationService Conversations { get { return conversations; } }
        /// <inheritdoc/>
        public IInteractionLibrary Interactions { get { return library; } }
        /// <inheritdoc/>
        public IInteractionMenu Menu { get { return menu; } }
        /// <inheritdoc/>
        public IDecorService Decor { get { return decor; } }
        /// <inheritdoc/>
        public bool HouseholdAutonomy { get { return householdAutonomy; } set { householdAutonomy = value; } }
        /// <inheritdoc/>
        public int Seed { get { return seed; } }

        // ------------------------------------------------------------------ internal access for HL.Core classes

        internal IEventHub Hub { get { return hub; } }
        internal GameClock ClockImpl { get { return clock; } }
        internal Weather WeatherImpl { get { return weather; } }
        internal Economy EconomyImpl { get { return economy; } }
        internal InteractionLibrary Library { get { return library; } }
        internal SmartObjectRegistry SmartObjectsImpl { get { return smartObjects; } }
        internal RelationshipService RelationshipsImpl { get { return relationships; } }
        internal ConversationEngine ConversationsImpl { get { return conversations; } }
        internal ResidentRegistry ResidentsImpl { get { return residents; } }
        internal DecorService DecorImpl { get { return decor; } }
        internal Autonomy AutonomyImpl { get { return autonomy; } }
        internal SimRandom Rng { get { return rng; } }
        internal int NextActionId() { return nextActionId++; }

        // ------------------------------------------------------------------ new game

        /// <inheritdoc/>
        public void NewGame(NewGameConfig config)
        {
            if (config == null) { HLLog.Warn("Simulation.NewGame(null): using default configuration"); config = new NewGameConfig(); }
            ShutdownRoster();
            seed = config.Seed;
            rng.Reseed(seed);
            clock.Reset();
            weather.Refresh();
            economy.ResetTo(Mathf.Max(0, config.StartMoney));
            relationships.Clear();
            BuildRoster(Mathf.Clamp(config.HouseholdCount, 0, 8), Mathf.Clamp(config.NeighbourCount, 0, 40));
            HLLog.Info("New game: seed " + seed + ", " + residents.Household.Count + " household, " + (residents.Count - residents.Household.Count) + " neighbours");
            hub.Publish(new ResidentsReset());
            economy.Announce();
        }

        private void ShutdownRoster()
        {
            conversations.EndAll();
            List<Resident> all = residents.AllList;
            for (int i = 0; i < all.Count; i++) all[i].ClearQueue();
            smartObjects.ReleaseAllSlots();
            residents.Clear();
        }

        /// <summary>The first <paramref name="count"/> appearance indices of one parity (0 = women, 1 = men), shuffled.</summary>
        private List<int> ShuffledAppearances(int count, int parity)
        {
            var list = new List<int>(count);
            for (int i = 0; i < count; i++) list.Add(2 * i + parity);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                int t = list[i]; list[i] = list[j]; list[j] = t;
            }
            return list;
        }

        private void BuildRoster(int householdCount, int neighbourCount)
        {
            int total = householdCount + neighbourCount;
            var usedNames = new HashSet<string>();
            string householdFamily = NameGenerator.Family(rng);
            // USER-008: the model's gender follows the name; even appearances are women, odd ones men (GameConstants).
            List<int> women = ShuffledAppearances(total, 0), men = ShuffledAppearances(total, 1);
            int nextWoman = 0, nextMan = 0;
            var traits = new List<Trait>(3);
            for (int i = 0; i < total; i++)
            {
                bool household = i < householdCount;
                string given, family;
                // USER-009: the household is a couple, a woman and a man
                bool female = household ? i % 2 == 0 : rng.Chance(0.5f);
                NameGenerator.Next(rng, usedNames, household ? householdFamily : null, female, out given, out family);
                int appearance = female ? women[nextWoman++] : men[nextMan++];
                var r = new Resident(this, i + 1, given, family, household, appearance);
                RandomTraits(traits);
                r.SetTraits(traits);
                r.SetPersonalTastes(seed);
                float lo = household ? 60f : 50f;
                for (int n = 0; n < GameConstants.NeedCount; n++) r.Needs[n] = rng.Range(lo, 90f);
                r.Needs[(int)NeedType.Heat] = 100f;
                r.RecomputeMood(false);
                residents.Add(r);
            }
            for (int a = 1; a <= householdCount; a++)
                for (int b = a + 1; b <= householdCount; b++)
                    relationships.Set(a, b, Balance.StartHouseholdRelationship);
            if (neighbourCount >= 2)
            {
                for (int p = 0; p < Balance.StartNeighbourPairs; p++)
                {
                    int a = householdCount + 1 + rng.Range(0, neighbourCount);
                    int b = householdCount + 1 + rng.Range(0, neighbourCount);
                    if (a == b) continue;
                    relationships.Set(a, b, Mathf.Round(rng.Range(10f, 30f)));
                }
            }
        }

        private void RandomTraits(List<Trait> into)
        {
            into.Clear();
            for (int attempt = 0; attempt < 100 && into.Count < 3; attempt++)
            {
                var t = (Trait)rng.Range(0, TraitTable.TraitCount);
                bool clash = false;
                for (int i = 0; i < into.Count; i++) if (TraitTable.Conflicts(into[i], t)) clash = true;
                if (!clash) into.Add(t);
            }
        }

        // ------------------------------------------------------------------ tick

        /// <inheritdoc/>
        public void Tick(float gameMinutes)
        {
            if (!(gameMinutes > 0f) || float.IsInfinity(gameMinutes)) return;
            if (gameMinutes > MaxTickMinutes)
            {
                if (!warnedLongTick) { HLLog.Warn("Simulation.Tick(" + gameMinutes + ") clamped to " + MaxTickMinutes + " game minutes"); warnedLongTick = true; }
                gameMinutes = MaxTickMinutes;
            }
            float remaining = gameMinutes;
            while (remaining > 1e-6f)
            {
                float step = remaining < MaxStepMinutes ? remaining : MaxStepMinutes;
                Step(step);
                remaining -= step;
            }
        }

        private void Step(float dt)
        {
            clock.Advance(dt);
            weather.Refresh();
            float temperature = weather.TemperatureC;
            bool sunUp = weather.IsSunUp;
            float hour = clock.HourOfDay;
            List<Resident> all = residents.AllList;

            for (int i = 0; i < all.Count; i++)
            {
                Resident r = all[i];
                if (r.IsAway) NeedModel.ApplyAway(r.Needs, dt);
                else NeedModel.ApplyPresent(r.Needs, r.DecayFactors, dt, r.IsAsleep, r.Posture, r.Exposure, temperature, sunUp,
                    r.IsHeatSensitive, r.IsNightOwl, hour);
                r.AgeMoodlets(dt);
                UpdateConditionalMoodlets(r, temperature, sunUp);
                r.RecomputeMood(true);
                UpdateThought(r, dt);
            }

            for (int i = 0; i < all.Count; i++) all[i].TickAction(dt);

            conversations.Tick(dt);

            // action gains and conversation turns changed needs: keep mood/feeling current for readers between ticks
            for (int i = 0; i < all.Count; i++) all[i].RecomputeMood(true);

            for (int i = 0; i < all.Count; i++) RunAutonomy(all[i], dt);
        }

        private void UpdateConditionalMoodlets(Resident r, float temperature, bool sunUp)
        {
            r.SetConditional(MoodletId.Overheated, r.GetNeed(NeedType.Heat) < Balance.OverheatedBelowHeat, MoodletCatalog.Get(MoodletId.Overheated).Value);
            r.SetConditional(MoodletId.CoolInTheShade, !r.IsAway && r.Exposure == SunExposure.Shade && sunUp && temperature > Balance.CoolShadeAboveC,
                MoodletCatalog.Get(MoodletId.CoolInTheShade).Value);
            int lovely = 0, filthy = 0;
            if (!r.IsAway && r.RoomId >= 0 && decor.HasRoom(r.RoomId))
            {
                float score = decor.GetScore(r.RoomId);
                lovely = DecorService.LovelyValue(score);
                filthy = DecorService.FilthyValue(score);
                if (r.HasTrait(Trait.Neat))
                {
                    if (lovely > 0) lovely = Mathf.Min(10, lovely + 1);
                    if (filthy < 0) filthy = Mathf.Max(-10, Mathf.RoundToInt(filthy * 1.5f));
                }
            }
            r.SetConditional(MoodletId.LovelyRoom, lovely > 0, lovely);
            r.SetConditional(MoodletId.FilthySurroundings, filthy < 0, filthy);
        }

        private void UpdateThought(Resident r, float dt)
        {
            r.ThoughtTimer += dt;
            if (r.ThoughtTimer < Balance.ThoughtIntervalMinutes) return;
            r.ThoughtTimer = Balance.ThoughtIntervalMinutes;
            if (r.IsAway || r.IsAsleep || r.ConversationId != 0) return;
            float value;
            NeedType need = NeedModel.Lowest(r.Needs, out value);
            if (value >= GameConstants.ThoughtThreshold) return;
            r.ThoughtTimer = 0f;
            hub.Publish(new ThoughtShown(r.Id, need, IconKeys.Need(need), Balance.ThoughtMinutes));
        }

        private void RunAutonomy(Resident r, float dt)
        {
            if (r.IdleTimer > 0f) r.IdleTimer -= dt;
            if (r.IsAway) return;
            if (r.IsHousehold && !householdAutonomy) return;
            r.DecisionTimer -= dt;
            if (r.DecisionTimer > 0f) return;
            r.DecisionTimer = Balance.DecisionIntervalMinutes;
            r.AsleepWhenLoaded = false;

            // a guest goes back outside after a while
            if (!r.IsHousehold && r.GuestUntil > 0 && clock.TotalMinutes >= r.GuestUntil && r.QueueCount == 0 && r.ConversationId == 0)
            {
                r.GuestUntil = 0;
                r.Enqueue(ActionRequest.GoOutside(ActionSource.System));
                return;
            }

            float lowValue;
            NeedType low = NeedModel.Lowest(r.Needs, out lowValue);
            if (lowValue < GameConstants.CriticalNeed && TryPreempt(r, low)) return;

            if (r.QueueCount > 0 || r.ConversationId != 0 || r.IsAsleep) return;
            if (clock.TotalMinutes < r.WaitUntil || r.IdleTimer > 0f) return;
            ActionRequest request;
            if (autonomy.Choose(r, -1, out request)) r.Enqueue(request);
            else r.IdleTimer = Balance.IdleMinutes;
        }

        /// <summary>Critical need: replace an autonomous or system action that does not help with the best one that does.</summary>
        private bool TryPreempt(Resident r, NeedType need)
        {
            ActionItem current = r.CurrentAction;
            if (current != null)
            {
                if (current.Request.Source == ActionSource.Player || current.Request.Source == ActionSource.Routine) return false;
                if (autonomy.Addresses(r, current, need)) return false;
            }
            IReadOnlyList<ActionItem> queue = r.Queue;
            for (int i = 0; i < queue.Count; i++)
            {
                ActionItem q = queue[i];
                if (q.State != ActionState.Queued) continue;
                if (q.Request.Source == ActionSource.Player || q.Request.Source == ActionSource.Routine) return false; // the player's or routine plan comes first
                if (autonomy.Addresses(r, q, need)) return false;
            }
            ActionRequest request;
            if (!autonomy.Choose(r, (int)need, out request)) return false;
            if (current != null) r.EndCurrent(ActionState.Cancelled, null);
            r.CancelQueuedFrom(ActionSource.Autonomy);
            r.Enqueue(request);
            return true;
        }

        // ------------------------------------------------------------------ hooks

        private void OnHourBegan(int day, int hour)
        {
            if (hour != GameConstants.DailyIncomeHour) return;
            economy.Earn(GameConstants.DailyIncome, "Daily income");
            Notify("Daily income: " + GameConstants.FormatMoney(GameConstants.DailyIncome), NotificationKind.Money, IconKeys.Money, 0);
        }

        private void OnLevelChanged(int a, int b, RelationshipLevel oldLevel, RelationshipLevel newLevel)
        {
            Resident ra = residents.Find(a), rb = residents.Find(b);
            if (ra == null || rb == null) return;
            bool household = ra.IsHousehold || rb.IsHousehold;
            int about = ra.IsHousehold ? ra.Id : rb.Id;
            if (newLevel > oldLevel)
            {
                if (newLevel >= RelationshipLevel.Friend && oldLevel < RelationshipLevel.Friend)
                {
                    ra.AddMoodlet(MoodletId.NewFriend);
                    rb.AddMoodlet(MoodletId.NewFriend);
                }
                if (household && newLevel == RelationshipLevel.Friend)
                    Notify(ra.GivenName + " and " + rb.GivenName + " are now friends.", NotificationKind.Social, IconKeys.Social(SocialKind.Chat), about);
                else if (household && newLevel == RelationshipLevel.CloseFriend)
                    Notify(ra.GivenName + " and " + rb.GivenName + " are now close friends.", NotificationKind.Social, IconKeys.Social(SocialKind.Chat), about);
            }
            else if (household && newLevel == RelationshipLevel.Disliked)
            {
                Notify(ra.GivenName + " and " + rb.GivenName + " can't stand each other.", NotificationKind.Warning, IconKeys.Social(SocialKind.Chat), about);
            }
        }

        private void OnSmartObjectRemoving(int smartObjectId)
        {
            List<Resident> all = residents.AllList;
            for (int i = 0; i < all.Count; i++) all[i].FailActionsOn(smartObjectId);
        }

        /// <summary>A resident went away: approaches towards them fail.</summary>
        internal void OnResidentAway(int residentId)
        {
            List<Resident> all = residents.AllList;
            for (int i = 0; i < all.Count; i++) if (all[i].Id != residentId) all[i].FailSocialTowards(residentId);
        }

        /// <summary>
        /// EDU-2: gives a resident a moodlet with a value and duration from data (minutes &lt;= 0 keeps the catalogue duration).
        /// Returns false for an unknown resident.
        /// </summary>
        public bool GiveMoodlet(int residentId, MoodletId id, int value, float minutes)
        {
            Resident r = residents.Find(residentId);
            if (r == null) return false;
            r.AddMoodlet(id, value);
            if (minutes > 0f)
            {
                IReadOnlyList<Moodlet> list = r.Moodlets;
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Id == id) { list[i].RemainingMinutes = minutes; list[i].TotalMinutes = minutes; }
            }
            return true;
        }

        /// <summary>EDU-2: a moodlet that lasts while a world state lasts (added when active, removed when not).</summary>
        public void SetStateMoodlet(int residentId, MoodletId id, bool active, int value)
        {
            Resident r = residents.Find(residentId);
            if (r != null) r.SetConditional(id, active, value);
        }

        /// <summary>EDU-2: makes sure a resident has a trait (replaces the last one when three are set). Returns true when added.</summary>
        public bool EnsureTrait(int residentId, Trait trait)
        {
            Resident r = residents.Find(residentId);
            if (r == null || r.HasTrait(trait)) return false;
            var list = new List<Trait>(r.Traits);
            if (list.Count >= 3) list.RemoveAt(list.Count - 1);
            list.Insert(0, trait);
            r.SetTraits(list);
            return r.HasTrait(trait);
        }

        internal void Notify(string text, NotificationKind kind, string iconKey, int residentId)
        {
            hub.Publish(new NotificationPosted(text, kind, iconKey, residentId));
        }

        internal void NotifyFailed(Resident r, ActionItem item)
        {
            // throttle: the same action failing again and again (e.g. an unreachable target) is reported once per window
            string key = item.Label + "|" + item.FailReason;
            double now = clock.TotalMinutes;
            if (key == r.LastFailNoticeKey && now - r.LastFailNoticeAt < Balance.FailNoticeThrottleMinutes) return;
            r.LastFailNoticeKey = key;
            r.LastFailNoticeAt = now;
            Notify(r.GivenName + ": \"" + item.Label + "\" failed (" + ReasonText(item.FailReason) + ").", NotificationKind.Warning, item.IconKey, r.Id);
        }

        /// <summary>English text of a fail reason.</summary>
        public static string ReasonText(string reason)
        {
            switch (reason)
            {
                case FailReasons.NoPath: return "no way to get there";
                case FailReasons.Stuck: return "got stuck";
                case FailReasons.Occupied: return "it is taken";
                case FailReasons.TargetGone: return "it is gone";
                case FailReasons.TargetBusy: return "they are busy";
                case FailReasons.NoMoney: return "not enough money";
                case FailReasons.Unavailable: return "not available";
                case FailReasons.Moved: return "it was moved";
                default: return string.IsNullOrEmpty(reason) ? "unknown reason" : reason;
            }
        }

        // ------------------------------------------------------------------ requests

        /// <summary>Validates a request for a resident and fills its queue label, icon, animation and duration.</summary>
        internal bool Describe(Resident r, ActionRequest request, out string label, out string icon, out ResidentAnim anim, out float duration)
        {
            label = null; icon = null; anim = ResidentAnim.Walk; duration = 0f;
            switch (request.Kind)
            {
                case ActionKind.GoTo:
                    if (float.IsNaN(request.Position.x) || float.IsNaN(request.Position.y) || float.IsNaN(request.Position.z)) return false;
                    label = "Go here"; icon = IconKeys.GoHere;
                    return true;
                case ActionKind.UseObject:
                {
                    SmartObject so = smartObjects.Get(request.SmartObjectId);
                    InteractionDef def = library.Get(request.InteractionId);
                    if (so == null || def == null || !so.Offers(def.Id)) return false;
                    label = def.Label; icon = def.IconKey; anim = def.Anim; duration = def.DurationMinutes;
                    return true;
                }
                case ActionKind.Social:
                {
                    Resident target = residents.Find(request.TargetResidentId);
                    if (target == null || target == r) return false;
                    label = SocialQueueLabel(request.Social, target.GivenName);
                    icon = IconKeys.Social(request.Social);
                    anim = ResidentAnim.Talk;
                    return true;
                }
                case ActionKind.GoHome:
                    label = "Go home"; icon = IconKeys.GoHome;
                    return true;
                case ActionKind.GoOutside:
                    label = "Go outside"; icon = IconKeys.GoOutside;
                    return true;
                case ActionKind.VisitHome:
                    if (r.IsHousehold) return false;
                    label = "Visit the flat"; icon = IconKeys.GoHome;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Queue label of a directed social, e.g. "Chat with Anna".</summary>
        public static string SocialQueueLabel(SocialKind kind, string name)
        {
            switch (kind)
            {
                case SocialKind.TellJoke: return "Tell " + name + " a joke";
                case SocialKind.Compliment: return "Compliment " + name;
                case SocialKind.ComplainAboutHeat: return "Complain to " + name + " about the heat";
                case SocialKind.AskAboutDay: return "Ask " + name + " about their day";
                case SocialKind.InviteIn: return "Invite " + name + " in";
                case SocialKind.SayGoodbye: return "Say goodbye to " + name;
                case SocialKind.AskSituation: return "Megkérdezem " + name + ", hogy van";
                case SocialKind.HelpNeighbour: return "Segítek: " + name;
                case SocialKind.InviteScheme: return "Meghívom a programba: " + name;
                default: return "Chat with " + name;
            }
        }

        // ------------------------------------------------------------------ save model

        /// <inheritdoc/>
        public SimSave Capture()
        {
            List<Resident> all = residents.AllList;
            var saves = new ResidentSave[all.Count];
            for (int i = 0; i < all.Count; i++) saves[i] = CaptureResident(all[i]);
            return new SimSave
            {
                Seed = seed,
                Clock = clock.Capture(),
                Money = economy.Money,
                Residents = saves,
                Relationships = relationships.Capture(),
                Extra = BuildExtra()
            };
        }

        private static ResidentSave CaptureResident(Resident r)
        {
            var traits = new Trait[r.Traits.Count];
            for (int t = 0; t < traits.Length; t++) traits[t] = r.Traits[t];
            var needs = new float[GameConstants.NeedCount];
            Array.Copy(r.Needs, needs, needs.Length);
            var moodlets = new Moodlet[r.Moodlets.Count];
            for (int m = 0; m < moodlets.Length; m++) moodlets[m] = Clone(r.Moodlets[m]);
            return new ResidentSave
            {
                Id = r.Id,
                GivenName = r.GivenName,
                FamilyName = r.FamilyName,
                IsHousehold = r.IsHousehold,
                Appearance = r.Appearance,
                Traits = traits,
                Needs = needs,
                Moodlets = moodlets,
                HasPosition = r.HasPosition,
                Position = r.Position,
                Yaw = r.Yaw,
                HomePosition = r.HomePosition,
                IsAway = r.IsAway,
                IsAsleep = r.IsAsleep || r.AsleepWhenLoaded,
                QueueSummary = r.QueueSummary()
            };
        }

        private static Moodlet Clone(Moodlet m)
        {
            return new Moodlet
            {
                Id = m.Id, Name = m.Name, Value = m.Value, RemainingMinutes = m.RemainingMinutes, TotalMinutes = m.TotalMinutes,
                Feeling = m.Feeling, IconKey = m.IconKey
            };
        }

        private string BuildExtra()
        {
            var sb = new StringBuilder(96);
            sb.Append(ExtraPrefix).Append(";rng=").Append(rng.SaveState());
            sb.Append(";act=").Append(nextActionId.ToString(CultureInfo.InvariantCulture));
            sb.Append(";guests=");
            bool first = true;
            List<Resident> all = residents.AllList;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].GuestUntil <= 0) continue;
                if (!first) sb.Append(',');
                sb.Append(all[i].Id.ToString(CultureInfo.InvariantCulture)).Append(':').Append(all[i].GuestUntil.ToString("R", CultureInfo.InvariantCulture));
                first = false;
            }
            return sb.ToString();
        }

        /// <inheritdoc/>
        public void Restore(SimSave save)
        {
            if (save == null) { HLLog.Error("Simulation.Restore(null) ignored"); return; }
            ShutdownRoster();
            seed = save.Seed;
            ClockSave clockSave = save.Clock; // a struct: a missing clock deserialises as day 0, which Restore clamps to day 1
            rng.Reseed(seed ^ (clockSave.Day * 7919));
            clock.Restore(clockSave);
            weather.Refresh();
            economy.ResetTo(save.Money);
            relationships.Clear();

            ResidentSave[] list = save.Residents ?? new ResidentSave[0];
            for (int i = 0; i < list.Length; i++)
            {
                ResidentSave rs = list[i];
                if (rs == null || rs.Id <= 0 || residents.Find(rs.Id) != null) { HLLog.Warn("Restore: skipped an invalid or duplicate resident entry"); continue; }
                var r = new Resident(this, rs.Id, rs.GivenName, rs.FamilyName, rs.IsHousehold, rs.Appearance);
                r.SetTraits(rs.Traits);
                r.SetPersonalTastes(seed);
                for (int n = 0; n < GameConstants.NeedCount; n++)
                {
                    float v = rs.Needs != null && n < rs.Needs.Length ? rs.Needs[n] : 80f;
                    r.Needs[n] = float.IsNaN(v) ? 80f : Mathf.Clamp(v, 0f, 100f);
                }
                if (rs.Moodlets != null) for (int m = 0; m < rs.Moodlets.Length; m++) r.RestoreMoodlet(rs.Moodlets[m]);
                r.RestoreSituation(rs.HasPosition, rs.Position, rs.Yaw, rs.HomePosition, rs.IsAway);
                r.AsleepWhenLoaded = rs.IsAsleep;
                r.LoadedQueueSummary = rs.QueueSummary != null ? (string[])rs.QueueSummary.Clone() : new string[0];
                if (rs.IsAsleep) r.DecisionTimer = 0f;
                r.RecomputeMood(false);
                residents.Add(r);
            }

            RelationshipSave[] rels = save.Relationships ?? new RelationshipSave[0];
            for (int i = 0; i < rels.Length; i++)
            {
                if (residents.Find(rels[i].A) == null || residents.Find(rels[i].B) == null) continue;
                if (float.IsNaN(rels[i].Value)) continue;
                relationships.Set(rels[i].A, rels[i].B, rels[i].Value);
            }

            ParseExtra(save.Extra);
            HLLog.Info("Restored game: day " + clock.Day + " " + GameConstants.FormatClock(clock.MinuteOfDay) + ", " + residents.Count + " residents");
            hub.Publish(new ResidentsReset());
            economy.Announce();
        }

        private void ParseExtra(string extra)
        {
            if (string.IsNullOrEmpty(extra) || !extra.StartsWith(ExtraPrefix, StringComparison.Ordinal)) return;
            string[] parts = extra.Split(';');
            for (int i = 1; i < parts.Length; i++)
            {
                string p = parts[i];
                int eq = p.IndexOf('=');
                if (eq <= 0) continue;
                string key = p.Substring(0, eq);
                string value = p.Substring(eq + 1);
                switch (key)
                {
                    case "rng":
                        if (!rng.LoadState(value)) HLLog.Warn("Restore: unreadable random state, continuing with a fresh one");
                        break;
                    case "act":
                        int act;
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out act) && act > nextActionId) nextActionId = act;
                        break;
                    case "guests":
                        if (value.Length == 0) break;
                        string[] guests = value.Split(',');
                        for (int g = 0; g < guests.Length; g++)
                        {
                            int colon = guests[g].IndexOf(':');
                            if (colon <= 0) continue;
                            int id;
                            double until;
                            if (!int.TryParse(guests[g].Substring(0, colon), NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) continue;
                            if (!double.TryParse(guests[g].Substring(colon + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out until)) continue;
                            Resident r = residents.Find(id);
                            if (r != null && !r.IsHousehold) r.GuestUntil = until;
                        }
                        break;
                }
            }
        }
    }
}
