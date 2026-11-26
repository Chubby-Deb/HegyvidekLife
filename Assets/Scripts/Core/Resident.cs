using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>
    /// A resident (spec 5.2): identity, traits, needs, moodlets, mood, situation reported by M3 and the action queue.
    /// Created only by <see cref="Simulation"/>; every state change runs through the simulation's step or the contract
    /// methods. Allocation-free per step.
    /// </summary>
    public sealed class Resident : IResident
    {
        private readonly Simulation sim;
        private readonly List<Trait> traits = new List<Trait>(3);
        private readonly float[] needs = new float[GameConstants.NeedCount];
        private readonly float[] decayFactors = new float[GameConstants.NeedCount];
        private readonly float[] tasteOffsets = new float[TopicLibrary.Count];
        private readonly List<Moodlet> moodlets = new List<Moodlet>(8);
        private readonly List<ActionItem> queue = new List<ActionItem>(GameConstants.QueueMax + 1);

        private float mood;
        private MoodState moodState = MoodState.Fine;
        private Feeling feeling = Feeling.Fine;
        private bool isAsleep;
        private bool isAway;
        private Vector3 position;
        private float yaw;
        private bool hasPosition;
        private SunExposure exposure = SunExposure.Indoors;
        private int roomId = -1;
        private Posture posture = Posture.Standing;
        private Vector3 homePosition;
        private bool heatSensitive, nightOwl, easyGoing, cheerful;

        // ---- simulation bookkeeping (internal)
        internal int ConversationIdValue;
        internal InteractionDef PerformingDef;
        internal bool CoffeeShared;
        internal float OrphanMinutes;
        internal float DecisionTimer;
        internal float IdleTimer;
        internal float ThoughtTimer;
        internal double WaitUntil;
        internal double GuestUntil;
        internal bool AsleepWhenLoaded;
        internal string[] LoadedQueueSummary;

        /// <summary>Short-term memory of autonomous targets this resident just failed to reach (runtime only, not saved).</summary>
        internal struct FailMemo { public int SmartObjectId; public int TargetResidentId; public double Until; }
        internal readonly List<FailMemo> RecentFails = new List<FailMemo>(Balance.FailMemoryCapacity);
        /// <summary>Throttle of the household "failed" warning (see <see cref="Simulation.NotifyFailed"/>).</summary>
        internal string LastFailNoticeKey;
        internal double LastFailNoticeAt = double.NegativeInfinity;

        /// <summary>True when the object (<paramref name="soId"/> ≠ 0) or resident (<paramref name="targetId"/> ≠ 0) is in the
        /// failure memory; expired entries are pruned.</summary>
        internal bool RecentlyFailed(int soId, int targetId, double now)
        {
            bool hit = false;
            for (int i = RecentFails.Count - 1; i >= 0; i--)
            {
                FailMemo m = RecentFails[i];
                if (now >= m.Until) { RecentFails.RemoveAt(i); continue; }
                if ((soId != 0 && m.SmartObjectId == soId) || (targetId != 0 && m.TargetResidentId == targetId)) hit = true;
            }
            return hit;
        }

        /// <summary>Autonomy skips <paramref name="soId"/> for <see cref="Balance.FailMemoryMinutes"/> (the scene says it cannot be walked to).</summary>
        internal void RememberUnreachable(int soId, double now)
        {
            if (soId == 0) return;
            if (RecentFails.Count >= Balance.FailMemoryCapacity) RecentFails.RemoveAt(0);
            RecentFails.Add(new FailMemo { SmartObjectId = soId, Until = now + Balance.FailMemoryMinutes });
        }

        private void RememberFailure(ActionItem item, string reason)
        {
            if (item.Request.Source != ActionSource.Autonomy) return;
            if (reason != FailReasons.NoPath && reason != FailReasons.Stuck && reason != FailReasons.Occupied && reason != FailReasons.TargetBusy) return;
            FailMemo memo = new FailMemo { Until = sim.ClockImpl.TotalMinutes + Balance.FailMemoryMinutes };
            if (item.Request.Kind == ActionKind.UseObject && item.Request.SmartObjectId != 0) memo.SmartObjectId = item.Request.SmartObjectId;
            else if (item.Request.Kind == ActionKind.Social && item.Request.TargetResidentId != 0) memo.TargetResidentId = item.Request.TargetResidentId;
            else return;
            if (RecentFails.Count >= Balance.FailMemoryCapacity) RecentFails.RemoveAt(0);
            RecentFails.Add(memo);
            if (IdleTimer < Balance.FailRetryIdleMinutes) IdleTimer = Balance.FailRetryIdleMinutes;
        }

        internal Resident(Simulation sim, int id, string givenName, string familyName, bool isHousehold, int appearance)
        {
            this.sim = sim;
            Id = id;
            GivenName = givenName ?? "";
            FamilyName = familyName ?? "";
            FullName = string.IsNullOrEmpty(FamilyName) ? GivenName : FamilyName + " " + GivenName;
            IsHousehold = isHousehold;
            Appearance = appearance < 0 ? 0 : appearance;
            for (int i = 0; i < needs.Length; i++) needs[i] = 80f;
            needs[(int)NeedType.Heat] = 100f;
            ThoughtTimer = (id * 7) % (int)Balance.ThoughtIntervalMinutes;
            DecisionTimer = (id % 5) * 0.2f;
        }

        // ------------------------------------------------------------------ identity

        /// <inheritdoc/>
        public int Id { get; private set; }
        /// <inheritdoc/>
        public string GivenName { get; private set; }
        /// <summary>Family name.</summary>
        public string FamilyName { get; private set; }
        /// <inheritdoc/>
        public string FullName { get; private set; }
        /// <inheritdoc/>
        public bool IsHousehold { get; private set; }
        /// <inheritdoc/>
        public int Appearance { get; private set; }
        /// <inheritdoc/>
        public IReadOnlyList<Trait> Traits { get { return traits; } }
        /// <inheritdoc/>
        public bool HasTrait(Trait trait) { return traits.Contains(trait); }

        /// <summary>Sets the traits (deduplicated, at most three, conflicting ones dropped) and precomputes their effects.</summary>
        internal void SetTraits(IList<Trait> list)
        {
            traits.Clear();
            if (list != null)
            {
                for (int i = 0; i < list.Count && traits.Count < 3; i++)
                {
                    Trait t = list[i];
                    if ((int)t < 0 || (int)t >= TraitTable.TraitCount) continue;
                    bool clash = false;
                    for (int j = 0; j < traits.Count; j++) if (TraitTable.Conflicts(traits[j], t)) clash = true;
                    if (!clash) traits.Add(t);
                }
            }
            for (int n = 0; n < GameConstants.NeedCount; n++) decayFactors[n] = TraitTable.DecayFactor(traits, (NeedType)n);
            heatSensitive = traits.Contains(Trait.HeatSensitive);
            nightOwl = traits.Contains(Trait.NightOwl);
            easyGoing = traits.Contains(Trait.EasyGoing);
            cheerful = traits.Contains(Trait.Cheerful);
        }

        /// <summary>Personal taste offsets per topic, derived from the seed and the id (so they survive save/load without being stored).</summary>
        internal void SetPersonalTastes(int seed)
        {
            for (int t = 0; t < tasteOffsets.Length; t++) tasteOffsets[t] = SimRandom.HashSigned(seed, Id, 100 + t) * 0.3f;
        }

        /// <summary>Taste for a topic: traits + personal offset, −1.5…1.5.</summary>
        internal float TasteFor(TopicId topic)
        {
            return Mathf.Clamp(TraitTable.TopicTaste(traits, topic) + tasteOffsets[(int)topic], -1.5f, 1.5f);
        }

        // ------------------------------------------------------------------ state

        /// <inheritdoc/>
        public float GetNeed(NeedType need)
        {
            int i = (int)need;
            return i >= 0 && i < needs.Length ? needs[i] : 0f;
        }

        /// <inheritdoc/>
        public void SetNeed(NeedType need, float value)
        {
            int i = (int)need;
            if (i < 0 || i >= needs.Length) return;
            if (float.IsNaN(value)) return;
            needs[i] = Mathf.Clamp(value, 0f, 100f);
            RecomputeMood(true);
        }

        internal float[] Needs { get { return needs; } }
        internal float[] DecayFactors { get { return decayFactors; } }
        internal bool IsHeatSensitive { get { return heatSensitive; } }
        internal bool IsNightOwl { get { return nightOwl; } }

        /// <inheritdoc/>
        public float Mood { get { return mood; } }
        /// <inheritdoc/>
        public MoodState MoodState { get { return moodState; } }
        /// <inheritdoc/>
        public Feeling Feeling { get { return feeling; } }
        /// <inheritdoc/>
        public IReadOnlyList<Moodlet> Moodlets { get { return moodlets; } }
        internal List<Moodlet> MoodletList { get { return moodlets; } }
        /// <inheritdoc/>
        public bool IsAsleep { get { return isAsleep; } }
        /// <inheritdoc/>
        public bool IsAway { get { return isAway; } }
        /// <inheritdoc/>
        public int ConversationId { get { return ConversationIdValue; } }

        // ------------------------------------------------------------------ situation

        /// <inheritdoc/>
        public bool HasPosition { get { return hasPosition; } }
        /// <inheritdoc/>
        public Vector3 Position { get { return position; } }
        /// <inheritdoc/>
        public float Yaw { get { return yaw; } }
        /// <inheritdoc/>
        public SunExposure Exposure { get { return exposure; } }
        /// <inheritdoc/>
        public int RoomId { get { return roomId; } }
        /// <inheritdoc/>
        public Posture Posture { get { return posture; } }
        /// <inheritdoc/>
        public Vector3 HomePosition { get { return homePosition; } }

        /// <inheritdoc/>
        public void SetPosition(Vector3 newPosition, float newYaw)
        {
            if (float.IsNaN(newPosition.x) || float.IsNaN(newPosition.y) || float.IsNaN(newPosition.z)) return;
            position = newPosition;
            yaw = float.IsNaN(newYaw) ? yaw : newYaw;
            hasPosition = true;
        }

        /// <inheritdoc/>
        public void SetEnvironment(SunExposure newExposure, int newRoomId)
        {
            exposure = newExposure;
            roomId = newRoomId < 0 ? -1 : newRoomId;
        }

        /// <inheritdoc/>
        public void SetPosture(Posture newPosture) { posture = newPosture; }

        /// <inheritdoc/>
        public void SetAway(bool away)
        {
            if (away == isAway) return;
            if (away)
            {
                if (ConversationIdValue != 0) sim.ConversationsImpl.Detach(this, true);
                if (CurrentAction != null) EndCurrent(ActionState.Cancelled, null);
                GuestUntil = 0;
            }
            isAway = away;
            sim.Hub.Publish(new ResidentAwayChanged(Id, away));
            if (away) sim.OnResidentAway(Id);
        }

        /// <inheritdoc/>
        public void SetHomePosition(Vector3 newHomePosition) { homePosition = newHomePosition; }

        internal void RestoreSituation(bool placed, Vector3 pos, float heading, Vector3 home, bool away)
        {
            hasPosition = placed;
            position = pos;
            yaw = heading;
            homePosition = home;
            isAway = away;
        }

        // ------------------------------------------------------------------ moodlets

        /// <summary>Adds a moodlet or refreshes it (value and timer); publishes <see cref="MoodletAdded"/> and refreshes the mood at once.</summary>
        internal void AddMoodlet(MoodletId id, int valueOverride = int.MinValue)
        {
            if (id == MoodletId.None) return;
            Moodlet existing = FindMoodlet(id);
            if (existing != null)
            {
                MoodletDef def = MoodletCatalog.Get(id);
                existing.Value = valueOverride == int.MinValue ? def.Value : valueOverride;
                existing.TotalMinutes = def.Minutes;
                existing.RemainingMinutes = def.Minutes;
                SortMoodlets();
                sim.Hub.Publish(new MoodletAdded(Id, existing));
                RecomputeMood(true);
                return;
            }
            Moodlet m = MoodletCatalog.Create(id, valueOverride);
            moodlets.Add(m);
            SortMoodlets();
            sim.Hub.Publish(new MoodletAdded(Id, m));
            RecomputeMood(true);
        }

        /// <summary>Removes a moodlet if present; publishes <see cref="MoodletRemoved"/>.</summary>
        internal void RemoveMoodlet(MoodletId id)
        {
            for (int i = 0; i < moodlets.Count; i++)
            {
                if (moodlets[i].Id != id) continue;
                moodlets.RemoveAt(i);
                sim.Hub.Publish(new MoodletRemoved(Id, id));
                RecomputeMood(true);
                return;
            }
        }

        internal Moodlet FindMoodlet(MoodletId id)
        {
            for (int i = 0; i < moodlets.Count; i++) if (moodlets[i].Id == id) return moodlets[i];
            return null;
        }

        /// <summary>Keeps a conditional moodlet in line with its condition (adds, updates the value, or removes).</summary>
        internal void SetConditional(MoodletId id, bool active, int value)
        {
            Moodlet m = FindMoodlet(id);
            if (active)
            {
                if (m == null) AddMoodlet(id, value);
                else if (m.Value != value)
                {
                    m.Value = value;
                    SortMoodlets();
                    sim.Hub.Publish(new MoodletAdded(Id, m));
                }
            }
            else if (m != null) RemoveMoodlet(id);
        }

        /// <summary>Counts timed moodlets down and removes the expired ones.</summary>
        internal void AgeMoodlets(float minutes)
        {
            for (int i = moodlets.Count - 1; i >= 0; i--)
            {
                Moodlet m = moodlets[i];
                if (!m.IsTimed) continue;
                m.RemainingMinutes -= minutes;
                if (m.RemainingMinutes <= 0f)
                {
                    m.RemainingMinutes = 0f;
                    moodlets.RemoveAt(i);
                    sim.Hub.Publish(new MoodletRemoved(Id, m.Id));
                }
            }
        }

        /// <summary>Strongest first (|value| descending, then id) with an allocation-free insertion sort.</summary>
        private void SortMoodlets()
        {
            for (int i = 1; i < moodlets.Count; i++)
            {
                Moodlet key = moodlets[i];
                int j = i - 1;
                while (j >= 0 && Before(key, moodlets[j]))
                {
                    moodlets[j + 1] = moodlets[j];
                    j--;
                }
                moodlets[j + 1] = key;
            }
        }

        private static bool Before(Moodlet a, Moodlet b)
        {
            int av = Mathf.Abs(a.Value), bv = Mathf.Abs(b.Value);
            if (av != bv) return av > bv;
            return a.Id < b.Id;
        }

        internal void ClearMoodletsSilently() { moodlets.Clear(); }

        internal void RestoreMoodlet(Moodlet saved)
        {
            if (saved == null || saved.Id == MoodletId.None || FindMoodlet(saved.Id) != null) return;
            if ((int)saved.Id < 0 || (int)saved.Id >= MoodletCatalog.Count) return;
            MoodletDef def = MoodletCatalog.Get(saved.Id);
            var m = new Moodlet
            {
                Id = saved.Id,
                Name = string.IsNullOrEmpty(saved.Name) ? def.Name : saved.Name,
                Value = saved.Value,
                RemainingMinutes = Mathf.Max(0f, saved.RemainingMinutes),
                TotalMinutes = Mathf.Max(0f, saved.TotalMinutes),
                Feeling = saved.Feeling,
                IconKey = string.IsNullOrEmpty(saved.IconKey) ? IconKeys.Moodlet(saved.Id) : saved.IconKey
            };
            if (m.IsTimed && m.RemainingMinutes <= 0f) return;
            moodlets.Add(m);
            SortMoodlets();
        }

        // ------------------------------------------------------------------ mood

        /// <summary>Recomputes mood, band and feeling; publishes <see cref="MoodChanged"/> when the band changes and <paramref name="publish"/> is set.</summary>
        internal void RecomputeMood(bool publish)
        {
            mood = MoodModel.Mood(needs, moodlets, easyGoing, cheerful);
            MoodState old = moodState;
            moodState = GameConstants.MoodStateFor(mood);
            feeling = MoodModel.Dominant(needs, moodlets);
            if (publish && old != moodState) sim.Hub.Publish(new MoodChanged(Id, old, moodState));
        }

        // ------------------------------------------------------------------ queue

        /// <inheritdoc/>
        public IReadOnlyList<ActionItem> Queue { get { return queue; } }

        /// <inheritdoc/>
        public ActionItem CurrentAction
        {
            get
            {
                if (queue.Count == 0) return null;
                ActionItem first = queue[0];
                return first.State == ActionState.Moving || first.State == ActionState.Performing ? first : null;
            }
        }

        internal int QueueCount { get { return queue.Count; } }

        /// <inheritdoc/>
        public ActionItem Enqueue(ActionRequest request)
        {
            string label, icon;
            ResidentAnim anim;
            float duration;
            if (!sim.Describe(this, request, out label, out icon, out anim, out duration)) return null;

            if (request.Kind == ActionKind.Social && request.Social == SocialKind.SayGoodbye)
            {
                // Immediate: the resident says goodbye in the conversation they are in.
                if (ConversationIdValue == 0) return null;
                var done = NewItem(request, label, icon, anim, 0f);
                sim.ConversationsImpl.SayGoodbye(this);
                done.State = ActionState.Completed;
                sim.Hub.Publish(new ActionEnded(Id, done, ActionState.Completed, false));
                sim.Hub.Publish(new QueueChanged(Id));
                return done;
            }

            if (request.Source == ActionSource.Player)
            {
                ActionItem current = CurrentAction;
                if (current != null && current.Request.Source != ActionSource.Player) EndCurrent(ActionState.Cancelled, null);
                for (int i = queue.Count - 1; i >= 0; i--)
                {
                    if (queue[i].State == ActionState.Queued && queue[i].Request.Source == ActionSource.Autonomy) RemoveQueuedAt(i, ActionState.Cancelled, null);
                }
            }

            if (queue.Count >= GameConstants.QueueMax) return null;
            ActionItem item = NewItem(request, label, icon, anim, duration);
            queue.Add(item);
            LoadedQueueSummary = null;
            if (request.Kind == ActionKind.Social) WaitUntil = 0;
            sim.Hub.Publish(new QueueChanged(Id));
            return item;
        }

        private ActionItem NewItem(ActionRequest request, string label, string icon, ResidentAnim anim, float duration)
        {
            return new ActionItem
            {
                Id = sim.NextActionId(),
                Request = request,
                State = ActionState.Queued,
                Label = label,
                IconKey = icon,
                Anim = anim,
                DurationMinutes = duration
            };
        }

        /// <inheritdoc/>
        public bool CancelAction(int actionId)
        {
            for (int i = 0; i < queue.Count; i++)
            {
                if (queue[i].Id != actionId) continue;
                if (i == 0 && CurrentAction != null) EndCurrent(ActionState.Cancelled, null);
                else RemoveQueuedAt(i, ActionState.Cancelled, null);
                return true;
            }
            return false;
        }

        /// <inheritdoc/>
        public void ClearQueue()
        {
            if (CurrentAction != null) EndCurrent(ActionState.Cancelled, null);
            for (int i = queue.Count - 1; i >= 0; i--) RemoveQueuedAt(i, ActionState.Cancelled, null);
        }

        /// <summary>Removes queued items with the given source (autonomy re-planning).</summary>
        internal void CancelQueuedFrom(ActionSource source)
        {
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                if (queue[i].State == ActionState.Queued && queue[i].Request.Source == source) RemoveQueuedAt(i, ActionState.Cancelled, null);
            }
        }

        /// <inheritdoc/>
        public ActionItem BeginNextAction()
        {
            ActionItem current = CurrentAction;
            if (current != null) return current;
            if (queue.Count == 0 || isAway) return null;
            ActionItem next = queue[0];
            next.State = ActionState.Moving;
            next.ElapsedMinutes = 0f;
            AsleepWhenLoaded = false;
            LoadedQueueSummary = null;
            sim.Hub.Publish(new ActionStarted(Id, next));
            sim.Hub.Publish(new QueueChanged(Id));
            return next;
        }

        /// <inheritdoc/>
        public void BeginPerforming()
        {
            ActionItem item = CurrentAction;
            if (item == null) { HLLog.Warn("Resident " + Id + ": BeginPerforming without a current action"); return; }
            if (item.State == ActionState.Performing) return;
            switch (item.Request.Kind)
            {
                case ActionKind.UseObject:
                {
                    SmartObject so = sim.SmartObjectsImpl.Get(item.Request.SmartObjectId);
                    if (so == null) { FailCurrentAction(FailReasons.TargetGone); return; }
                    InteractionDef def = sim.Library.Get(item.Request.InteractionId);
                    if (def == null || !so.Offers(def.Id) || !so.IsAvailable(def.Id)) { FailCurrentAction(FailReasons.Unavailable); return; }
                    if (IsHousehold && def.Cost > 0 && !sim.EconomyImpl.TrySpend(def.Cost, def.Label)) { FailCurrentAction(FailReasons.NoMoney); return; }
                    PerformingDef = def;
                    CoffeeShared = def.Id == InteractionIds.CoffeePastry && HasOtherOccupant(so);
                    isAsleep = def.IsSleep;
                    item.State = ActionState.Performing;
                    item.ElapsedMinutes = 0f;
                    item.DurationMinutes = def.DurationMinutes;
                    sim.Hub.Publish(new QueueChanged(Id));
                    return;
                }
                case ActionKind.Social:
                    item.State = ActionState.Performing;
                    item.ElapsedMinutes = 0f;
                    OrphanMinutes = 0f;
                    sim.Hub.Publish(new QueueChanged(Id));
                    return;
                default:
                    CompleteCurrentAction();
                    return;
            }
        }

        private bool HasOtherOccupant(SmartObject so)
        {
            for (int i = 0; i < so.Slots.Length; i++)
            {
                int occ = so.Slots[i].OccupantId;
                if (occ != 0 && occ != Id) return true;
            }
            return false;
        }

        /// <inheritdoc/>
        public void CompleteCurrentAction()
        {
            if (CurrentAction == null) return;
            EndCurrent(ActionState.Completed, null);
        }

        /// <inheritdoc/>
        public void FailCurrentAction(string reason)
        {
            if (CurrentAction == null) return;
            EndCurrent(ActionState.Failed, reason ?? FailReasons.Stuck);
        }

        /// <summary>Ends the current action in the given state, applies completion effects, publishes the events.</summary>
        internal void EndCurrent(ActionState state, string reason)
        {
            ActionItem item = CurrentAction;
            if (item == null) return;
            queue.RemoveAt(0);
            InteractionDef def = PerformingDef;
            bool wasPerforming = item.State == ActionState.Performing;
            PerformingDef = null;
            CoffeeShared = false;
            isAsleep = false;
            item.State = state;
            item.FailReason = state == ActionState.Failed ? reason : null;
            LoadedQueueSummary = null;
            if (state == ActionState.Failed) RememberFailure(item, reason);

            if (item.Request.Kind == ActionKind.Social && ConversationIdValue != 0) sim.ConversationsImpl.Detach(this, false);

            if (state == ActionState.Completed)
            {
                if (wasPerforming && def != null && item.Request.Kind == ActionKind.UseObject) ApplyCompletion(def);
                if (item.Request.Kind == ActionKind.VisitHome && !IsHousehold) GuestUntil = sim.ClockImpl.TotalMinutes + Balance.GuestMinutes;
                if (item.Request.Kind == ActionKind.GoOutside) GuestUntil = 0;
            }

            sim.Hub.Publish(new ActionEnded(Id, item, state, true));
            sim.Hub.Publish(new QueueChanged(Id));
            if (state == ActionState.Failed && IsHousehold) sim.NotifyFailed(this, item);
            RecomputeMood(true);
        }

        private void RemoveQueuedAt(int index, ActionState state, string reason)
        {
            ActionItem item = queue[index];
            queue.RemoveAt(index);
            item.State = state;
            item.FailReason = state == ActionState.Failed ? reason : null;
            LoadedQueueSummary = null;
            sim.Hub.Publish(new ActionEnded(Id, item, state, false));
            sim.Hub.Publish(new QueueChanged(Id));
        }

        private void ApplyCompletion(InteractionDef def)
        {
            if (def.Pay > 0 && IsHousehold)
            {
                sim.EconomyImpl.Earn(def.Pay, def.Label);
                sim.Notify(GivenName + " earned " + GameConstants.FormatMoney(def.Pay) + " (" + def.Label + ")", NotificationKind.Money, IconKeys.Money, Id);
            }
            if (def.FinishMoodlet != MoodletId.None)
            {
                bool give = def.FinishMoodlet != MoodletId.WellRested || needs[(int)NeedType.Energy] >= Balance.WellRestedMinEnergy;
                if (give) AddMoodlet(def.FinishMoodlet);
            }
        }

        /// <summary>Fails the current or queued actions that use a smart object that was removed.</summary>
        internal void FailActionsOn(int smartObjectId)
        {
            ActionItem current = CurrentAction;
            if (current != null && current.Request.Kind == ActionKind.UseObject && current.Request.SmartObjectId == smartObjectId)
                EndCurrent(ActionState.Failed, FailReasons.TargetGone);
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                ActionItem q = queue[i];
                if (q.State == ActionState.Queued && q.Request.Kind == ActionKind.UseObject && q.Request.SmartObjectId == smartObjectId)
                    RemoveQueuedAt(i, ActionState.Failed, FailReasons.TargetGone);
            }
        }

        /// <summary>Fails Social actions aimed at a resident who can no longer be reached.</summary>
        internal void FailSocialTowards(int residentId)
        {
            ActionItem current = CurrentAction;
            if (current != null && current.Request.Kind == ActionKind.Social && current.State == ActionState.Moving && current.Request.TargetResidentId == residentId)
                EndCurrent(ActionState.Failed, FailReasons.TargetBusy);
        }

        /// <summary>
        /// The resident is being talked to by <paramref name="initiatorId"/>: an approach towards them becomes the
        /// conversation action, anything else interruptible is cancelled and a System Social action starts Performing.
        /// </summary>
        internal void BeginBeingTalkedTo(int initiatorId, string initiatorName)
        {
            ActionItem current = CurrentAction;
            if (current != null)
            {
                if (current.Request.Kind == ActionKind.Social && current.Request.TargetResidentId == initiatorId)
                {
                    current.State = ActionState.Performing;
                    OrphanMinutes = 0f;
                    sim.Hub.Publish(new QueueChanged(Id));
                    return;
                }
                EndCurrent(ActionState.Cancelled, null);
            }
            while (queue.Count >= GameConstants.QueueMax) RemoveQueuedAt(queue.Count - 1, ActionState.Cancelled, null);
            var request = ActionRequest.Talk(initiatorId, SocialKind.Chat, ActionSource.System);
            ActionItem item = NewItem(request, "Chat with " + initiatorName, IconKeys.Social(SocialKind.Chat), ResidentAnim.Talk, 0f);
            item.State = ActionState.Performing;
            OrphanMinutes = 0f;
            queue.Insert(0, item);
            LoadedQueueSummary = null;
            sim.Hub.Publish(new ActionStarted(Id, item));
            sim.Hub.Publish(new QueueChanged(Id));
        }

        /// <summary>The conversation ended or the resident left it: completes the Social action if it is current.</summary>
        internal void CompleteSocialFromConversation()
        {
            ActionItem current = CurrentAction;
            if (current != null && current.Request.Kind == ActionKind.Social) EndCurrent(ActionState.Completed, null);
        }

        /// <summary>Advances the Performing phase: gains spread over the duration, early end when restored, orphaned socials.</summary>
        internal void TickAction(float minutes)
        {
            ActionItem item = CurrentAction;
            if (item == null || item.State != ActionState.Performing) return;
            if (item.Request.Kind == ActionKind.Social)
            {
                item.ElapsedMinutes += minutes;
                if (ConversationIdValue == 0)
                {
                    OrphanMinutes += minutes;
                    if (OrphanMinutes >= Balance.SocialOrphanGraceMinutes) EndCurrent(ActionState.Completed, null);
                }
                return;
            }
            InteractionDef def = PerformingDef;
            if (def == null) { EndCurrent(ActionState.Completed, null); return; }
            float duration = def.DurationMinutes;
            float step = duration > 0f ? Mathf.Min(minutes, Mathf.Max(0f, duration - item.ElapsedMinutes)) : 0f;
            if (duration > 0f && def.Gains != null)
            {
                float frac = step / duration;
                for (int i = 0; i < def.Gains.Length; i++) NeedModel.Add(needs, def.Gains[i].Need, def.Gains[i].Amount * frac);
                if (CoffeeShared) NeedModel.Add(needs, NeedType.Social, 10f * frac);
            }
            item.ElapsedMinutes += minutes;
            if (item.ElapsedMinutes >= duration || (def.EndWhenRestored && Restored(def))) EndCurrent(ActionState.Completed, null);
        }

        private bool Restored(InteractionDef def)
        {
            if (def.Gains == null) return true;
            bool any = false;
            for (int i = 0; i < def.Gains.Length; i++)
            {
                if (def.Gains[i].Amount <= 0f) continue;
                any = true;
                if (needs[(int)def.Gains[i].Need] < 99.5f) return false;
            }
            return any;
        }

        /// <summary>Labels of the queue for the save file.</summary>
        internal string[] QueueSummary()
        {
            if (LoadedQueueSummary != null) return (string[])LoadedQueueSummary.Clone();
            var labels = new string[queue.Count];
            for (int i = 0; i < queue.Count; i++) labels[i] = queue[i].Label;
            return labels;
        }

        /// <summary>Drops every action without events (roster replaced).</summary>
        internal void DropQueueSilently()
        {
            queue.Clear();
            PerformingDef = null;
            isAsleep = false;
        }
    }
}
