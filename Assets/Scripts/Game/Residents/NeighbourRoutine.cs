using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Residents
{
    /// <summary>
    /// Daily life of a neighbour (spec 5.2, AC10). Each game day a neighbour gets a wake-up hour, a bedtime and sometimes a
    /// midday break at home. Outside those hours they come out of their own door (or step off a tram), and whenever Core's
    /// autonomy leaves them idle for a few minutes the routine queues something to do with <see cref="ActionSource.Routine"/>:
    /// a stroll along the pavement, a bench, waiting under a tram shelter, coffee at a café table or a chat with someone
    /// nearby; on hot afternoons it prefers shade. At bedtime (or for the break) it queues GoHome; on arrival the neighbour
    /// becomes away and is hidden until the next appearance. Disabled for household members.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NeighbourRoutine : MonoBehaviour
    {
        private const float DecisionMinutes = 1f;
        /// <summary>
        /// How far along the street (metres from the own door) a neighbour's day stays. Walking covers only ~1.3 m per game
        /// minute (1 game minute = 1 real second), so the way home from the edge of the band is already over an hour.
        /// </summary>
        private const float LiveBandMetres = 80f;
        /// <summary>Longest stroll (metres along the street); on hot sunny days strolls are short hops between shade.</summary>
        private const float StrollMaxMetres = 60f;
        private const float HotStrollMaxMetres = 35f;
        private const int MaxGoHomeAttempts = 3;

        private IResident resident;
        private ResidentServices svc;
        private ResidentView view;
        private ResidentsRoot root;
        private System.Random rng;

        private int scheduleDay = -1;
        private float wakeHour;
        private float bedHour;
        private bool hasBreak;
        private float breakStart;
        private float breakEnd;

        private float sinceDecision;
        private float idleMinutes;
        private float idleGrace = 2f;
        /// <summary>Heat comfort below which a neighbour on a hot day stops strolling and cools off in the shade.</summary>
        private const float OverheatedHeat = 35f;
        /// <summary>
        /// Heat comfort below which a neighbour on a hot day drops what they are doing (unless it already brings relief) and
        /// gets an ice cream or goes home for a cool-down break. 20 is below the "Overheated" moodlet threshold (25).
        /// </summary>
        private const float HeatBreakHeat = 20f;
        /// <summary>Walking is ~1.3 m per game minute, so only a nearby home is worth a cool-down walk before an ice cream.</summary>
        private const float HeatBreakHomeRange = 60f;
        /// <summary>Range (metres) searched for an ice cream when overheated.</summary>
        private const float IceCreamRange = 100f;
        /// <summary>A shaded seat counts as relief only once the neighbour is this close to it (metres).</summary>
        private const float ShadeReliefReach = 40f;
        /// <summary>Spec 5.1 / Balance.HeatShadeHotAboveC: above this temperature shade gives only +0.15/min.</summary>
        private const float ShadeHelpsUpToC = 30f;
        /// <summary>Range (metres) searched for a door to duck into (a cool stairwell or shop) when overheated far from home.</summary>
        private const float DuckInRange = 45f;
        private bool duckingIn;
        private Vector3 duckDoor;
        private Vector3 homeDoor;
        private bool hasHomeDoor;
        private float awayMinutes;
        private float minAwayMinutes;
        private float visitMinutes;
        private float visitLength;
        private int goHomeAttempts;
        private Vector3 homeForward = Vector3.forward;
        private float homeS = -1f;

        /// <summary>Hour the neighbour comes out today.</summary>
        public float WakeHour { get { return wakeHour; } }
        /// <summary>Hour the neighbour goes home today.</summary>
        public float BedHour { get { return bedHour; } }

        /// <summary>Binds the routine. Called by <see cref="ResidentView.Initialize"/> for neighbours.</summary>
        public void Initialize(IResident target, ResidentServices services, ResidentView ownerView, ResidentsRoot owner)
        {
            resident = target;
            svc = services;
            view = ownerView;
            root = owner;
            int seed = services.Simulation != null ? services.Simulation.Seed : 12345;
            rng = new System.Random(unchecked(seed * 31 + target.Id * 7919));
            scheduleDay = -1;
            idleGrace = 1f + (float)rng.NextDouble() * 4f;
        }

        /// <summary>Sets the neighbour's own door (pavement point and outward direction). Called by <see cref="ResidentsRoot"/>.</summary>
        public void SetHome(Vector3 doorPoint, Vector3 outward)
        {
            if (outward.sqrMagnitude > 0.0001f) homeForward = outward.normalized;
            SidewalkPoint near = svc != null && svc.World != null ? svc.World.NearestSidewalkPoint(doorPoint) : null;
            homeS = near != null ? near.S : -1f;
            homeDoor = doorPoint;
            hasHomeDoor = true;
        }

        /// <summary>Makes the neighbour stay in for <paramref name="minutes"/> game minutes before the next appearance (new-game stagger).</summary>
        public void HoldInside(float minutes)
        {
            awayMinutes = 0f;
            minAwayMinutes = Mathf.Max(0f, minutes);
        }

        // ------------------------------------------------------------------ schedule

        private void EnsureSchedule()
        {
            int day = svc.Clock != null ? svc.Clock.Day : 1;
            if (day == scheduleDay) return;
            scheduleDay = day;
            var dayRng = new System.Random(unchecked((svc.Simulation != null ? svc.Simulation.Seed : 12345) ^ (resident.Id * 104729) ^ (day * 7907)));
            bool owl = resident.HasTrait(Trait.NightOwl);
            wakeHour = 6.0f + (float)dayRng.NextDouble() * 3.0f + (owl ? 1.5f : 0f);
            bedHour = Mathf.Min(LatestBedHour, 20.5f + (float)dayRng.NextDouble() * 2.0f + (owl ? 1.25f : 0f));
            hasBreak = dayRng.NextDouble() < 0.45;
            breakStart = 11.5f + (float)dayRng.NextDouble() * 4f;
            breakEnd = breakStart + 1f + (float)dayRng.NextDouble() * 1.5f;
        }

        private const float DuckInArrivedMetres = GameConstants.NavSnapDistance + 0.5f; // doors may sit up to NavSnapDistance off the NavMesh

        private bool HasDuckInWalk()
        {
            IReadOnlyList<ActionItem> queue = resident.Queue;
            for (int i = 0; i < queue.Count; i++) if (IsDuckInWalk(queue[i])) return true;
            return false;
        }

        private bool IsDuckInWalk(ActionItem item)
        {
            return duckingIn && item != null && item.Request.Kind == ActionKind.GoTo && (item.Request.Position - duckDoor).sqrMagnitude < 0.01f;
        }

        private bool ShouldBeHome(float hour)
        {
            if (hour < wakeHour || hour >= bedHour) return true;
            return hasBreak && hour >= breakStart && hour < breakEnd;
        }

        // ------------------------------------------------------------------ loop

        private void Update()
        {
            if (resident == null || resident.IsHousehold) return;
            sinceDecision += Time.deltaTime; // game minutes
            if (sinceDecision < DecisionMinutes) return;
            float elapsed = sinceDecision;
            sinceDecision = 0f;
            Decide(elapsed);
        }

        private void Decide(float elapsed)
        {
            EnsureSchedule();
            float hour = svc.HourOfDay;
            bool wantHome = ShouldBeHome(hour);

            if (resident.IsAway)
            {
                if (view.IsVisible) view.SetVisible(false);
                awayMinutes += elapsed;
                if (!wantHome && awayMinutes >= minAwayMinutes) ComeOut(hour);
                return;
            }
            if (!view.IsVisible) view.SetVisible(true);

            if (duckingIn)
            {
                // the cool-down break (wantHome) is spent indoors behind that door: let the short walk there finish
                Vector3 offset = duckDoor - transform.position;
                offset.y = 0f;
                if (offset.magnitude <= DuckInArrivedMetres) { duckingIn = false; GoAwayNow(false); return; }
                if (!HasDuckInWalk()) duckingIn = false; // the walk ended elsewhere (no path, stuck, cancelled): go home instead
                else if (wantHome) return;
            }

            if (wantHome) { HeadHome(hour); return; }

            if (resident.Posture != Posture.Standing && resident.CurrentAction == null) return; // still standing up
            bool inFlat = svc.Home != null && svc.Home.IsInside(transform.position);
            bool idle = resident.CurrentAction == null && resident.Queue.Count == 0 && resident.ConversationId == 0;

            if (inFlat)
            {
                visitMinutes += elapsed;
                if (idle && visitMinutes >= visitLength)
                {
                    if (resident.Enqueue(ActionRequest.GoOutside(ActionSource.Routine)) != null) visitMinutes = 0f;
                }
                return;
            }
            visitMinutes = 0f;
            if (visitLength <= 0f) visitLength = 60f + (float)rng.NextDouble() * 90f;

            if (resident.ConversationId == 0 && Overheated(HeatBreakHeat) && hour > 9f && hour < bedHour - 2f && !HeadingForRelief())
            {
                // spec 5.1: above 30 C shade barely helps (+0.15/min) while the sun costs ~1/min, so an overheated neighbour
                // stops whatever they (or autonomy) were doing - a walk in the sun can take hours at ~1.3 m per game minute -
                // and gets an ice cream (+25) or goes indoors for a cool-down break (+1/min). Player-directed actions stay.
                ActionItem current = resident.CurrentAction;
                if (current == null || current.Request.Source != ActionSource.Player)
                {
                    if (resident.Queue.Count > 0) resident.ClearQueue();
                    SeekHeatRelief(hour);
                    idleMinutes = 0f;
                    return;
                }
            }

            if (!idle) { idleMinutes = 0f; return; }
            idleMinutes += elapsed;
            if (idleMinutes < idleGrace) return;
            idleMinutes = 0f;
            idleGrace = 1.5f + (float)rng.NextDouble() * 5f;

            if (resident.GetNeed(NeedType.Energy) < 20f && hour > 10f && hour < bedHour - 2f)
            {
                // tired in the middle of the day: go home for a nap break
                hasBreak = true;
                breakStart = hour;
                breakEnd = hour + 1.5f;
                HeadHome(hour);
                return;
            }
            if (CoolingOffInShade())
            {
                // overheated and already in the shade: stay and cool down instead of walking back into the sun
                idleGrace = 15f + (float)rng.NextDouble() * 10f;
                return;
            }
            PickActivity(hour);
        }

        /// <summary>
        /// A cool-down break indoors (+1/min, like the midday nap): at home when it is close, else in the nearest stairwell or
        /// shop; failing both an ice cream (+25) nearby, then any door closer than the own one, else the walk home.
        /// </summary>
        private void SeekHeatRelief(float hour)
        {
            bool homeNear = hasHomeDoor && Vector3.Distance(transform.position, homeDoor) <= HeatBreakHomeRange;
            if (!homeNear)
            {
                if (TryDuckIn(DuckInRange, hour)) return;
                if (TryUse(SmartObjectKind.CafeTable, InteractionIds.IceCream, IceCreamRange, true, false)) return;
                // any reachable door that is closer than the own one beats a long walk home in the sun (playtest: 60-110 min)
                float homeDistance = hasHomeDoor ? Vector3.Distance(transform.position, homeDoor) : float.MaxValue;
                if (homeDistance > DuckInRange && TryDuckIn(CloserDoorRange(homeDistance), hour)) return;
            }
            StartBreak(hour);
            HeadHome(hour);
        }

        /// <summary>Search range for a door that is clearly (20 m) closer than the own one, so the choice does not flip-flop.</summary>
        private static float CloserDoorRange(float homeDistance) { return Mathf.Min(homeDistance - 20f, 400f); }

        /// <summary>
        /// The walk home is relief when home is close or no reachable door is clearly closer; otherwise a long walk home in
        /// the sun (playtest: 110+ game min below heat 20) is replaced by ducking into the nearer door.
        /// </summary>
        private bool HomeIsBestShelter()
        {
            if (!hasHomeDoor || root == null) return true;
            float homeDistance = Vector3.Distance(transform.position, homeDoor);
            if (homeDistance <= HeatBreakHomeRange) return true;
            Vector3 door;
            return !root.TryDoorNear(transform.position, CloserDoorRange(homeDistance), out door);
        }

        private bool TryDuckIn(float range, float hour)
        {
            Vector3 door;
            if (root == null || !root.TryDoorNear(transform.position, range, out door)) return false;
            if (resident.Enqueue(ActionRequest.GoTo(door, ActionSource.Routine)) == null) return false;
            StartBreak(hour);
            duckingIn = true;
            duckDoor = door;
            return true;
        }

        private void StartBreak(float hour)
        {
            hasBreak = true;
            breakStart = hour;
            breakEnd = hour + 1.25f;
        }

        /// <summary>True when the current or a queued action already brings heat relief (home, ice cream, a shaded seat close by).</summary>
        private bool HeadingForRelief()
        {
            IReadOnlyList<ActionItem> queue = resident.Queue; // includes the current action
            for (int i = 0; i < queue.Count; i++) if (BringsRelief(queue[i])) return true;
            return false;
        }

        private bool BringsRelief(ActionItem item)
        {
            if (item == null) return false;
            if (IsDuckInWalk(item)) return true;
            if (item.Request.Kind == ActionKind.GoHome) return HomeIsBestShelter();
            if (item.Request.Kind != ActionKind.UseObject) return false;
            if (item.Request.InteractionId == InteractionIds.IceCream) return true;
            SmartObject so = svc.SmartObjects != null ? svc.SmartObjects.Get(item.Request.SmartObjectId) : null;
            if (so == null || so.Exposure == SunExposure.Sun) return false;
            // above 30 C shade barely helps (spec 5.1: +0.15/min against ~1/min in the sun), so an overheated neighbour
            // must not sit there for hours: only indoors or an ice cream count as relief then
            if (svc.TemperatureC > ShadeHelpsUpToC) return false;
            return item.State == ActionState.Performing || Vector3.Distance(transform.position, so.Position) <= ShadeReliefReach;
        }

        /// <summary>True when the neighbour is hot (heat comfort low on a hot sunny day) and stands in outdoor shade.</summary>
        private bool CoolingOffInShade()
        {
            if (svc.Heat == null || !Overheated(OverheatedHeat)) return false;
            return svc.Heat.SampleOutdoor(transform.position + Vector3.up * GameConstants.ChestHeight) != SunExposure.Sun;
        }

        /// <summary>True on a hot sunny day when heat comfort is below <paramref name="threshold"/>.</summary>
        private bool Overheated(float threshold)
        {
            if (svc.Weather == null || !svc.Weather.IsSunUp || svc.TemperatureC <= 27f) return false;
            return resident.GetNeed(NeedType.Heat) < threshold;
        }

        // ------------------------------------------------------------------ going home and coming out

        /// <summary>Latest hour a neighbour starts for home (night owls included); with the 30 min grace and a walk of up to
        /// ~70 game minutes inside the 80 m band they are in before 01:00 (NightRoutineTests, AC10).</summary>
        public const float LatestBedHour = 23f;
        /// <summary>After this hour (past midnight) a neighbour still walking home slips in where they are.</summary>
        public const float SlipAwayHour = 0.75f;

        private void HeadHome(float hour)
        {
            ActionItem current = resident.CurrentAction;
            IReadOnlyList<ActionItem> queue = resident.Queue;
            bool goingHome = current != null && current.Request.Kind == ActionKind.GoHome;
            for (int i = 0; !goingHome && i < queue.Count; i++) if (queue[i].Request.Kind == ActionKind.GoHome) goingHome = true;
            if (goingHome)
            {
                // AC10 (integration after review 1): a long walk home must not drag on into the small hours; past
                // SlipAwayHour the neighbour slips in where they are, as for an unreachable door
                if (hour < wakeHour && hour >= SlipAwayHour && (current == null || current.Request.Source != ActionSource.Player)) GoAwayNow(true);
                return;
            }

            float late = hour >= bedHour ? hour - bedHour : (hour < wakeHour ? 1f : 0f);
            if (current != null || queue.Count > 0 || resident.ConversationId != 0)
            {
                // let what they are doing finish, unless it is getting late
                if (late < 0.5f && !(hasBreak && hour >= breakStart + 0.75f && hour < breakEnd)) return;
                if (current != null && current.Request.Source == ActionSource.Player) return;
                if (resident.ConversationId != 0 && svc.Conversations != null) svc.Conversations.Leave(resident.Id);
                resident.ClearQueue();
            }

            ResidentAgent agent = Agent;
            bool homeReachable = resident.HomePosition.sqrMagnitude >= 1e-6f
                && (agent == null || agent.CanReach(resident.HomePosition) || (agent.LeaveIslandIfStranded() && agent.CanReach(resident.HomePosition)));
            if (!homeReachable || goHomeAttempts >= MaxGoHomeAttempts)
            {
                // no reachable door: slip away where they are (they are behind a corner or far from the camera most times)
                GoAwayNow(true);
                return;
            }
            if (resident.Enqueue(ActionRequest.GoHome(ActionSource.Routine)) != null) goHomeAttempts++;
        }

        /// <summary>The agent reached the neighbour's own door with GoHome: the neighbour goes in.</summary>
        public void OnArrivedHome()
        {
            GoAwayNow(false);
        }

        private void GoAwayNow(bool forced)
        {
            goHomeAttempts = 0;
            resident.ClearQueue();
            resident.SetAway(true);
            if (root != null) root.SyncVisibility(view);
            awayMinutes = 0f;
            float hour = svc.HourOfDay;
            // daytime trips home (break, autonomy) last a while; at night the schedule decides
            minAwayMinutes = ShouldBeHome(hour) ? 0f : 45f + (float)rng.NextDouble() * 75f;
            if (forced) HLLog.Info("Residents: " + resident.FullName + " went in without reaching the door (no path)");
        }

        private void ComeOut(float hour)
        {
            Vector3 point = resident.HomePosition;
            Vector3 forward = homeForward;
            bool tram = hour > 6.5f && hour < 21f && rng.NextDouble() < 0.22 && root != null && root.TryTramStopNear(resident.HomePosition, rng.NextDouble(), out point, out forward);
            if (!tram)
            {
                if (resident.HomePosition.sqrMagnitude < 1e-6f) return;
                point = resident.HomePosition;
                forward = homeForward;
            }
            resident.ClearQueue();
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            view.Agent.PlaceAt(point, yaw);
            resident.SetAway(false);
            if (root != null) root.SyncVisibility(view);
            idleMinutes = 0f;
            idleGrace = 0.5f + (float)rng.NextDouble() * 2f;
            goHomeAttempts = 0;
        }

        // ------------------------------------------------------------------ day activities

        private void PickActivity(float hour)
        {
            float heat = resident.GetNeed(NeedType.Heat);
            bool wantShade = svc.TemperatureC > 27f && heat < 60f && svc.Weather != null && svc.Weather.IsSunUp;
            float wStroll = 35f;
            float wBench = hour >= 7f && hour < 22f ? 20f : 0f;
            float wShelter = 10f;
            float wCafe = hour >= 8f && hour < 20f ? 14f : 0f;
            float wChat = 16f;
            if (resident.GetNeed(NeedType.Comfort) < 50f) wBench *= 2f;
            if (resident.GetNeed(NeedType.Hunger) < 50f || resident.HasTrait(Trait.Foodie)) wCafe *= 2f;
            if (resident.GetNeed(NeedType.Social) < 50f || resident.HasTrait(Trait.Chatty)) wChat *= 2f;
            if (resident.HasTrait(Trait.Shy)) wChat *= 0.4f;
            if (resident.HasTrait(Trait.Sporty)) wStroll *= 1.6f;
            if (wantShade) { wShelter *= 3f; wBench *= 1.5f; }
            if (wantShade && heat < OverheatedHeat) { wStroll *= 0.4f; wShelter *= 2f; wBench *= 2f; } // seek shade first

            float total = wStroll + wBench + wShelter + wCafe + wChat;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                float r = (float)rng.NextDouble() * total;
                bool done;
                if ((r -= wStroll) < 0f) done = TryStroll(wantShade);
                else if ((r -= wBench) < 0f) done = TryUse(SmartObjectKind.Bench, InteractionIds.SitBench, 70f, wantShade, true);
                else if ((r -= wShelter) < 0f) done = TryUse(SmartObjectKind.TramShelter, InteractionIds.WaitShelter, 90f, wantShade, true);
                else if ((r -= wCafe) < 0f)
                {
                    string interaction = svc.TemperatureC > 28f && rng.NextDouble() < 0.4 ? InteractionIds.IceCream : InteractionIds.CoffeePastry;
                    done = TryUse(SmartObjectKind.CafeTable, interaction, 90f, wantShade, true)
                        || TryUse(SmartObjectKind.CafeTable, InteractionIds.CoffeePastry, 90f, wantShade, true);
                }
                else done = TryChat();
                if (done) return;
            }
            if (TryStroll(wantShade)) return;
            // nothing reachable at all: the neighbour may stand on a NavMesh patch cut off from the street
            ResidentAgent agent = Agent;
            if (agent != null) agent.LeaveIslandIfStranded();
        }

        /// <summary>Queues the nearest free <paramref name="kind"/> within <paramref name="range"/> (shaded ones first when
        /// <paramref name="wantShade"/>); <paramref name="keepNearHome"/> also keeps it within the live band of the own door.</summary>
        private bool TryUse(SmartObjectKind kind, string interactionId, float range, bool wantShade, bool keepNearHome)
        {
            if (svc.SmartObjects == null) return false;
            IReadOnlyList<SmartObject> all = svc.SmartObjects.All;
            Vector3 here = transform.position;
            ResidentAgent agent = Agent;
            useCandidates.Clear();
            for (int i = 0; i < all.Count; i++)
            {
                SmartObject so = all[i];
                if (so == null || so.Kind != kind || so.RoomId >= 0) continue;
                if (!so.Offers(interactionId) || !so.IsAvailable(interactionId)) continue;
                if (so.Slots.Length > 0 && so.FreeSlotCount == 0) continue;
                float d = Vector3.Distance(here, so.Position);
                if (d > range) continue;
                if (keepNearHome && hasHomeDoor && Vector3.Distance(homeDoor, so.Position) > LiveBandMetres) continue;
                if (agent != null && agent.IsRecentlyUnreachable(so.Id)) continue; // failed with no_path within the hour
                float score = d + (float)rng.NextDouble() * 25f;
                if (wantShade && so.Exposure == SunExposure.Sun) score += 80f;
                useCandidates.Add(new KeyValuePair<float, SmartObject>(score, so));
            }
            if (useCandidates.Count == 0) return false;
            useCandidates.Sort((x, y) => x.Key.CompareTo(y.Key));
            // best score first, but only a seat/table the neighbour can actually walk to from here (never a no_path retry loop)
            for (int i = 0; i < useCandidates.Count && i < MaxReachChecks; i++)
            {
                SmartObject so = useCandidates[i].Value;
                if (agent != null && !agent.CanReachObject(so)) continue;
                useCandidates.Clear();
                return resident.Enqueue(ActionRequest.Use(so.Id, interactionId, ActionSource.Routine)) != null;
            }
            useCandidates.Clear();
            return false;
        }
        private readonly List<KeyValuePair<float, SmartObject>> useCandidates = new List<KeyValuePair<float, SmartObject>>();
        /// <summary>Path queries per routine pick (each is cached by <see cref="NavReach"/>).</summary>
        private const int MaxReachChecks = 6;

        private ResidentAgent Agent { get { return view != null ? view.Agent : null; } }

        private bool TryStroll(bool wantShade)
        {
            if (svc.World == null) return false;
            IReadOnlyList<SidewalkPoint> points = svc.World.SidewalkPoints;
            if (points == null || points.Count == 0) return false;
            SidewalkPoint near = svc.World.NearestSidewalkPoint(transform.position);
            float currentS = near != null ? near.S : 0f;
            StreetSide side = near != null ? near.Side : StreetSide.East;
            float centre = homeS >= 0f ? homeS : currentS;

            SidewalkPoint pick = null;
            ResidentAgent agent = Agent;
            int reachChecks = 0;
            for (int attempt = 0; attempt < 20; attempt++)
            {
                SidewalkPoint p = points[rng.Next(points.Count)];
                if (p == null) continue;
                float ds = Mathf.Abs(p.S - currentS);
                float maxStroll = wantShade ? HotStrollMaxMetres : StrollMaxMetres;
                if (ds < 15f || ds > maxStroll) continue; // short hops between shade on hot days
                if (Vector3.Distance(p.Position, transform.position) > maxStroll + 10f) continue; // e.g. far from the pavement
                if (Mathf.Abs(p.S - centre) > LiveBandMetres) continue;
                if (p.Side != side && rng.NextDouble() < 0.8) continue;
                if (wantShade && svc.Heat != null && attempt < 10 &&
                    svc.Heat.SampleOutdoor(p.Position + Vector3.up * GameConstants.ChestHeight) == SunExposure.Sun) continue;
                if (agent != null)
                {
                    // only pavement the neighbour can walk to from where it stands (some points are off the baked NavMesh or
                    // on patches cut off from the street) and none that already failed with no_path within the hour
                    if (agent.IsRecentlyUnreachable(p.Position)) continue;
                    if (reachChecks >= MaxReachChecks) break;
                    reachChecks++;
                    if (!agent.CanReach(p.Position)) continue;
                }
                pick = p;
                break;
            }
            if (pick == null) return false;
            return resident.Enqueue(ActionRequest.GoTo(pick.Position, ActionSource.Routine)) != null;
        }

        private bool TryChat()
        {
            if (root == null || svc.Conversations == null) return false;
            IReadOnlyList<IResidentView> views = root.All;
            Vector3 here = transform.position;
            IResident best = null;
            float bestDistance = 25f;
            for (int i = 0; i < views.Count; i++)
            {
                var other = views[i] as ResidentView;
                if (other == null || other == view || !other.IsVisible || other.Resident == null) continue;
                IResident r = other.Resident;
                if (r.IsAway || r.IsAsleep) continue;
                ActionItem current = r.CurrentAction;
                if (current != null && current.Request.Source == ActionSource.Player) continue;
                if (r.ConversationId == 0 && current != null && current.State == ActionState.Performing) continue;
                float d = Vector3.Distance(here, other.Root.position);
                if (d < bestDistance) { bestDistance = d; best = r; }
            }
            if (best == null) return false;
            return resident.Enqueue(ActionRequest.Talk(best.Id, SocialKind.Chat, ActionSource.Routine)) != null;
        }
    }
}
