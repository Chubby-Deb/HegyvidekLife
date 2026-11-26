using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;
using UnityEngine.AI;

namespace HL.Game.Residents
{
    /// <summary>What a resident is visibly doing; exposed for the UI, tests and telemetry.</summary>
    public enum ResidentActivity
    {
        /// <summary>Standing without an action.</summary>
        Idle = 0,
        /// <summary>Walking somewhere.</summary>
        Walking = 1,
        /// <summary>Using an object while standing.</summary>
        Using = 2,
        /// <summary>Seated on a slot.</summary>
        Seated = 3,
        /// <summary>Lying on a slot.</summary>
        Lying = 4,
        /// <summary>In a conversation.</summary>
        Talking = 5,
        /// <summary>Away (hidden inside their building).</summary>
        Hidden = 6
    }

    /// <summary>
    /// Executes a resident's action queue in the scene (ARCHITECTURE 8.1): NavMesh walking with graceful handling of
    /// unreachable targets and stuck agents, smart-object slot reservation, approach, sit/lie alignment and release,
    /// social approach and conversation spots, gestures and facing, and the per-frame position report to Core.
    /// Lives on the resident prefab root next to <see cref="ResidentView"/>; initialised by <see cref="ResidentsRoot"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class ResidentAgent : MonoBehaviour
    {
        private enum Phase { Idle, Walking, Aligning, InSlot, Performing, ConversationSpot, Exiting }

        /// <summary>Seconds (scaled) of the blend between approach point and use pose.</summary>
        public const float AlignSeconds = 0.3f;
        /// <summary>Default seat surface above the feet when the slot's use point is on the floor (m).</summary>
        public const float DefaultSeatHeight = 0.45f;
        /// <summary>Default mattress surface above the feet when the slot's use point is on the floor (m).</summary>
        public const float DefaultBedHeight = 0.5f;
        private const float HipsAboveSeat = 0.07f;
        private const float HipsAboveMattress = 0.1f;
        private const float StuckWindow = 4f;
        private const float StuckDistance = 0.05f;
        /// <summary>Seconds (≈ game minutes at normal speed) without getting 0.5 m closer along the path before an agent that
        /// keeps jittering (avoidance, sliding along an obstacle) counts as stuck; a free walk covers ~25 m in that time.</summary>
        private const float NoProgressWindow = 20f;
        private const float SocialStartDistance = 1.6f;
        private const float SocialChaseLimit = 120f;
        private const float ConversationSpotMax = 2.5f;
        private const float FaceDegreesPerSecond = 320f;

        [SerializeField] private NavMeshAgent nav;
        [SerializeField] private ResidentAnimatorDriver driver;
        [Tooltip("Walk speed relative to the speed at which the walk clip does not slide.")]
        [SerializeField] private float cadenceFactor = 1.2f;

        private static readonly Vector3[] cornerBuffer = new Vector3[64];
        private NavMeshPath path;

        private IResident resident;
        private ResidentServices svc;
        private ResidentView view;
        private ResidentsRoot root;

        private Phase phase = Phase.Idle;
        private ActionItem tracked;
        private bool endPending;
        private ActionItem endedItem;

        // walking
        private Vector3 destination;
        private float arriveRadius;
        private float stuckTimer;
        private float progressTimer;
        private float bestRemaining = float.PositiveInfinity;
        private Vector3 stuckStart;
        private int repaths;

        // smart-object use
        private SmartObject usedObject;
        private int slotIndex = -1;
        private ActionItem slotItem;
        private Posture slotPosture;
        private Vector3 slotApproach;
        private Vector3 slotUsePosition;
        /// <summary>Where the walk to the slot really ended (on the NavMesh); the resident stands up back to it, never onto an
        /// approach point that may lie on a NavMesh island behind the bench or shelter.</summary>
        private Vector3 slotStandPoint;
        private Quaternion slotUseRotation;
        private float desiredHips;
        private bool liftRefined;

        // aligning / exiting
        private Vector3 blendFromPos;
        private Quaternion blendFromRot;
        private Vector3 blendToPos;
        private Quaternion blendToRot;
        private float blendT;
        private float exitTimer;
        private int exitStage;
        private AnimKey exitKey;

        // social
        private int socialTargetId;
        private float socialRetarget;
        private float socialChase;
        private int socialTooFar;
        private bool socialWallBetween;
        private Vector3 socialLastTargetPos;
        private bool convSpotPending;
        private Vector3 convSpot;

        // facing and gestures
        private bool hasFaceTarget;
        private Vector3 faceTarget;
        private AnimKey gestureKey;
        private float gestureUntil;

        // motion measurement
        private Vector3 lastPosition;
        private float measuredSpeed;
        private float walkSpeed = 1.1f;
        private bool warnedNoNavMesh;

        /// <summary>The resident this agent executes for.</summary>
        public IResident Resident { get { return resident; } }
        /// <summary>Horizontal ground speed in m/s (measured).</summary>
        public float Speed { get { return measuredSpeed; } }
        /// <summary>Walking speed of this resident in m/s.</summary>
        public float WalkSpeed { get { return walkSpeed; } }
        /// <summary>The action being executed, or null.</summary>
        public ActionItem TrackedAction { get { return tracked; } }

        /// <summary>What the resident is visibly doing.</summary>
        public ResidentActivity Activity
        {
            get
            {
                if (view != null && !view.IsVisible) return ResidentActivity.Hidden;
                switch (phase)
                {
                    case Phase.Walking:
                    case Phase.ConversationSpot:
                        return ResidentActivity.Walking;
                    case Phase.Aligning:
                    case Phase.InSlot:
                        return slotPosture == Posture.Sitting ? ResidentActivity.Seated
                            : slotPosture == Posture.Lying ? ResidentActivity.Lying : ResidentActivity.Using;
                    case Phase.Exiting:
                        return ResidentActivity.Using;
                    case Phase.Performing:
                        return tracked != null && tracked.Request.Kind == ActionKind.Social ? ResidentActivity.Talking : ResidentActivity.Using;
                    default:
                        return ResidentActivity.Idle;
                }
            }
        }

        /// <summary>Editor builder only: wires the agent.</summary>
        public void BuilderConfigure(NavMeshAgent agent, ResidentAnimatorDriver animatorDriver)
        {
            nav = agent;
            driver = animatorDriver;
        }

        private void Awake()
        {
            if (nav == null) nav = GetComponent<NavMeshAgent>();
            if (driver == null) driver = GetComponent<ResidentAnimatorDriver>();
            path = new NavMeshPath();
            nav.enabled = false; // enabled only once placed on the NavMesh (avoids "not close enough to the NavMesh")
        }

        /// <summary>Binds the agent to its resident. Called by <see cref="ResidentsRoot"/> right after instantiation.</summary>
        public void Initialize(IResident target, ResidentServices services, ResidentView ownerView, ResidentsRoot owner)
        {
            resident = target;
            svc = services;
            view = ownerView;
            root = owner;

            float personal = 0.92f + 0.16f * Hash01(target.Id, 17);
            float natural = driver != null ? driver.NaturalWalkSpeed : 1f;
            walkSpeed = Mathf.Clamp(natural * cadenceFactor * personal, 0.75f, 1.6f);
            nav.speed = walkSpeed;
            nav.radius = GameConstants.AgentRadius;
            nav.height = 1.8f;
            nav.stoppingDistance = 0.08f;
            nav.angularSpeed = 540f;
            nav.acceleration = 6f;
            nav.autoBraking = true;
            nav.updateRotation = true;
            nav.avoidancePriority = 35 + Mathf.RoundToInt(30f * Hash01(target.Id, 31));
            nav.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            lastPosition = transform.position;
        }

        /// <summary>Deterministic 0…1 value from an id (per-resident variety without Random).</summary>
        public static float Hash01(int id, int salt)
        {
            unchecked
            {
                uint h = (uint)(id * 73856093) ^ (uint)(salt * 19349663);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        // ------------------------------------------------------------------ placement and visibility

        /// <summary>Teleports the resident (spawn, coming out of a door) and snaps onto the NavMesh when visible.</summary>
        /// <param name="exact">Restoring a saved game (AC11): keep the saved position as is (it may be off the NavMesh, e.g. while
        /// using a sofa) and leave the NavMeshAgent off; the next walk snaps onto the NavMesh (EnsureOnNavMesh).</param>
        public void PlaceAt(Vector3 position, float yaw, bool exact = false)
        {
            ReleaseEverything(false);
            if (exact && nav.enabled) nav.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            if (!exact && (view == null || view.IsVisible)) EnableNavAt(position);
            if (driver != null) driver.ResetLift();
            lastPosition = transform.position;
            measuredSpeed = 0f;
            Report();
        }

        /// <summary>Hides (away) or shows the agent. Hiding frees any slot and stops walking.</summary>
        public void SetHidden(bool hidden)
        {
            if (hidden)
            {
                ReleaseEverything(false);
                if (nav.enabled) nav.enabled = false;
                if (driver != null) driver.ResetLift();
            }
            else
            {
                EnableNavAt(transform.position);
                lastPosition = transform.position;
            }
        }

        // ------------------------------------------------------------------ IResidentView helpers

        /// <summary>Turns smoothly towards a point once the resident stands still (deferred while walking; ignored when seated or lying).</summary>
        public void FaceTowards(Vector3 worldPoint)
        {
            if (phase == Phase.InSlot || phase == Phase.Aligning || phase == Phase.Exiting) return;
            faceTarget = worldPoint;
            hasFaceTarget = true;
        }

        /// <summary>Plays a one-off gesture for real seconds (ignored while lying).</summary>
        public void PlayGesture(ResidentAnim anim, float seconds)
        {
            if (slotPosture == Posture.Lying && (phase == Phase.InSlot || phase == Phase.Aligning)) return;
            gestureKey = KeyFor(anim, null);
            gestureUntil = Time.unscaledTime + Mathf.Max(0.1f, seconds);
        }

        /// <summary>Walks a standing resident in a conversation to a spot of the circle.</summary>
        public void MoveToConversationSpot(Vector3 worldPoint)
        {
            if (phase == Phase.InSlot || phase == Phase.Aligning || phase == Phase.Exiting) return;
            ActionItem current = resident != null ? resident.CurrentAction : null;
            bool social = current != null && current.Request.Kind == ActionKind.Social;
            if (!social && (resident == null || resident.ConversationId == 0)) return;
            Vector3 offset = worldPoint - transform.position;
            offset.y = 0f;
            if (offset.magnitude > ConversationSpotMax) worldPoint = transform.position + offset.normalized * ConversationSpotMax;
            convSpot = worldPoint;
            convSpotPending = true;
        }

        /// <summary>True when a gesture is playing.</summary>
        public bool GestureActive { get { return Time.unscaledTime < gestureUntil; } }

        // ------------------------------------------------------------------ events

        /// <summary>ActionEnded for this resident (dispatched by <see cref="ResidentsRoot"/>). Re-entrant safe: work happens in Update.</summary>
        public void OnActionEnded(ActionEnded evt)
        {
            if (evt.Action == null) return;
            if (evt.Action == tracked || evt.Action == slotItem)
            {
                endPending = true;
                endedItem = evt.Action;
                if (evt.Action == tracked) tracked = null;
            }
        }

        // ------------------------------------------------------------------ main loop

        private void Update()
        {
            if (resident == null) return;
            float dt = Time.deltaTime;
            if (endPending) ProcessEnd();
            if (view != null && !view.IsVisible) return;

            MeasureSpeed(dt);

            if (phase == Phase.Exiting)
            {
                TickExit(dt);
                Animate(dt);
                Report();
                return;
            }

            ActionItem item = resident.CurrentAction;
            if (item == null && !resident.IsAway) item = resident.BeginNextAction();
            if (item != tracked)
            {
                if (tracked != null || slotItem != null) ReleaseEverything(true);
                tracked = null;
                if (phase == Phase.Exiting) { Animate(dt); Report(); return; }
                tracked = item;
                if (item != null) BeginItem(item);
            }

            if (tracked != null && !endPending)
            {
                if (tracked.State == ActionState.Moving) TickMoving(dt);
                else if (tracked.State == ActionState.Performing) TickPerforming(dt);
            }
            else if (tracked == null && phase != Phase.Exiting && phase != Phase.Idle)
            {
                StopNav();
                phase = Phase.Idle;
            }

            TickFacing(dt);
            Animate(dt);
            Report();
        }

        private void Report()
        {
            if (resident != null) resident.SetPosition(transform.position, transform.eulerAngles.y);
        }

        private void MeasureSpeed(float dt)
        {
            Vector3 p = transform.position;
            if (dt > 0f)
            {
                Vector3 d = p - lastPosition;
                d.y = 0f;
                float instant = d.magnitude / dt;
                if (instant > 6f) instant = 0f; // teleport
                measuredSpeed = Mathf.Lerp(measuredSpeed, instant, Mathf.Clamp01(dt * 10f));
            }
            lastPosition = p;
        }

        // ------------------------------------------------------------------ starting an item

        private void BeginItem(ActionItem item)
        {
            ResetWalkState();
            if (item.State == ActionState.Performing)
            {
                // M1 put us straight into Performing (being talked to); just stand still
                StopNav();
                phase = Phase.Performing;
                return;
            }
            if (item.State != ActionState.Moving) return;

            ActionRequest request = item.Request;
            switch (request.Kind)
            {
                case ActionKind.GoTo:
                    StartWalk(request.Position, 0.45f, 2.5f);
                    break;
                case ActionKind.UseObject:
                    BeginUse(item);
                    break;
                case ActionKind.Social:
                    BeginSocial(request);
                    break;
                case ActionKind.GoHome:
                    if (resident.IsHousehold)
                    {
                        if (svc.Home == null) { Fail(FailReasons.NoPath); return; }
                        StartWalk(svc.Home.EntryInside, 0.45f, 0.8f);
                    }
                    else
                    {
                        if (resident.HomePosition.sqrMagnitude < 1e-6f) { Fail(FailReasons.NoPath); return; }
                        StartWalk(resident.HomePosition, 0.6f, 2.5f);
                    }
                    break;
                case ActionKind.GoOutside:
                    if (svc.Home == null) { Fail(FailReasons.NoPath); return; }
                    StartWalk(svc.Home.EntryOutside, 0.45f, 1.5f);
                    break;
                case ActionKind.VisitHome:
                    if (svc.Home == null) { Fail(FailReasons.NoPath); return; }
                    StartWalk(svc.Home.VisitPoint, 0.6f, 1.5f);
                    break;
                default:
                    Fail(FailReasons.Unavailable);
                    break;
            }
        }

        private void BeginUse(ActionItem item)
        {
            ActionRequest request = item.Request;
            SmartObject so = svc.SmartObjects != null ? svc.SmartObjects.Get(request.SmartObjectId) : null;
            if (so == null) { Fail(FailReasons.TargetGone); return; }
            if (!string.IsNullOrEmpty(request.InteractionId) && !so.IsAvailable(request.InteractionId)) { Fail(FailReasons.Unavailable); return; }

            usedObject = so;
            slotItem = item;
            if (so.Slots != null && so.Slots.Length > 0)
            {
                // ReserveSlot takes the free slot nearest to the given point: hand it the approach point of the nearest slot
                // this resident can actually walk to, so a seat whose approach is cut off is never the one chosen
                int reachable;
                int slot = so.SlotOf(resident.Id);
                if (slot < 0)
                {
                    if (!NearestReachableSlot(so, out reachable)) { usedObject = null; slotItem = null; Fail(reachable < 0 ? FailReasons.Occupied : FailReasons.NoPath); return; }
                    slot = so.ReserveSlot(resident.Id, so.Slots[reachable].ApproachPosition);
                }
                if (slot < 0) { usedObject = null; slotItem = null; Fail(FailReasons.Occupied); return; }
                slotIndex = slot;
                SmartSlot s = so.Slots[slot];
                slotPosture = s.Posture;
                slotApproach = s.ApproachPosition;
                slotUsePosition = s.UsePosition;
                slotStandPoint = s.ApproachPosition;
                slotUseRotation = Quaternion.Euler(0f, s.UseYaw, 0f);
                StartWalk(slotApproach, 0.3f, 0.6f);
            }
            else
            {
                slotIndex = -1;
                slotPosture = Posture.Standing;
                StartWalk(so.Position, 1.1f, 1.6f);
            }
        }

        private void BeginSocial(ActionRequest request)
        {
            socialTargetId = request.TargetResidentId;
            IResident target = svc.Residents != null ? svc.Residents.Get(socialTargetId) : null;
            ResidentView targetView = root != null ? root.GetView(socialTargetId) : null;
            if (target == null || targetView == null || !targetView.IsVisible || target.IsAway || socialTargetId == resident.Id)
            {
                Fail(FailReasons.TargetGone);
                return;
            }
            if (svc.Conversations == null) { Fail(FailReasons.TargetBusy); return; }
            svc.Conversations.RequestWait(resident.Id, socialTargetId);
            socialChase = 0f;
            socialTooFar = 0;
            socialWallBetween = false;
            socialRetarget = 1f;
            Vector3 tpos = targetView.Root.position;
            socialLastTargetPos = tpos;
            if (HorizontalDistance(transform.position, tpos) <= SocialStartDistance)
            {
                StopNav();
                phase = Phase.Walking; // arrival handled on the next tick
                destination = transform.position;
                return;
            }
            StartWalk(SocialPoint(targetView), 0.4f, 3f);
        }

        private static Vector3 SocialPoint(ResidentView targetView)
        {
            Transform t = targetView.Root;
            return t.position + t.forward * 1.2f;
        }

        // ------------------------------------------------------------------ walking

        private void ResetWalkState()
        {
            stuckTimer = 0f;
            stuckStart = transform.position;
            progressTimer = 0f;
            bestRemaining = float.PositiveInfinity;
            repaths = 0;
            convSpotPending = false;
        }

        /// <summary>Plans a path; fails the current action with NoPath when the target cannot be reached.</summary>
        private bool StartWalk(Vector3 target, float radius, float partialTolerance)
        {
            if (!TryPlan(target, partialTolerance, out Vector3 end))
            {
                Fail(FailReasons.NoPath);
                return false;
            }
            destination = end;
            arriveRadius = radius;
            phase = Phase.Walking;
            consecutiveNoPath = 0;
            stuckTimer = 0f;
            stuckStart = transform.position;
            progressTimer = 0f;
            bestRemaining = float.PositiveInfinity;
            return true;
        }

        private bool TryPlan(Vector3 target, float partialTolerance, out Vector3 end)
        {
            end = target;
            if (!EnsureOnNavMesh()) return false;
            NavMeshHit hit;
            if (!NavMesh.SamplePosition(target, out hit, GameConstants.NavSnapDistance, NavMesh.AllAreas)) return false;
            if (!NavMesh.CalculatePath(nav.nextPosition, hit.position, nav.areaMask, path)) return false;
            if (path.status == NavMeshPathStatus.PathInvalid) return false;
            end = hit.position;
            if (path.status == NavMeshPathStatus.PathPartial)
            {
                Vector3 last = LastCorner(path, hit.position);
                if (HorizontalDistance(last, hit.position) > partialTolerance || Mathf.Abs(last.y - hit.position.y) > 1.5f) return false;
                end = last;
            }
            if (!nav.SetPath(path)) return false;
            nav.isStopped = false;
            return true;
        }

        private static Vector3 LastCorner(NavMeshPath p, Vector3 fallback)
        {
            int count = p.GetCornersNonAlloc(cornerBuffer);
            if (count <= 0) return fallback;
            if (count < cornerBuffer.Length) return cornerBuffer[count - 1];
            Vector3[] all = p.corners; // rare: very long path
            return all.Length > 0 ? all[all.Length - 1] : fallback;
        }

        private bool EnsureOnNavMesh()
        {
            if (nav.enabled && nav.isOnNavMesh) return true;
            return EnableNavAt(transform.position);
        }

        private bool EnableNavAt(Vector3 position)
        {
            NavMeshHit hit;
            if (!NavMesh.SamplePosition(position, out hit, GameConstants.NavSnapDistance, NavMesh.AllAreas))
            {
                if (!warnedNoNavMesh)
                {
                    warnedNoNavMesh = true;
                    HLLog.Warn("Residents: no NavMesh within " + GameConstants.NavSnapDistance + " m of " + position + " for " + name + "; it cannot walk");
                }
                if (nav.enabled) nav.enabled = false;
                return false;
            }
            transform.position = hit.position;
            if (!nav.enabled) nav.enabled = true;
            if (!nav.isOnNavMesh || (nav.nextPosition - hit.position).sqrMagnitude > 0.01f) nav.Warp(hit.position);
            return nav.isOnNavMesh;
        }

        private void StopNav()
        {
            if (nav.enabled && nav.isOnNavMesh)
            {
                nav.ResetPath();
                nav.velocity = Vector3.zero;
            }
        }

        private bool Arrived()
        {
            float d = HorizontalDistance(transform.position, destination);
            if (d <= arriveRadius && Mathf.Abs(transform.position.y - destination.y) < 1.2f) return true;
            if (nav.enabled && nav.isOnNavMesh && !nav.pathPending && (!nav.hasPath || nav.remainingDistance <= 0.05f))
                return d <= arriveRadius + 0.6f;
            return false;
        }

        private void CheckStuck(float dt)
        {
            if (dt <= 0f) return;
            if (NoProgress(dt))
            {
                if (Arrived()) return;
                if (repaths == 0)
                {
                    repaths++;
                    if (nav.enabled && !nav.isOnNavMesh) EnableNavAt(transform.position);
                    if (!TryPlan(destination, 1f, out Vector3 again)) { StopNav(); Fail(FailReasons.NoPath); return; }
                    destination = again;
                    return;
                }
                StopNav();
                Fail(FailReasons.Stuck);
                return;
            }
            stuckTimer += dt;
            if (stuckTimer < StuckWindow) return;
            float moved = HorizontalDistance(transform.position, stuckStart);
            stuckTimer = 0f;
            stuckStart = transform.position;
            if (moved >= StuckDistance) return;
            if (Arrived()) return;
            if (repaths == 0)
            {
                repaths++;
                if (nav.enabled && !nav.isOnNavMesh) EnableNavAt(transform.position);
                if (!TryPlan(destination, 1f, out Vector3 end)) { StopNav(); Fail(FailReasons.NoPath); return; }
                destination = end;
                return;
            }
            StopNav();
            Fail(FailReasons.Stuck);
        }

        /// <summary>True once per <see cref="NoProgressWindow"/> in which the remaining path did not shrink by 0.5 m.</summary>
        private bool NoProgress(float dt)
        {
            float remaining = float.PositiveInfinity;
            if (nav.enabled && nav.isOnNavMesh && nav.hasPath && !nav.pathPending) remaining = nav.remainingDistance;
            if (float.IsInfinity(remaining) || float.IsNaN(remaining)) remaining = HorizontalDistance(transform.position, destination);
            if (remaining < bestRemaining - 0.5f)
            {
                bestRemaining = remaining;
                progressTimer = 0f;
                return false;
            }
            progressTimer += dt;
            if (progressTimer < NoProgressWindow) return false;
            progressTimer = 0f;
            bestRemaining = remaining;
            return true;
        }

        // ------------------------------------------------------------------ moving phase

        private void TickMoving(float dt)
        {
            if (tracked.Request.Kind == ActionKind.Social) { TickSocialMoving(dt); return; }
            if (phase == Phase.Aligning) { TickAlign(dt); return; }
            if (phase != Phase.Walking) return;
            if (Arrived()) OnArrived();
            else CheckStuck(dt);
        }

        private void OnArrived()
        {
            switch (tracked.Request.Kind)
            {
                case ActionKind.UseObject:
                    if (slotIndex >= 0) BeginAlign();
                    else
                    {
                        StopNav();
                        if (usedObject != null) FaceTowards(usedObject.Position);
                        phase = Phase.Performing;
                        resident.BeginPerforming();
                    }
                    break;
                case ActionKind.GoHome:
                    StopNav();
                    phase = Phase.Idle;
                    bool neighbour = !resident.IsHousehold;
                    resident.CompleteCurrentAction();
                    if (neighbour && view != null) view.OnNeighbourArrivedHome();
                    break;
                default:
                    StopNav();
                    phase = Phase.Idle;
                    resident.CompleteCurrentAction();
                    break;
            }
        }

        private void BeginAlign()
        {
            StopNav();
            slotStandPoint = transform.position; // the walk ended here, on the NavMesh
            if (nav.enabled) nav.enabled = false; // seated residents leave the crowd simulation
            blendFromPos = transform.position;
            blendFromRot = transform.rotation;
            blendToPos = slotUsePosition;
            blendToRot = slotUseRotation;
            blendT = 0f;
            phase = Phase.Aligning;
            hasFaceTarget = false;
            liftRefined = false;
            desiredHips = 0f;
            if (driver != null)
            {
                float rel = slotUsePosition.y - slotApproach.y;
                if (slotPosture == Posture.Sitting)
                {
                    float seat = rel > 0.2f ? 0f : DefaultSeatHeight;
                    desiredHips = seat + HipsAboveSeat;
                    driver.SetLiftTarget(Mathf.Clamp(desiredHips - driver.SeatedHipsHeight, 0f, 0.6f));
                }
                else if (slotPosture == Posture.Lying)
                {
                    float bed = rel > 0.2f ? 0f : DefaultBedHeight;
                    desiredHips = bed + HipsAboveMattress;
                    driver.SetLiftTarget(Mathf.Clamp(desiredHips - driver.LyingHipsHeight, 0f, 1f));
                }
            }
        }

        private void TickAlign(float dt)
        {
            blendT += dt / AlignSeconds;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blendT));
            transform.SetPositionAndRotation(Vector3.Lerp(blendFromPos, blendToPos, s), Quaternion.Slerp(blendFromRot, blendToRot, s));
            if (blendT < 1f) return;
            phase = Phase.InSlot;
            resident.SetPosture(slotPosture);
            resident.BeginPerforming();
        }

        // ------------------------------------------------------------------ social

        private void TickSocialMoving(float dt)
        {
            IResident target = svc.Residents != null ? svc.Residents.Get(socialTargetId) : null;
            ResidentView targetView = root != null ? root.GetView(socialTargetId) : null;
            if (target == null || targetView == null || !targetView.IsVisible || target.IsAway) { StopNav(); Fail(FailReasons.TargetGone); return; }

            socialChase += dt;
            if (socialChase > SocialChaseLimit) { StopNav(); Fail(FailReasons.TargetBusy); return; }

            Vector3 tpos = targetView.Root.position;
            float d = HorizontalDistance(transform.position, tpos);
            if (d <= SocialStartDistance && Mathf.Abs(tpos.y - transform.position.y) < 1f)
            {
                // review round 1 (CROSS #5): close but with a wall between -> keep walking (round through the door)
                if (SocialGates.Reachable(transform.position, tpos))
                {
                    StopNav();
                    TryStartConversation(tpos);
                    return;
                }
                if (!socialWallBetween) { socialWallBetween = true; socialRetarget = 0f; }
            }

            socialRetarget -= dt;
            if (socialRetarget <= 0f || (tpos - socialLastTargetPos).sqrMagnitude > 0.36f)
            {
                socialRetarget = 1f;
                socialLastTargetPos = tpos;
                // with a wall in between, the point in front of the target may snap to this side of it: walk to the target
                Vector3 end;
                if (socialWallBetween ? (TryPlan(tpos, 3f, out end) || TryPlan(SocialPoint(targetView), 3f, out end))
                                      : (TryPlan(SocialPoint(targetView), 3f, out end) || TryPlan(tpos, 3f, out end)))
                {
                    destination = end;
                    phase = Phase.Walking;
                }
                else { StopNav(); Fail(FailReasons.NoPath); return; }
            }
            CheckStuck(dt);
        }

        private void TryStartConversation(Vector3 targetPosition)
        {
            if (svc.Conversations == null) { Fail(FailReasons.TargetBusy); return; }
            int conversationId;
            SocialStartResult result = svc.Conversations.TryStart(resident.Id, socialTargetId, tracked.Request.Social, out conversationId);
            switch (result)
            {
                case SocialStartResult.Started:
                case SocialStartResult.Joined:
                    phase = Phase.Performing;
                    FaceTowards(targetPosition);
                    resident.BeginPerforming();
                    break;
                case SocialStartResult.TooFar:
                    socialTooFar++;
                    if (socialTooFar > 3 || !TryPlan(targetPosition, 3f, out Vector3 end)) { Fail(FailReasons.TargetBusy); return; }
                    destination = end;
                    phase = Phase.Walking;
                    break;
                case SocialStartResult.TargetAway:
                case SocialStartResult.Invalid:
                    Fail(FailReasons.TargetGone);
                    break;
                default:
                    Fail(FailReasons.TargetBusy);
                    break;
            }
        }

        // ------------------------------------------------------------------ performing

        private void TickPerforming(float dt)
        {
            if (phase == Phase.InSlot)
            {
                // safety net (review round 1, CROSS #2): the object was moved under us -> stand up instead of hanging in the air
                if (usedObject != null && usedObject.Slots != null && slotIndex >= 0 && slotIndex < usedObject.Slots.Length
                    && (usedObject.Slots[slotIndex].UsePosition - slotUsePosition).sqrMagnitude > 0.0001f)
                {
                    if (resident.CurrentAction != null) resident.FailCurrentAction(FailReasons.Moved);
                    return;
                }
                // hold the use pose exactly (nothing else may move a seated body)
                transform.SetPositionAndRotation(slotUsePosition, slotUseRotation);
                RefineLift();
                return;
            }
            if (phase == Phase.Aligning) { TickAlign(dt); return; }

            if (tracked.Request.Kind == ActionKind.Social || resident.ConversationId != 0)
            {
                if (convSpotPending && phase != Phase.ConversationSpot)
                {
                    convSpotPending = false;
                    if (EnsureOnNavMesh())
                    {
                        NavMeshHit hit;
                        if (NavMesh.SamplePosition(convSpot, out hit, 1f, NavMesh.AllAreas) &&
                            NavMesh.CalculatePath(nav.nextPosition, hit.position, nav.areaMask, path) &&
                            path.status == NavMeshPathStatus.PathComplete && nav.SetPath(path))
                        {
                            nav.isStopped = false;
                            destination = hit.position;
                            arriveRadius = 0.15f;
                            phase = Phase.ConversationSpot;
                            stuckTimer = 0f;
                            stuckStart = transform.position;
                        }
                    }
                }
                if (phase == Phase.ConversationSpot)
                {
                    stuckTimer += dt;
                    if (Arrived() || stuckTimer > 6f)
                    {
                        StopNav();
                        phase = Phase.Performing;
                    }
                }
                else if (phase != Phase.Performing)
                {
                    StopNav();
                    phase = Phase.Performing;
                }
                return;
            }

            if (phase != Phase.Performing)
            {
                StopNav();
                phase = Phase.Performing;
            }
        }

        private void RefineLift()
        {
            if (liftRefined || driver == null || desiredHips <= 0f) return;
            AnimKey cur = driver.Current;
            bool settled = (slotPosture == Posture.Sitting && (cur == AnimKey.SitIdle || cur == AnimKey.SitTalk) && driver.Elapsed > 0.5f)
                || (slotPosture == Posture.Lying && cur == AnimKey.Lie && driver.Elapsed > 0.6f);
            if (!settled) return;
            liftRefined = true;
            float measured = driver.MeasuredHipsAboveFeet();
            if (measured <= 0f) return;
            driver.SetLiftTarget(Mathf.Clamp(desiredHips - measured, -0.05f, slotPosture == Posture.Lying ? 1f : 0.6f));
        }

        // ------------------------------------------------------------------ ending

        private void ProcessEnd()
        {
            endPending = false;
            endedItem = null;
            ReleaseEverything(true);
        }

        /// <summary>Frees the held slot and stops walking; with <paramref name="animateExit"/> a seated/lying resident stands up first.</summary>
        private void ReleaseEverything(bool animateExit)
        {
            bool inSlot = (phase == Phase.InSlot || phase == Phase.Aligning) && slotIndex >= 0;
            // review round 1 (CROSS #7): with the clock paused (build mode sells/moves the seat) the stand-up animation would
            // never advance, leaving the body seated in mid-air; snap to the approach point instead
            if (Time.timeScale <= 0f) animateExit = false;
            if (usedObject != null && resident != null) usedObject.ReleaseSlot(resident.Id);
            usedObject = null;
            slotIndex = -1;
            slotItem = null;
            convSpotPending = false;

            if (inSlot)
            {
                if (animateExit && (view == null || view.IsVisible))
                {
                    BeginExit();
                    return;
                }
                // abrupt (hiding, teleport): back to the approach point at once; the NavMesh agent is re-enabled on demand
                transform.position = slotStandPoint;
                if (resident != null) resident.SetPosture(Posture.Standing);
                if (driver != null) driver.ResetLift();
                phase = Phase.Idle;
                return;
            }
            if (phase == Phase.Exiting)
            {
                if (animateExit) return; // already standing up; TickExit finishes it
                transform.position = blendToPos;
                if (resident != null) resident.SetPosture(Posture.Standing);
                if (driver != null) driver.ResetLift();
                phase = Phase.Idle;
                return;
            }
            StopNav();
            phase = Phase.Idle;
        }

        private void BeginExit()
        {
            phase = Phase.Exiting;
            exitTimer = 0f;
            blendT = 0f;
            if (slotPosture == Posture.Sitting) { exitStage = 0; exitKey = AnimKey.StandUp; }
            else if (slotPosture == Posture.Lying) { exitStage = 0; exitKey = AnimKey.GetUp; }
            else { exitStage = 1; exitKey = AnimKey.Locomotion; }
            if (driver != null) driver.SetLiftTarget(0f);
            blendFromPos = transform.position;
            blendFromRot = transform.rotation;
            blendToPos = slotStandPoint;
            blendToRot = transform.rotation;
        }

        private void TickExit(float dt)
        {
            if (exitStage == 0)
            {
                exitTimer += dt;
                float length = driver != null ? (exitKey == AnimKey.GetUp ? driver.GetUpSeconds : driver.StandUpSeconds) : 0.3f;
                if (exitTimer < length) return;
                exitStage = 1;
                blendT = 0f;
                blendFromPos = transform.position;
                blendFromRot = transform.rotation;
            }
            blendT += dt / AlignSeconds;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blendT));
            transform.SetPositionAndRotation(Vector3.Lerp(blendFromPos, blendToPos, s), Quaternion.Slerp(blendFromRot, blendToRot, s));
            if (blendT < 1f) return;
            phase = Phase.Idle;
            if (resident != null) resident.SetPosture(Posture.Standing);
            EnableNavAt(transform.position);
            lastPosition = transform.position;
        }

        // ------------------------------------------------------------------ reachability (review round 1, M3 #1)

        /// <summary>Game minutes a target that failed with no_path is skipped by the neighbour routine.</summary>
        public const float UnreachableMemoryMinutes = 60f;
        private const int UnreachableMemoryCapacity = 8;
        /// <summary>Consecutive no_path failures after which the agent checks whether it stands on a cut-off NavMesh island.</summary>
        private const int IslandCheckFailures = 3;
        private struct UnreachableMemo { public int SmartObjectId; public Vector3 Position; public double At; }
        private readonly List<UnreachableMemo> unreachable = new List<UnreachableMemo>(UnreachableMemoryCapacity);
        private int consecutiveNoPath;

        private double NowMinutes { get { return svc != null && svc.Clock != null ? svc.Clock.TotalMinutes : Time.time; } }

        /// <summary>The point walks start from: the NavMesh position, or where a seated resident will stand up.</summary>
        private Vector3 ReachOrigin()
        {
            if (phase == Phase.InSlot || phase == Phase.Aligning || phase == Phase.Exiting) return slotStandPoint;
            if (nav != null && nav.enabled && nav.isOnNavMesh) return nav.nextPosition;
            return transform.position;
        }

        /// <summary>
        /// True when a walk from here to <paramref name="target"/> would succeed (same snapping and partial-path rule as the
        /// walk itself). Also true when there is no NavMesh near the resident at all (nothing to judge; the walk reports it).
        /// </summary>
        public bool CanReach(Vector3 target, float partialTolerance = 2.5f)
        {
            Vector3 from = ReachOrigin();
            if (!NavReach.TrySnap(from, out _)) return true;
            return NavReach.IsReachable(from, target, partialTolerance, nav != null ? nav.areaMask : NavMesh.AllAreas);
        }

        /// <summary>True when the resident can walk to a free slot of <paramref name="so"/> (or to the object itself if it has none).</summary>
        public bool CanReachObject(SmartObject so)
        {
            if (so == null) return false;
            if (so.Slots == null || so.Slots.Length == 0) return CanReach(so.Position, 1.6f);
            if (resident != null && so.SlotOf(resident.Id) >= 0) return true;
            return NearestReachableSlot(so, out _);
        }

        /// <summary>The free slot nearest to the resident whose approach point can be walked to; <paramref name="slot"/> is
        /// -1 when no slot is free at all (else the nearest free one when none is reachable).</summary>
        private bool NearestReachableSlot(SmartObject so, out int slot)
        {
            slot = -1;
            freeSlots.Clear();
            for (int i = 0; i < so.Slots.Length; i++)
                if (so.Slots[i] != null && so.Slots[i].OccupantId == 0) freeSlots.Add(i);
            if (freeSlots.Count == 0) return false;
            Vector3 here = transform.position;
            freeSlots.Sort((x, y) => (so.Slots[x].ApproachPosition - here).sqrMagnitude.CompareTo((so.Slots[y].ApproachPosition - here).sqrMagnitude));
            slot = freeSlots[0];
            for (int k = 0; k < freeSlots.Count; k++)
                if (CanReach(so.Slots[freeSlots[k]].ApproachPosition, 0.6f)) { slot = freeSlots[k]; return true; }
            return false;
        }
        private readonly List<int> freeSlots = new List<int>(4);

        /// <summary>True when walking to the object failed with no_path within the last <see cref="UnreachableMemoryMinutes"/>.</summary>
        public bool IsRecentlyUnreachable(int smartObjectId)
        {
            if (smartObjectId == 0) return false;
            double now = NowMinutes;
            for (int i = 0; i < unreachable.Count; i++)
                if (unreachable[i].SmartObjectId == smartObjectId && now - unreachable[i].At < UnreachableMemoryMinutes) return true;
            return false;
        }

        /// <summary>True when a walk to a point within 3 m of <paramref name="position"/> failed with no_path recently.</summary>
        public bool IsRecentlyUnreachable(Vector3 position)
        {
            double now = NowMinutes;
            for (int i = 0; i < unreachable.Count; i++)
            {
                UnreachableMemo m = unreachable[i];
                if (m.SmartObjectId != 0 || now - m.At >= UnreachableMemoryMinutes) continue;
                Vector3 d = m.Position - position;
                d.y = 0f;
                if (d.sqrMagnitude < 9f) return true;
            }
            return false;
        }

        private void OnNoPath(ActionItem item)
        {
            consecutiveNoPath++;
            if (item != null)
            {
                ActionRequest r = item.Request;
                var memo = new UnreachableMemo { At = NowMinutes };
                bool keep = true;
                switch (r.Kind)
                {
                    case ActionKind.UseObject: memo.SmartObjectId = r.SmartObjectId; keep = r.SmartObjectId != 0; break;
                    case ActionKind.GoTo: memo.Position = r.Position; break;
                    case ActionKind.GoHome: memo.Position = resident.HomePosition; break;
                    default: keep = false; break;
                }
                if (keep)
                {
                    if (unreachable.Count >= UnreachableMemoryCapacity) unreachable.RemoveAt(0);
                    unreachable.Add(memo);
                }
            }
            if (consecutiveNoPath >= IslandCheckFailures) LeaveIslandIfStranded();
        }

        /// <summary>
        /// A neighbour that cannot walk to the street (it stands on a NavMesh patch cut off from it, e.g. after being snapped
        /// onto one) would fail every action forever: put it back on the nearest pavement point connected to the street.
        /// Returns true when it was moved.
        /// </summary>
        public bool LeaveIslandIfStranded()
        {
            consecutiveNoPath = 0;
            if (resident == null || resident.IsHousehold || resident.IsAway || root == null) return false;
            if (phase == Phase.InSlot || phase == Phase.Aligning || phase == Phase.Exiting) return false;
            if (svc.Home != null && svc.Home.IsInside(transform.position)) return false;
            Vector3 street;
            if (!root.TryStreetPoint(out street)) return false;
            Vector3 from = ReachOrigin();
            if (!NavReach.TrySnap(from, out _) || NavReach.IsReachable(from, street, 0f)) return false;
            Vector3 point;
            if (!root.TryRecoveryPoint(transform.position, 80f, out point)) return false;
            HLLog.Info("Residents: " + resident.FullName + " stood on NavMesh cut off from the street at " + transform.position + "; moved to " + point);
            StopNav();
            transform.position = point;
            EnableNavAt(point);
            lastPosition = transform.position;
            unreachable.Clear();
            return true;
        }

        private void Fail(string reason)
        {
            if (resident == null) return;
            if (reason == FailReasons.NoPath) OnNoPath(resident.CurrentAction);
            if (slotItem != null && usedObject != null) usedObject.ReleaseSlot(resident.Id);
            usedObject = null;
            slotIndex = -1;
            slotItem = null;
            phase = Phase.Idle;
            if (resident.CurrentAction != null) resident.FailCurrentAction(reason);
            tracked = null;
            endPending = false;
        }

        // ------------------------------------------------------------------ facing and animation

        private void TickFacing(float dt)
        {
            if (!hasFaceTarget || dt <= 0f) return;
            if (phase == Phase.Walking || phase == Phase.ConversationSpot || measuredSpeed > 0.15f) return;
            if (phase == Phase.InSlot || phase == Phase.Aligning || phase == Phase.Exiting) { hasFaceTarget = false; return; }
            Vector3 dir = faceTarget - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) { hasFaceTarget = false; return; }
            Quaternion want = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, FaceDegreesPerSecond * dt);
            if (Quaternion.Angle(transform.rotation, want) < 1.5f) hasFaceTarget = false;
        }

        private void Animate(float dt)
        {
            if (driver == null) return;
            float speed = measuredSpeed;
            AnimKey key;
            if (phase == Phase.Exiting)
            {
                key = exitStage == 0 ? exitKey : AnimKey.Locomotion;
                if (exitStage == 1) speed = Mathf.Max(speed, 0f);
            }
            else if ((phase == Phase.InSlot || phase == Phase.Aligning) && slotPosture != Posture.Standing)
            {
                if (slotPosture == Posture.Lying) key = AnimKey.Lie;
                else
                {
                    bool talking = (GestureActive && gestureKey == AnimKey.Talk) || resident.ConversationId != 0
                        || (tracked != null && tracked.Anim == ResidentAnim.Talk);
                    key = talking ? AnimKey.SitTalk : AnimKey.SitIdle;
                }
                speed = 0f;
            }
            else if (speed > 0.12f && phase != Phase.InSlot)
            {
                key = AnimKey.Locomotion;
            }
            else if (GestureActive)
            {
                key = gestureKey;
            }
            else if (tracked != null && tracked.State == ActionState.Performing && tracked.Request.Kind != ActionKind.Social)
            {
                key = KeyFor(tracked.Anim, tracked.Request.InteractionId);
                if (key == AnimKey.Locomotion && usedObject != null && usedObject.Kind == SmartObjectKind.TramShelter) key = AnimKey.IdleAlt;
            }
            else
            {
                key = AnimKey.Locomotion;
                if (resident.HasTrait(Trait.Grumpy) && phase == Phase.Idle && Hash01(resident.Id, 5) > 0.5f) key = AnimKey.IdleAlt;
            }

            if (key != AnimKey.Locomotion) speed = 0f;
            float normalized = walkSpeed > 0.01f ? speed / walkSpeed : 0f;
            float natural = driver.NaturalWalkSpeed;
            float moveMul = speed > 0.05f && natural > 0.01f ? Mathf.Clamp(walkSpeed / natural, 0.7f, 1.6f) : 1f;
            driver.Request(key, normalized, moveMul, dt);
        }

        private static AnimKey KeyFor(ResidentAnim anim, string interactionId)
        {
            switch (anim)
            {
                case ResidentAnim.Talk: return AnimKey.Talk;
                case ResidentAnim.Use: return interactionId == InteractionIds.WaterPlant ? AnimKey.Water : AnimKey.Use;
                case ResidentAnim.Eat: return AnimKey.Eat;
                case ResidentAnim.Wave: return AnimKey.Wave;
                default: return AnimKey.Locomotion; // Idle, Walk; Sit/Lie only apply in a slot with that posture
            }
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
