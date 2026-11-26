using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Social
{
    /// <summary>
    /// Chance encounters on the street (spec 5.3: "two residents within 2 m facing each other form a conversation; others
    /// can join when autonomous, max 4"). Once per game minute it looks for pairs of free residents within
    /// <see cref="GameConstants.ConversationRange"/> who face each other and, with a probability that grows with the
    /// initiator's social need, traits (Chatty, Cheerful up; Shy, Grumpy down) and their relationship, enqueues an
    /// autonomous <see cref="ActionRequest.Talk"/>. It also lets a free resident who stands near and faces a running
    /// conversation of fewer than four join it. Everything after the enqueue follows architecture 8.1/8.2: M3 walks and calls
    /// <see cref="IConversationService.TryStart"/> (which locks both in a Performing Social action), M1 runs the turns and
    /// unlocks them at the goodbye.
    /// Only residents that are idle or walking on an autonomous errand are used; player orders, routines, sleepers,
    /// sitters, people already talking and household members while household autonomy is off are left alone. Disliked
    /// pairs ignore each other. Per-pair and per-resident cool-downs stop the same two from chatting non-stop.
    /// Lives on the SocialRoot prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SocialEncounters : MonoBehaviour
    {
        [Tooltip("Turn chance encounters on or off.")]
        [SerializeField] private bool encountersEnabled = true;
        [Tooltip("Game minutes between scans.")]
        [SerializeField] private float scanIntervalMinutes = 1f;
        [Tooltip("Base chance that a qualifying pair starts talking on a scan.")]
        [SerializeField] [Range(0f, 1f)] private float startChance = 0.45f;
        [Tooltip("Base chance that a free resident next to a conversation joins it on a scan.")]
        [SerializeField] [Range(0f, 1f)] private float joinChance = 0.3f;
        [Tooltip("Cos of the largest angle between a resident's heading and the other person (0.5 = 60°).")]
        [SerializeField] private float facingCos = 0.5f;
        [Tooltip("Distance in metres from a conversation's centre within which someone may join.")]
        [SerializeField] private float joinRadius = 3.5f;
        [Tooltip("Game minutes before the same pair is considered again after a try.")]
        [SerializeField] private float pairCooldownMinutes = 45f;
        [Tooltip("Game minutes a resident waits after a conversation before an encounter.")]
        [SerializeField] private float residentCooldownMinutes = 30f;

        private IResidentRegistry residents;
        private IResidentViews views;
        private IConversationService conversations;
        private IRelationshipService relationships;
        private ISimulation simulation;
        private IClock clock;
        private System.Random random;
        private float scanTimer;
        private bool started;
        private bool loggedMissing;

        private readonly Dictionary<long, double> pairNext = new Dictionary<long, double>(64);
        private readonly Dictionary<int, double> residentNext = new Dictionary<int, double>(32);
        private readonly List<IResident> free = new List<IResident>(32);
        private readonly List<IResidentView> freeViews = new List<IResidentView>(32);
        private readonly List<bool> freeUsed = new List<bool>(32);

        /// <summary>Encounters started since the game began (telemetry, tests).</summary>
        public int StartedCount { get; private set; }
        /// <summary>Joins requested since the game began.</summary>
        public int JoinCount { get; private set; }

        /// <summary>Switches chance encounters on or off at run time.</summary>
        public bool EncountersEnabled
        {
            get { return encountersEnabled; }
            set { encountersEnabled = value; }
        }

        private void Start()
        {
            Resolve();
            random = new System.Random(simulation != null ? simulation.Seed ^ 0x5EC1A1 : 0x5EC1A1);
            IEventHub hub = Services.Events;
            hub.Subscribe<ConversationLeft>(OnLeft);
            hub.Subscribe<ResidentsReset>(OnReset);
            started = true;
        }

        private void OnDestroy()
        {
            if (!started) return;
            IEventHub hub = Services.Events;
            hub.Unsubscribe<ConversationLeft>(OnLeft);
            hub.Unsubscribe<ResidentsReset>(OnReset);
        }

        private void Resolve()
        {
            if (residents == null) Services.TryGet(out residents);
            if (views == null) Services.TryGet(out views);
            if (conversations == null) Services.TryGet(out conversations);
            if (relationships == null) Services.TryGet(out relationships);
            if (simulation == null) Services.TryGet(out simulation);
            if (clock == null) Services.TryGet(out clock);
        }

        private bool Ready { get { return residents != null && views != null && conversations != null && clock != null; } }

        private void OnLeft(ConversationLeft e)
        {
            if (clock != null) residentNext[e.ResidentId] = clock.TotalMinutes + residentCooldownMinutes;
        }

        private void OnReset(ResidentsReset e)
        {
            pairNext.Clear();
            residentNext.Clear();
            if (simulation != null) random = new System.Random(simulation.Seed ^ 0x5EC1A1);
        }

        private void Update()
        {
            if (!started || !encountersEnabled) return;
            if (!Ready)
            {
                Resolve();
                if (!Ready)
                {
                    if (!loggedMissing)
                    {
                        loggedMissing = true;
                        HLLog.Warn("Social: encounters wait for IResidentRegistry, IResidentViews, IConversationService and IClock");
                    }
                    return;
                }
            }
            if (clock.TimeScale <= 0f) return;
            scanTimer += Time.deltaTime; // game minutes
            if (scanTimer < scanIntervalMinutes) return;
            scanTimer = 0f;
            Scan();
        }

        private void Scan()
        {
            double now = clock.TotalMinutes;
            bool householdAuto = simulation == null || simulation.HouseholdAutonomy;
            free.Clear();
            freeViews.Clear();
            freeUsed.Clear();
            IReadOnlyList<IResident> all = residents.All;
            for (int i = 0; i < all.Count; i++)
            {
                IResident r = all[i];
                if (!IsFree(r, now)) continue;
                IResidentView v = views.Get(r.Id);
                if (v == null || !v.IsVisible) continue;
                free.Add(r);
                freeViews.Add(v);
                freeUsed.Add(false);
            }
            if (free.Count == 0) return;

            // pairs
            float range = GameConstants.ConversationRange;
            for (int a = 0; a < free.Count; a++)
            {
                if (freeUsed[a]) continue;
                for (int b = a + 1; b < free.Count; b++)
                {
                    if (freeUsed[b] || freeUsed[a]) continue;
                    Vector3 pa = freeViews[a].Root.position;
                    Vector3 pb = freeViews[b].Root.position;
                    float dx = pb.x - pa.x;
                    float dz = pb.z - pa.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 > range * range || d2 < 0.0001f) continue;
                    if (Mathf.Abs(pb.y - pa.y) > 1.5f) continue;
                    float d = Mathf.Sqrt(d2);
                    float ux = dx / d;
                    float uz = dz / d;
                    if (!Faces(freeViews[a].Root, ux, uz) || !Faces(freeViews[b].Root, -ux, -uz)) continue;
                    if (!SocialGates.Reachable(pa, pb)) continue; // review round 1, CROSS #5: not through a wall

                    IResident ra = free[a];
                    IResident rb = free[b];
                    long key = PairKey(ra.Id, rb.Id);
                    double next;
                    if (pairNext.TryGetValue(key, out next) && now < next) continue;
                    float rel = relationships != null ? relationships.Get(ra.Id, rb.Id) : 0f;
                    if (GameConstants.LevelFor(rel) == RelationshipLevel.Disliked) continue;

                    // the needier one starts; household members only while household autonomy is on
                    IResident initiator = ra.GetNeed(NeedType.Social) <= rb.GetNeed(NeedType.Social) ? ra : rb;
                    IResident target = initiator == ra ? rb : ra;
                    if (initiator.IsHousehold && !householdAuto)
                    {
                        IResident swap = initiator;
                        initiator = target;
                        target = swap;
                    }
                    if ((initiator.IsHousehold && !householdAuto) || !CanInitiate(initiator)) continue;

                    pairNext[key] = now + pairCooldownMinutes;
                    float chance = startChance * Desire(initiator) * (1f + Mathf.Max(0f, rel) / 100f);
                    if (random.NextDouble() >= chance) continue;
                    if (Begin(initiator, target.Id))
                    {
                        freeUsed[a] = true;
                        freeUsed[b] = true;
                        StartedCount++;
                    }
                }
            }

            // joins
            IReadOnlyList<ConversationInfo> running = conversations.Active;
            if (running == null || running.Count == 0) return;
            for (int i = 0; i < free.Count; i++)
            {
                if (freeUsed[i]) continue;
                IResident r = free[i];
                if (r.IsHousehold && !householdAuto) continue;
                if (!CanInitiate(r)) continue;
                Vector3 p = freeViews[i].Root.position;
                for (int c = 0; c < running.Count; c++)
                {
                    ConversationInfo info = running[c];
                    if (info == null || info.ParticipantIds.Count >= GameConstants.ConversationMaxParticipants || info.ParticipantIds.Count == 0) continue;
                    float dx = info.Centre.x - p.x;
                    float dz = info.Centre.z - p.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 > joinRadius * joinRadius || d2 < 0.0001f) continue;
                    float d = Mathf.Sqrt(d2);
                    if (!Faces(freeViews[i].Root, dx / d, dz / d, 0.3f)) continue;

                    int nearest = 0;
                    Vector3 nearestPos = p;
                    float best = float.MaxValue;
                    bool disliked = false;
                    float relSum = 0f;
                    for (int k = 0; k < info.ParticipantIds.Count; k++)
                    {
                        int other = info.ParticipantIds[k];
                        float rel = relationships != null ? relationships.Get(r.Id, other) : 0f;
                        if (GameConstants.LevelFor(rel) == RelationshipLevel.Disliked) { disliked = true; break; }
                        relSum += rel;
                        IResidentView ov = views.Get(other);
                        if (ov == null) continue;
                        Vector3 op = ov.Root.position;
                        float od = (op.x - p.x) * (op.x - p.x) + (op.z - p.z) * (op.z - p.z);
                        if (od < best) { best = od; nearest = other; nearestPos = op; }
                    }
                    if (disliked || nearest == 0) continue;
                    if (!SocialGates.Reachable(p, nearestPos)) continue; // review round 1, CROSS #5: no joining through a wall
                    long key = PairKey(r.Id, -info.Id);
                    double next;
                    if (pairNext.TryGetValue(key, out next) && now < next) continue;
                    pairNext[key] = now + pairCooldownMinutes;
                    float avgRel = relSum / info.ParticipantIds.Count;
                    float chance = joinChance * Desire(r) * (1f + Mathf.Max(0f, avgRel) / 100f);
                    if (random.NextDouble() >= chance) continue;
                    if (Begin(r, nearest))
                    {
                        freeUsed[i] = true;
                        JoinCount++;
                    }
                    break;
                }
            }
        }

        /// <summary>Free for an encounter: present, awake, standing, not talking, not in a cool-down, no player or routine orders.</summary>
        private bool IsFree(IResident r, double now)
        {
            if (r == null || r.IsAway || r.IsAsleep || r.ConversationId != 0 || !r.HasPosition) return false;
            if (r.Posture != Posture.Standing) return false;
            double next;
            if (residentNext.TryGetValue(r.Id, out next) && now < next) return false;
            IReadOnlyList<ActionItem> queue = r.Queue;
            if (queue == null || queue.Count == 0) return true;
            if (queue.Count > 1) return false;
            ActionItem a = queue[0];
            return a != null && a.Request.Source == ActionSource.Autonomy && a.Request.Kind != ActionKind.Social &&
                   (a.State == ActionState.Queued || a.State == ActionState.Moving);
        }

        /// <summary>The initiator may drop at most one autonomous errand that has not started performing.</summary>
        private static bool CanInitiate(IResident r)
        {
            IReadOnlyList<ActionItem> queue = r.Queue;
            if (queue == null || queue.Count == 0) return true;
            if (queue.Count > 1) return false;
            ActionItem a = queue[0];
            return a != null && a.Request.Source == ActionSource.Autonomy && a.State != ActionState.Performing;
        }

        private bool Begin(IResident initiator, int targetId)
        {
            IReadOnlyList<ActionItem> queue = initiator.Queue;
            if (queue != null && queue.Count == 1 && queue[0] != null) initiator.CancelAction(queue[0].Id);
            ActionItem item = initiator.Enqueue(ActionRequest.Talk(targetId, SocialKind.Chat, ActionSource.Autonomy));
            if (item == null)
            {
                HLLog.Warn("Social: could not queue a chat for resident " + initiator.Id);
                return false;
            }
            return true;
        }

        private float Desire(IResident r)
        {
            float deficit = 1f - Mathf.Clamp01(r.GetNeed(NeedType.Social) / 100f);
            float d = 0.35f + 0.65f * deficit;
            if (r.HasTrait(Trait.Chatty)) d *= 1.4f;
            if (r.HasTrait(Trait.Cheerful)) d *= 1.15f;
            if (r.HasTrait(Trait.Shy)) d *= 0.5f;
            if (r.HasTrait(Trait.Grumpy)) d *= 0.7f;
            return d;
        }

        private bool Faces(Transform root, float dirX, float dirZ)
        {
            return Faces(root, dirX, dirZ, facingCos);
        }

        private static bool Faces(Transform root, float dirX, float dirZ, float minCos)
        {
            Vector3 f = root.forward;
            float len = Mathf.Sqrt(f.x * f.x + f.z * f.z);
            if (len < 0.0001f) return false;
            return (f.x * dirX + f.z * dirZ) / len >= minCos;
        }

        private static long PairKey(int a, int b)
        {
            int lo = a < b ? a : b;
            int hi = a < b ? b : a;
            return ((long)lo << 32) ^ (uint)hi;
        }
    }
}
