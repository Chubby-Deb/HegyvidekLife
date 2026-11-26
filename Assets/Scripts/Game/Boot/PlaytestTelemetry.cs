using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Boot
{
    /// <summary>Per-resident numbers of a playtest run (JsonUtility-friendly).</summary>
    [Serializable]
    public sealed class ResidentTelemetry
    {
        /// <summary>Resident id.</summary>
        public int Id;
        /// <summary>Full name.</summary>
        public string Name;
        /// <summary>Household member.</summary>
        public bool IsHousehold;
        /// <summary>Need names in the order of the arrays below.</summary>
        public string[] NeedNames;
        /// <summary>Lowest value seen per need.</summary>
        public float[] NeedMin;
        /// <summary>Highest value seen per need.</summary>
        public float[] NeedMax;
        /// <summary>Value per need at the end of the run.</summary>
        public float[] NeedEnd;
        /// <summary>Lowest mood seen.</summary>
        public float MoodMin;
        /// <summary>Highest mood seen.</summary>
        public float MoodMax;
        /// <summary>Game minutes outdoors in the sun.</summary>
        public float MinutesInSun;
        /// <summary>Game minutes outdoors in the shade.</summary>
        public float MinutesInShade;
        /// <summary>Game minutes indoors.</summary>
        public float MinutesIndoors;
        /// <summary>Game minutes away (neighbour inside their own building).</summary>
        public float MinutesAway;
        /// <summary>Metres walked (sum of position changes while present).</summary>
        public float MetresWalked;
        /// <summary>Conversations started or joined.</summary>
        public int Conversations;
        /// <summary>Lines spoken.</summary>
        public int LinesSpoken;
        /// <summary>Actions that became current.</summary>
        public int ActionsStarted;
        /// <summary>Actions completed.</summary>
        public int ActionsCompleted;
        /// <summary>Actions failed (any reason).</summary>
        public int ActionsFailed;
        /// <summary>Actions cancelled.</summary>
        public int ActionsCancelled;
        /// <summary>Failures with reason "stuck".</summary>
        public int StuckFailures;
        /// <summary>Failures with reason "no_path".</summary>
        public int NoPathFailures;
        /// <summary>Longest time one action stayed in state Moving, in game minutes (a large value hints at a stuck agent).</summary>
        public float LongestMovingMinutes;
        /// <summary>Labels of completed actions with counts, e.g. "Sleep x2".</summary>
        public string[] CompletedActions;
        /// <summary>Failure reasons with counts, e.g. "occupied x1".</summary>
        public string[] FailureReasons;
        /// <summary>Where "no_path" failures pointed, with counts, e.g. "Bench #12 x2", "GoTo (12.3, 0.1, -40.0) x1".</summary>
        public string[] NoPathTargets;

        /// <summary>Game minutes with heat comfort below <see cref="PlaytestTelemetry.HeatLowThreshold"/>.</summary>
        public float HeatLowMinutes;
        /// <summary>Longest unbroken stretch (game minutes) with heat comfort below the threshold: a large value means heat never recovers.</summary>
        public float LongestHeatLowMinutes;
        /// <summary>The action behind <see cref="LongestMovingMinutes"/>: label, source and straight-line distance when it started moving.</summary>
        public string LongestMovingAction;
        /// <summary>Game minutes spent moving, per action label and source, e.g. "Go here (Routine) 120 min".</summary>
        public string[] MovingMinutesByAction;
        /// <summary>
        /// Night check (AC10): state at the first 23:00 the run reaches. -1 = the run never reached 23:00, 1 = away (at
        /// home behind the door), 0 = still out on the street, with <see cref="DistanceToNearestDoorAt23"/>.
        /// </summary>
        public int AwayAt23 = -1;
        /// <summary>Metres to the nearest building door at 23:00 when still out (-1 when away, not reached or unknown; the contracts do not expose a neighbour's own door).</summary>
        public float DistanceToNearestDoorAt23 = -1f;

        [NonSerialized] internal Vector3 LastPosition;
        [NonSerialized] internal bool HasLastPosition;
        [NonSerialized] internal float CurrentMovingMinutes;
        [NonSerialized] internal float CurrentHeatLowMinutes;
        [NonSerialized] internal ActionItem CurrentMovingItem;
        [NonSerialized] internal string CurrentMovingDescription;
        [NonSerialized] internal readonly Dictionary<string, float> MovingByAction = new Dictionary<string, float>();
        [NonSerialized] internal readonly Dictionary<string, int> CompletedCounts = new Dictionary<string, int>();
        [NonSerialized] internal readonly Dictionary<string, int> FailureCounts = new Dictionary<string, int>();
        [NonSerialized] internal readonly Dictionary<string, int> NoPathCounts = new Dictionary<string, int>();
    }

    /// <summary>The whole playtest report written to Logs/playtest.json (spec 3).</summary>
    [Serializable]
    public sealed class PlaytestReport
    {
        /// <summary>Real start time, ISO 8601.</summary>
        public string StartedAt;
        /// <summary>Real end time, ISO 8601.</summary>
        public string FinishedAt;
        /// <summary>Seed of the game.</summary>
        public int Seed;
        /// <summary>Real seconds recorded.</summary>
        public float RealSeconds;
        /// <summary>Game minutes recorded.</summary>
        public float GameMinutes;
        /// <summary>Clock at the start ("Day 1 08:00").</summary>
        public string StartClock;
        /// <summary>Clock at the end.</summary>
        public string EndClock;
        /// <summary>Player-loop iterations while recording (in a batch-mode test run nothing is drawn).</summary>
        public int Frames;
        /// <summary>
        /// Player-loop iterations / real seconds. NOT the frame rate: in batch mode (the PlayMode playtest) the camera
        /// does not render, so this only times the simulation loop. The rendered frame rate (spec 6, AC2) is measured by
        /// the built player's perf probe (<see cref="PlayerSmokeCheck"/>, perf.json).
        /// </summary>
        public float SimLoopFps;
        /// <summary>Lowest one-second average of <see cref="SimLoopFps"/>.</summary>
        public float WorstSecondSimLoopFps;
        /// <summary>True only when the loop also rendered frames (not batch mode); false makes the two numbers above sim-only.</summary>
        public bool RenderingIncluded;
        /// <summary>Temperature range seen (°C).</summary>
        public float MinTemperature;
        /// <summary>Temperature range seen (°C).</summary>
        public float MaxTemperature;
        /// <summary>Conversations started.</summary>
        public int ConversationsStarted;
        /// <summary>Speech lines.</summary>
        public int SpeechLines;
        /// <summary>Reactions.</summary>
        public int Reactions;
        /// <summary>Thought bubbles.</summary>
        public int Thoughts;
        /// <summary>Relationship changes.</summary>
        public int RelationshipChanges;
        /// <summary>Money at the start.</summary>
        public int MoneyStart;
        /// <summary>Money at the end.</summary>
        public int MoneyEnd;
        /// <summary>Errors and exceptions logged while recording.</summary>
        public int ErrorCount;
        /// <summary>Warnings logged while recording.</summary>
        public int WarningCount;
        /// <summary>First errors (at most 50, first line only).</summary>
        public string[] Errors;
        /// <summary>First distinct warnings (at most 50, first line only).</summary>
        public string[] Warnings;
        /// <summary>Per resident.</summary>
        public ResidentTelemetry[] Residents;
        /// <summary>True when the run passed 23:00 and <see cref="ResidentTelemetry.AwayAt23"/> was recorded.</summary>
        public bool ReachedNight23;
        /// <summary>Neighbours (not household) still out on the street at 23:00; -1 when 23:00 was not reached.</summary>
        public int NeighboursOutAt23 = -1;
    }

    /// <summary>
    /// Records what happens during a playtest run (spec 3, category Playtest): per resident need minima/maxima, mood range,
    /// time in sun/shade/indoors, conversations, actions done, stuck or failed paths; plus fps and logged errors. Listens to
    /// events and samples the residents once per frame without allocating. Added to the Boot object by the Playtest test
    /// (or by hand); call <see cref="Begin"/>, run the game, then <see cref="Finish"/> and <see cref="Write"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlaytestTelemetry : MonoBehaviour
    {
        /// <summary>Heat comfort below this counts as overheated in the report (the "Overheated" moodlet starts at 25).</summary>
        public const float HeatLowThreshold = 20f;
        private const int MaxMessages = 50;

        private readonly List<ResidentTelemetry> residents = new List<ResidentTelemetry>(16);
        private readonly Dictionary<int, ResidentTelemetry> byId = new Dictionary<int, ResidentTelemetry>(16);
        private readonly List<string> errors = new List<string>(MaxMessages);
        private readonly List<string> warnings = new List<string>(MaxMessages);

        private IEventHub hub;
        private ISimulation simulation;
        private IClock clock;
        private bool recording;
        private double lastTotalMinutes;
        private double startTotalMinutes;
        private float startRealTime;
        private int frames;
        private float secondTimer;
        private int secondFrames;
        private float worstSecondFps = float.MaxValue;
        private float minTemperature = float.MaxValue;
        private float maxTemperature = float.MinValue;
        private PlaytestReport report;
        private double night23TotalMinutes;
        private bool night23Done;

        /// <summary>True between <see cref="Begin"/> and <see cref="Finish"/>.</summary>
        public bool IsRecording { get { return recording; } }

        /// <summary>The report of the last <see cref="Finish"/>, or null.</summary>
        public PlaytestReport LastReport { get { return report; } }

        /// <summary>Starts recording (resolves the services; call after the game has started).</summary>
        public void Begin()
        {
            if (recording) return;
            hub = Services.Events;
            if (!Services.TryGet(out simulation))
            {
                HLLog.Error("PlaytestTelemetry: no ISimulation registered; nothing to record");
                return;
            }
            clock = simulation.Clock;
            report = new PlaytestReport
            {
                StartedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                Seed = simulation.Seed,
                StartClock = ClockText(),
                MoneyStart = simulation.Economy.Money
            };
            errors.Clear();
            warnings.Clear();
            frames = 0;
            secondTimer = 0f;
            secondFrames = 0;
            worstSecondFps = float.MaxValue;
            minTemperature = float.MaxValue;
            maxTemperature = float.MinValue;
            startRealTime = Time.realtimeSinceStartup;
            startTotalMinutes = clock.TotalMinutes;
            lastTotalMinutes = startTotalMinutes;
            night23TotalMinutes = startTotalMinutes + Mathf.Repeat(Night23Minute - clock.MinuteOfDay, 1440f);
            night23Done = false;
            RebuildResidents();

            hub.Subscribe<GameStarted>(OnGameStarted);
            hub.Subscribe<ActionStarted>(OnActionStarted);
            hub.Subscribe<ActionEnded>(OnActionEnded);
            hub.Subscribe<ConversationStarted>(OnConversationStarted);
            hub.Subscribe<ConversationJoined>(OnConversationJoined);
            hub.Subscribe<SpeechSpoken>(OnSpeech);
            hub.Subscribe<ReactionShown>(OnReaction);
            hub.Subscribe<ThoughtShown>(OnThought);
            hub.Subscribe<RelationshipChanged>(OnRelationship);
            Application.logMessageReceived += OnLog;
            recording = true;
            HLLog.Info("playtest telemetry recording (seed " + report.Seed + ", " + residents.Count + " residents)");
        }

        /// <summary>Stops recording and fills <see cref="LastReport"/>.</summary>
        public PlaytestReport Finish()
        {
            if (!recording) return report;
            recording = false;
            Unsubscribe();
            float real = Time.realtimeSinceStartup - startRealTime;
            report.FinishedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            report.RealSeconds = real;
            report.GameMinutes = (float)(clock.TotalMinutes - startTotalMinutes);
            report.EndClock = ClockText();
            report.Frames = frames;
            report.SimLoopFps = real > 0f ? frames / real : 0f;
            report.WorstSecondSimLoopFps = worstSecondFps == float.MaxValue ? report.SimLoopFps : worstSecondFps;
            report.RenderingIncluded = !Application.isBatchMode;
            report.MinTemperature = minTemperature == float.MaxValue ? 0f : minTemperature;
            report.MaxTemperature = maxTemperature == float.MinValue ? 0f : maxTemperature;
            report.MoneyEnd = simulation.Economy.Money;
            report.Errors = errors.ToArray();
            report.Warnings = warnings.ToArray();

            for (int i = 0; i < residents.Count; i++)
            {
                ResidentTelemetry t = residents[i];
                IResident r = simulation.Residents.Get(t.Id);
                if (r != null) for (int n = 0; n < GameConstants.NeedCount; n++) t.NeedEnd[n] = r.GetNeed((NeedType)n);
                t.CompletedActions = Flatten(t.CompletedCounts);
                t.FailureReasons = Flatten(t.FailureCounts);
                t.NoPathTargets = Flatten(t.NoPathCounts);
                if (t.CurrentMovingMinutes > t.LongestMovingMinutes)
                {
                    t.LongestMovingMinutes = t.CurrentMovingMinutes;
                    t.LongestMovingAction = t.CurrentMovingDescription + " (still moving)";
                }
                t.MovingMinutesByAction = Flatten(t.MovingByAction);
            }
            report.Residents = residents.ToArray();
            return report;
        }

        /// <summary>Writes <see cref="LastReport"/> as indented JSON. Returns false (and logs) on failure.</summary>
        public bool Write(string path)
        {
            if (report == null)
            {
                HLLog.Error("PlaytestTelemetry.Write: nothing recorded");
                return false;
            }
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, JsonUtility.ToJson(report, true), new UTF8Encoding(false));
                HLLog.Info("playtest report written to " + path);
                return true;
            }
            catch (Exception e)
            {
                HLLog.Exception("writing the playtest report to " + path + " failed", e);
                return false;
            }
        }

        private void Update()
        {
            if (!recording) return;
            frames++;
            secondFrames++;
            secondTimer += Time.unscaledDeltaTime;
            if (secondTimer >= 1f)
            {
                float fps = secondFrames / secondTimer;
                if (fps < worstSecondFps) worstSecondFps = fps;
                secondTimer = 0f;
                secondFrames = 0;
            }

            float temperature = simulation.Weather.TemperatureC;
            if (temperature < minTemperature) minTemperature = temperature;
            if (temperature > maxTemperature) maxTemperature = temperature;

            double total = clock.TotalMinutes;
            float dt = (float)(total - lastTotalMinutes);
            lastTotalMinutes = total;
            if (dt < 0f) dt = 0f;

            for (int i = 0; i < residents.Count; i++)
            {
                ResidentTelemetry t = residents[i];
                IResident r = simulation.Residents.Get(t.Id);
                if (r == null) continue;
                Sample(t, r, dt);
            }
            if (!night23Done && total >= night23TotalMinutes) RecordNight23();
        }

        /// <summary>Minute of day of the night check (23:00).</summary>
        public const float Night23Minute = 23f * 60f;

        private void RecordNight23()
        {
            night23Done = true;
            report.ReachedNight23 = true;
            report.NeighboursOutAt23 = 0;
            IWorldData world;
            Services.TryGet(out world);
            for (int i = 0; i < residents.Count; i++)
            {
                ResidentTelemetry t = residents[i];
                IResident r = simulation.Residents.Get(t.Id);
                if (r == null) continue;
                t.AwayAt23 = r.IsAway ? 1 : 0;
                if (r.IsAway) continue;
                if (!t.IsHousehold) report.NeighboursOutAt23++;
                t.DistanceToNearestDoorAt23 = NearestDoorDistance(world, r);
            }
        }

        private static float NearestDoorDistance(IWorldData world, IResident r)
        {
            if (world == null || world.Buildings == null || !r.HasPosition) return -1f;
            float best = float.MaxValue;
            Vector3 p = r.Position;
            IReadOnlyList<BuildingInfo> buildings = world.Buildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                BuildingInfo b = buildings[i];
                if (b == null || !b.HasDoor) continue;
                Vector3 d = b.DoorPosition - p;
                d.y = 0f;
                float m = d.magnitude;
                if (m < best) best = m;
            }
            return best == float.MaxValue ? -1f : best;
        }

        private static void Sample(ResidentTelemetry t, IResident r, float dt)
        {
            for (int n = 0; n < GameConstants.NeedCount; n++)
            {
                float v = r.GetNeed((NeedType)n);
                if (v < t.NeedMin[n]) t.NeedMin[n] = v;
                if (v > t.NeedMax[n]) t.NeedMax[n] = v;
            }
            if (r.GetNeed(NeedType.Heat) < HeatLowThreshold)
            {
                t.HeatLowMinutes += dt;
                t.CurrentHeatLowMinutes += dt;
                if (t.CurrentHeatLowMinutes > t.LongestHeatLowMinutes) t.LongestHeatLowMinutes = t.CurrentHeatLowMinutes;
            }
            else t.CurrentHeatLowMinutes = 0f;
            float mood = r.Mood;
            if (mood < t.MoodMin) t.MoodMin = mood;
            if (mood > t.MoodMax) t.MoodMax = mood;

            if (r.IsAway)
            {
                t.MinutesAway += dt;
                t.HasLastPosition = false;
            }
            else
            {
                switch (r.Exposure)
                {
                    case SunExposure.Sun: t.MinutesInSun += dt; break;
                    case SunExposure.Shade: t.MinutesInShade += dt; break;
                    default: t.MinutesIndoors += dt; break;
                }
                if (r.HasPosition)
                {
                    Vector3 p = r.Position;
                    if (t.HasLastPosition)
                    {
                        float d = Vector3.Distance(p, t.LastPosition);
                        if (d < 20f) t.MetresWalked += d; // ignore teleports (spawn, load, routine reappearance)
                    }
                    t.LastPosition = p;
                    t.HasLastPosition = true;
                }
            }

            ActionItem current = r.CurrentAction;
            if (current != null && current.State == ActionState.Moving)
            {
                if (!ReferenceEquals(current, t.CurrentMovingItem))
                {
                    CloseMoving(t);
                    t.CurrentMovingItem = current;
                    string label = MovingKey(current);
                    float distance = r.HasPosition && current.Request.Kind == ActionKind.GoTo ? Vector3.Distance(r.Position, current.Request.Position) : -1f;
                    t.CurrentMovingDescription = distance >= 0f ? label + " from " + Mathf.RoundToInt(distance) + " m" : label;
                }
                t.CurrentMovingMinutes += dt;
                string key = MovingKey(current);
                float sum;
                t.MovingByAction.TryGetValue(key, out sum);
                t.MovingByAction[key] = sum + dt;
            }
            else
            {
                CloseMoving(t);
            }
        }

        private void RebuildResidents()
        {
            // Keep the stats of residents that survive a reload (same id); add new ones.
            IReadOnlyList<IResident> all = simulation.Residents.All;
            for (int i = 0; i < all.Count; i++)
            {
                IResident r = all[i];
                ResidentTelemetry t;
                if (byId.TryGetValue(r.Id, out t)) { t.HasLastPosition = false; continue; }
                t = new ResidentTelemetry
                {
                    Id = r.Id,
                    Name = r.FullName,
                    IsHousehold = r.IsHousehold,
                    NeedNames = new string[GameConstants.NeedCount],
                    NeedMin = new float[GameConstants.NeedCount],
                    NeedMax = new float[GameConstants.NeedCount],
                    NeedEnd = new float[GameConstants.NeedCount],
                    MoodMin = float.MaxValue,
                    MoodMax = float.MinValue
                };
                for (int n = 0; n < GameConstants.NeedCount; n++)
                {
                    t.NeedNames[n] = ((NeedType)n).ToString();
                    t.NeedMin[n] = float.MaxValue;
                    t.NeedMax[n] = float.MinValue;
                }
                residents.Add(t);
                byId[r.Id] = t;
            }
        }

        private ResidentTelemetry Find(int id)
        {
            ResidentTelemetry t;
            return byId.TryGetValue(id, out t) ? t : null;
        }

        private void OnGameStarted(GameStarted e) { RebuildResidents(); }

        /// <summary>Where a failed walk was going (M3 request 1): object kind and id, GoTo position or the resident's home.</summary>
        private string NoPathTarget(ActionEnded e)
        {
            if (e.Action == null) return "?";
            ActionRequest q = e.Action.Request;
            switch (q.Kind)
            {
                case ActionKind.UseObject:
                    SmartObject so = simulation != null && simulation.SmartObjects != null ? simulation.SmartObjects.Get(q.SmartObjectId) : null;
                    return (so != null ? so.Kind.ToString() : "Object") + " #" + q.SmartObjectId;
                case ActionKind.GoTo:
                    return "GoTo " + Pos(q.Position);
                case ActionKind.GoHome:
                    IResident r = simulation != null ? simulation.Residents.Get(e.ResidentId) : null;
                    return "GoHome " + (r != null ? Pos(r.HomePosition) : "?");
                default:
                    return q.Kind.ToString();
            }
        }

        private static string Pos(Vector3 p)
        {
            return string.Format(CultureInfo.InvariantCulture, "({0:0.0}, {1:0.0}, {2:0.0})", p.x, p.y, p.z);
        }

        private void OnActionStarted(ActionStarted e)
        {
            ResidentTelemetry t = Find(e.ResidentId);
            if (t != null) t.ActionsStarted++;
        }

        private void OnActionEnded(ActionEnded e)
        {
            ResidentTelemetry t = Find(e.ResidentId);
            if (t == null) return;
            switch (e.State)
            {
                case ActionState.Completed:
                    t.ActionsCompleted++;
                    Count(t.CompletedCounts, e.Action != null && !string.IsNullOrEmpty(e.Action.Label) ? e.Action.Label : "?");
                    break;
                case ActionState.Failed:
                    t.ActionsFailed++;
                    string reason = e.Action != null && !string.IsNullOrEmpty(e.Action.FailReason) ? e.Action.FailReason : "unknown";
                    if (reason == FailReasons.Stuck) t.StuckFailures++;
                    else if (reason == FailReasons.NoPath) { t.NoPathFailures++; Count(t.NoPathCounts, NoPathTarget(e)); }
                    Count(t.FailureCounts, reason);
                    break;
                case ActionState.Cancelled:
                    t.ActionsCancelled++;
                    break;
            }
        }

        private void OnConversationStarted(ConversationStarted e)
        {
            report.ConversationsStarted++;
            ResidentTelemetry a = Find(e.InitiatorId);
            if (a != null) a.Conversations++;
            ResidentTelemetry b = Find(e.TargetId);
            if (b != null) b.Conversations++;
        }

        private void OnConversationJoined(ConversationJoined e)
        {
            ResidentTelemetry t = Find(e.ResidentId);
            if (t != null) t.Conversations++;
        }

        private void OnSpeech(SpeechSpoken e)
        {
            report.SpeechLines++;
            ResidentTelemetry t = Find(e.SpeakerId);
            if (t != null) t.LinesSpoken++;
        }

        private void OnReaction(ReactionShown e) { report.Reactions++; }

        private void OnThought(ThoughtShown e) { report.Thoughts++; }

        private void OnRelationship(RelationshipChanged e) { report.RelationshipChanges++; }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                report.ErrorCount++;
                if (errors.Count < MaxMessages) errors.Add(FirstLine(condition));
            }
            else if (type == LogType.Warning)
            {
                report.WarningCount++;
                string line = FirstLine(condition);
                if (warnings.Count < MaxMessages && !warnings.Contains(line)) warnings.Add(line);
            }
        }

        private static void Count(Dictionary<string, int> counts, string key)
        {
            int n;
            counts.TryGetValue(key, out n);
            counts[key] = n + 1;
        }

        private static string MovingKey(ActionItem item)
        {
            string label = item.Label;
            if (string.IsNullOrEmpty(label)) label = item.Request.Kind.ToString();
            return label + " (" + item.Request.Source + ")";
        }

        private static void CloseMoving(ResidentTelemetry t)
        {
            if (t.CurrentMovingMinutes > t.LongestMovingMinutes)
            {
                t.LongestMovingMinutes = t.CurrentMovingMinutes;
                t.LongestMovingAction = t.CurrentMovingDescription;
            }
            t.CurrentMovingMinutes = 0f;
            t.CurrentMovingItem = null;
        }

        private static string[] Flatten(Dictionary<string, float> minutes)
        {
            var list = new List<string>(minutes.Count);
            foreach (KeyValuePair<string, float> pair in minutes) list.Add(pair.Key + " " + Mathf.RoundToInt(pair.Value) + " min");
            list.Sort(StringComparer.Ordinal);
            return list.ToArray();
        }

        private static string[] Flatten(Dictionary<string, int> counts)
        {
            var list = new List<string>(counts.Count);
            foreach (KeyValuePair<string, int> pair in counts) list.Add(pair.Key + " x" + pair.Value);
            list.Sort(StringComparer.Ordinal);
            return list.ToArray();
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int nl = text.IndexOf('\n');
            return nl < 0 ? text : text.Substring(0, nl);
        }

        private string ClockText()
        {
            return "Day " + clock.Day + " " + GameConstants.FormatClock(clock.MinuteOfDay);
        }

        private void Unsubscribe()
        {
            Application.logMessageReceived -= OnLog;
            if (hub == null) return;
            hub.Unsubscribe<GameStarted>(OnGameStarted);
            hub.Unsubscribe<ActionStarted>(OnActionStarted);
            hub.Unsubscribe<ActionEnded>(OnActionEnded);
            hub.Unsubscribe<ConversationStarted>(OnConversationStarted);
            hub.Unsubscribe<ConversationJoined>(OnConversationJoined);
            hub.Unsubscribe<SpeechSpoken>(OnSpeech);
            hub.Unsubscribe<ReactionShown>(OnReaction);
            hub.Unsubscribe<ThoughtShown>(OnThought);
            hub.Unsubscribe<RelationshipChanged>(OnRelationship);
        }

        private void OnDestroy()
        {
            if (recording)
            {
                recording = false;
                Unsubscribe();
            }
        }
    }
}
