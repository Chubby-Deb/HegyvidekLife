using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;
using UnityEngine.AI;

namespace HL.Game.Social
{
    /// <summary>
    /// Scene side of conversations (spec 5.3, architecture 8.2). M1's engine decides who talks, about what and with which
    /// outcome; M3 walks the initiator over and starts it (<see cref="IConversationService.TryStart"/>), which locks both
    /// residents in a Performing Social action until M1 completes it. This component then:
    /// <list type="bullet">
    /// <item>on <see cref="ConversationStarted"/>/<see cref="ConversationJoined"/> gives every participant a spot on a circle
    /// around <see cref="ConversationInfo.Centre"/> (≥ 0.9 m apart, up to 4 people, order kept so nobody crosses) and, once
    /// that participant is Performing, calls <see cref="IResidentView.MoveToConversationSpot"/> and then
    /// <see cref="IResidentView.FaceTowards"/> the centre;</item>
    /// <item>on <see cref="SpeechSpoken"/> turns the speaker to the listener and everyone else to the speaker and plays the
    /// Talk gesture; on <see cref="ReactionShown"/> turns the listener to the speaker (Laugh → Talk, Heart → Wave);</item>
    /// <item>on <see cref="ConversationLeft"/> plays a wave (the goodbye line comes from <see cref="BubbleManager"/>);</item>
    /// <item>unlocks a participant whose view disappeared or stayed hidden (<see cref="IConversationService.Leave"/>), so no
    /// one stays frozen in a conversation that cannot be seen.</item>
    /// </list>
    /// Seated or lying participants are never moved: standing ones simply turn towards them. Lives on the SocialRoot prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ConversationChoreographer : MonoBehaviour
    {
        private const int Max = GameConstants.ConversationMaxParticipants;

        private enum Phase : byte { WaitPerforming = 0, Moving = 1, Placed = 2, Leaving = 3 }

        private sealed class Stage
        {
            public int Id;
            public int Count;
            public Vector3 Centre;
            public bool Anchored;
            public readonly int[] Members = new int[Max];
            public readonly Vector3[] Spots = new Vector3[Max];
            public readonly bool[] HasSpot = new bool[Max];
            public readonly Phase[] Phases = new Phase[Max];
            public readonly float[] Timers = new float[Max];
            public readonly float[] Missing = new float[Max];

            public int IndexOf(int residentId)
            {
                for (int i = 0; i < Count; i++) if (Members[i] == residentId) return i;
                return -1;
            }

            public void RemoveAt(int index)
            {
                for (int i = index; i < Count - 1; i++)
                {
                    Members[i] = Members[i + 1];
                    Spots[i] = Spots[i + 1];
                    HasSpot[i] = HasSpot[i + 1];
                    Phases[i] = Phases[i + 1];
                    Timers[i] = Timers[i + 1];
                    Missing[i] = Missing[i + 1];
                }
                Count--;
            }
        }

        [Tooltip("Radius of the circle for two or three people, in metres (two people stand 2 × radius apart).")]
        [SerializeField] private float baseRadius = 0.6f;
        [Tooltip("Smallest distance between neighbours on the circle, in metres.")]
        [SerializeField] private float minSpacing = 0.9f;
        [Tooltip("Arrival distance at the spot, in metres.")]
        [SerializeField] private float arriveDistance = 0.25f;
        [Tooltip("Real seconds after which a participant who has not arrived is turned anyway.")]
        [SerializeField] private float arriveTimeout = 4f;
        [Tooltip("Real seconds a participant may be invisible before M4 takes them out of the conversation.")]
        [SerializeField] private float missingTimeout = 2f;
        [Tooltip("Length of the wave when someone says goodbye, in real seconds.")]
        [SerializeField] private float waveSeconds = 1.4f;

        private IResidentViews views;
        private IResidentRegistry residents;
        private IConversationService conversations;
        private IClock clock;
        private bool started;
        private float retryTimer;

        private readonly List<Stage> stages = new List<Stage>(8);
        private readonly Stack<Stage> freeStages = new Stack<Stage>(8);
        private readonly float[] angleScratch = new float[Max];
        private readonly int[] orderScratch = new int[Max];
        private readonly Vector3[] spotScratch = new Vector3[Max];

        /// <summary>Number of conversations being choreographed.</summary>
        public int ActiveStages { get { return stages.Count; } }

        private void Start()
        {
            ResolveServices(true);
            IEventHub hub = Services.Events;
            hub.Subscribe<ConversationStarted>(OnStarted);
            hub.Subscribe<ConversationJoined>(OnJoined);
            hub.Subscribe<ConversationLeft>(OnLeft);
            hub.Subscribe<ConversationEnded>(OnEnded);
            hub.Subscribe<SpeechSpoken>(OnSpeech);
            hub.Subscribe<ReactionShown>(OnReaction);
            hub.Subscribe<ResidentViewRemoved>(OnViewRemoved);
            hub.Subscribe<ResidentsReset>(OnReset);
            started = true;
        }

        private void OnDestroy()
        {
            if (!started) return;
            IEventHub hub = Services.Events;
            hub.Unsubscribe<ConversationStarted>(OnStarted);
            hub.Unsubscribe<ConversationJoined>(OnJoined);
            hub.Unsubscribe<ConversationLeft>(OnLeft);
            hub.Unsubscribe<ConversationEnded>(OnEnded);
            hub.Unsubscribe<SpeechSpoken>(OnSpeech);
            hub.Unsubscribe<ReactionShown>(OnReaction);
            hub.Unsubscribe<ResidentViewRemoved>(OnViewRemoved);
            hub.Unsubscribe<ResidentsReset>(OnReset);
        }

        private void ResolveServices(bool log)
        {
            if (views == null && !Services.TryGet(out views) && log) HLLog.Error("Social: IResidentViews is not registered; conversations cannot be arranged");
            if (residents == null && !Services.TryGet(out residents) && log) HLLog.Error("Social: IResidentRegistry is not registered; conversations cannot be arranged");
            if (conversations == null && !Services.TryGet(out conversations) && log) HLLog.Error("Social: IConversationService is not registered; conversations cannot be arranged");
            if (clock == null && !Services.TryGet(out clock) && log) HLLog.Warn("Social: IClock is not registered; gestures assume normal speed");
        }

        private bool Ready { get { return views != null && residents != null && conversations != null; } }

        // ------------------------------------------------------------------ events

        private void OnStarted(ConversationStarted e)
        {
            Stage stage = GetOrCreate(e.ConversationId);
            AddMember(stage, e.InitiatorId);
            AddMember(stage, e.TargetId);
            SyncFromInfo(stage);
            Arrange(stage);
        }

        private void OnJoined(ConversationJoined e)
        {
            Stage stage = GetOrCreate(e.ConversationId);
            AddMember(stage, e.ResidentId);
            SyncFromInfo(stage);
            Arrange(stage);
        }

        private void OnLeft(ConversationLeft e)
        {
            Stage stage = Find(e.ConversationId);
            if (stage != null)
            {
                int index = stage.IndexOf(e.ResidentId);
                if (index >= 0) stage.RemoveAt(index);
            }
            IResidentView view = views != null ? views.Get(e.ResidentId) : null;
            if (view != null && view.IsVisible) view.PlayGesture(ResidentAnim.Wave, waveSeconds);
        }

        private void OnEnded(ConversationEnded e)
        {
            for (int i = stages.Count - 1; i >= 0; i--)
            {
                if (stages[i].Id != e.ConversationId) continue;
                freeStages.Push(stages[i]);
                stages.RemoveAt(i);
            }
        }

        private void OnSpeech(SpeechSpoken e)
        {
            if (views == null) return;
            IResidentView speaker = views.Get(e.SpeakerId);
            if (speaker == null) return;
            Vector3 speakerPos = speaker.Root.position;
            IResidentView listener = e.ListenerId != 0 ? views.Get(e.ListenerId) : null;
            if (listener != null) speaker.FaceTowards(listener.Root.position);
            speaker.PlayGesture(ResidentAnim.Talk, RealSeconds(e.Minutes) * 0.9f);

            Stage stage = Find(e.ConversationId);
            if (stage != null)
            {
                for (int i = 0; i < stage.Count; i++)
                {
                    int id = stage.Members[i];
                    if (id == e.SpeakerId) continue;
                    IResidentView other = views.Get(id);
                    if (other != null) other.FaceTowards(speakerPos);
                }
            }
            else if (listener != null)
            {
                listener.FaceTowards(speakerPos);
            }
        }

        private void OnReaction(ReactionShown e)
        {
            if (views == null) return;
            IResidentView reactor = views.Get(e.ResidentId);
            if (reactor == null) return;
            IResidentView speaker = views.Get(e.SpeakerId);
            if (speaker != null) reactor.FaceTowards(speaker.Root.position);
            float seconds = RealSeconds(e.Minutes);
            if (e.Reaction == ReactionType.Laugh) reactor.PlayGesture(ResidentAnim.Talk, seconds);
            else if (e.Reaction == ReactionType.Heart) reactor.PlayGesture(ResidentAnim.Wave, seconds);
        }

        private void OnViewRemoved(ResidentViewRemoved e)
        {
            if (residents == null || conversations == null) return;
            IResident resident = residents.Get(e.ResidentId);
            if (resident != null && resident.ConversationId != 0) conversations.Leave(e.ResidentId);
        }

        private void OnReset(ResidentsReset e)
        {
            for (int i = 0; i < stages.Count; i++) freeStages.Push(stages[i]);
            stages.Clear();
        }

        // ------------------------------------------------------------------ per frame

        private void Update()
        {
            if (!started) return;
            if (!Ready)
            {
                retryTimer -= Time.unscaledDeltaTime;
                if (retryTimer > 0f) return;
                retryTimer = 1f;
                ResolveServices(false);
                if (!Ready) return;
            }
            if (stages.Count == 0) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool running = clock == null || clock.TimeScale > 0f;

            for (int s = stages.Count - 1; s >= 0; s--)
            {
                Stage stage = stages[s];
                if (conversations.Get(stage.Id) == null)
                {
                    // the engine already forgot it (ended without our seeing the event, e.g. after a load)
                    freeStages.Push(stage);
                    stages.RemoveAt(s);
                    continue;
                }
                for (int i = 0; i < stage.Count; i++)
                {
                    int id = stage.Members[i];
                    IResidentView view = views.Get(id);
                    IResident resident = residents.Get(id);
                    if (view == null || !view.IsVisible || resident == null)
                    {
                        if (stage.Phases[i] == Phase.Leaving) continue;
                        if (running) stage.Missing[i] += dt;
                        if (stage.Missing[i] >= missingTimeout)
                        {
                            stage.Phases[i] = Phase.Leaving;
                            HLLog.Info("Social: resident " + id + " left conversation " + stage.Id + " because their view is gone");
                            // Leave publishes ConversationLeft/Ended synchronously, which edits this stage: stop here
                            conversations.Leave(id);
                            break;
                        }
                        continue;
                    }
                    stage.Missing[i] = 0f;
                    switch (stage.Phases[i])
                    {
                        case Phase.WaitPerforming:
                            if (!IsPerformingSocial(resident)) break;
                            if (stage.Anchored || !stage.HasSpot[i] || resident.Posture != Posture.Standing)
                            {
                                FaceGroup(stage, i, view);
                                stage.Phases[i] = Phase.Placed;
                                break;
                            }
                            view.MoveToConversationSpot(stage.Spots[i]);
                            stage.Phases[i] = Phase.Moving;
                            stage.Timers[i] = 0f;
                            break;
                        case Phase.Moving:
                            if (running) stage.Timers[i] += dt;
                            Vector3 p = view.Root.position;
                            float dx = p.x - stage.Spots[i].x;
                            float dz = p.z - stage.Spots[i].z;
                            if (dx * dx + dz * dz <= arriveDistance * arriveDistance || stage.Timers[i] >= arriveTimeout)
                            {
                                FaceGroup(stage, i, view);
                                stage.Phases[i] = Phase.Placed;
                            }
                            break;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ arrangement

        private void FaceGroup(Stage stage, int index, IResidentView view)
        {
            if (!stage.Anchored)
            {
                view.FaceTowards(stage.Centre);
                return;
            }
            // anchored (someone is seated): face the average of the others
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < stage.Count; i++)
            {
                if (i == index) continue;
                IResidentView other = views.Get(stage.Members[i]);
                if (other == null) continue;
                sum += other.Root.position;
                n++;
            }
            view.FaceTowards(n > 0 ? sum / n : stage.Centre);
        }

        private void Arrange(Stage stage)
        {
            if (!Ready || stage.Count == 0) return;
            int n = stage.Count;
            stage.Anchored = false;
            for (int i = 0; i < n; i++)
            {
                IResident r = residents.Get(stage.Members[i]);
                if (r != null && r.Posture != Posture.Standing) stage.Anchored = true;
            }
            if (stage.Anchored || n < 2)
            {
                for (int i = 0; i < n; i++)
                {
                    stage.HasSpot[i] = false;
                    if (stage.Phases[i] == Phase.Placed) stage.Phases[i] = Phase.WaitPerforming;
                }
                return;
            }

            Vector3 c = stage.Centre;
            float step = 2f * Mathf.PI / n;
            float radius = Mathf.Max(baseRadius, minSpacing / (2f * Mathf.Sin(Mathf.PI / n)) + 0.02f);
            for (int i = 0; i < n; i++)
            {
                IResidentView view = views.Get(stage.Members[i]);
                float angle = i * step;
                if (view != null)
                {
                    Vector3 d = view.Root.position - c;
                    if (d.x * d.x + d.z * d.z > 0.0025f) angle = Mathf.Atan2(d.x, d.z);
                }
                angleScratch[i] = angle;
                orderScratch[i] = i;
            }
            // insertion sort of member indices by current angle (keeps everyone on their side of the circle)
            for (int i = 1; i < n; i++)
            {
                int key = orderScratch[i];
                int j = i - 1;
                while (j >= 0 && angleScratch[orderScratch[j]] > angleScratch[key])
                {
                    orderScratch[j + 1] = orderScratch[j];
                    j--;
                }
                orderScratch[j + 1] = key;
            }
            float sumSin = 0f;
            float sumCos = 0f;
            for (int k = 0; k < n; k++)
            {
                float delta = angleScratch[orderScratch[k]] - k * step;
                sumSin += Mathf.Sin(delta);
                sumCos += Mathf.Cos(delta);
            }
            float offset = Mathf.Atan2(sumSin, sumCos);
            for (int k = 0; k < n; k++)
            {
                float a = offset + k * step;
                Vector3 spot = new Vector3(c.x + Mathf.Sin(a) * radius, c.y, c.z + Mathf.Cos(a) * radius);
                spotScratch[orderScratch[k]] = spot;
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 spot = spotScratch[i];
                NavMeshHit hit;
                bool valid = NavMesh.SamplePosition(spot, out hit, 1f, NavMesh.AllAreas);
                if (valid) spot = hit.position;
                // review round 1 (CROSS #5): a spot across a wall from the stage centre is no spot (the member keeps its place)
                if (valid && Physics.Linecast(new Vector3(c.x, spot.y + SocialReachability.ChestHeight, c.z), spot + Vector3.up * SocialReachability.ChestHeight,
                                              1 << Layers.HomeWall, QueryTriggerInteraction.Ignore)) valid = false;
                bool changed = !stage.HasSpot[i] || (stage.Spots[i] - spot).sqrMagnitude > 0.09f;
                stage.HasSpot[i] = valid;
                stage.Spots[i] = spot;
                if (changed && stage.Phases[i] != Phase.Leaving) stage.Phases[i] = Phase.WaitPerforming;
            }
        }

        private void SyncFromInfo(Stage stage)
        {
            ConversationInfo info = conversations != null ? conversations.Get(stage.Id) : null;
            if (info != null)
            {
                for (int i = 0; i < info.ParticipantIds.Count; i++) AddMember(stage, info.ParticipantIds[i]);
                for (int i = stage.Count - 1; i >= 0; i--)
                    if (!info.ParticipantIds.Contains(stage.Members[i])) stage.RemoveAt(i);
                stage.Centre = info.Centre;
                return;
            }
            // no snapshot: centre of the members
            if (views == null) return;
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < stage.Count; i++)
            {
                IResidentView v = views.Get(stage.Members[i]);
                if (v == null) continue;
                sum += v.Root.position;
                n++;
            }
            if (n > 0) stage.Centre = sum / n;
        }

        private static void AddMember(Stage stage, int residentId)
        {
            if (residentId == 0 || stage.IndexOf(residentId) >= 0 || stage.Count >= Max) return;
            int i = stage.Count++;
            stage.Members[i] = residentId;
            stage.HasSpot[i] = false;
            stage.Phases[i] = Phase.WaitPerforming;
            stage.Timers[i] = 0f;
            stage.Missing[i] = 0f;
        }

        private Stage GetOrCreate(int conversationId)
        {
            Stage stage = Find(conversationId);
            if (stage != null) return stage;
            stage = freeStages.Count > 0 ? freeStages.Pop() : new Stage();
            stage.Id = conversationId;
            stage.Count = 0;
            stage.Anchored = false;
            stage.Centre = Vector3.zero;
            stages.Add(stage);
            return stage;
        }

        private Stage Find(int conversationId)
        {
            for (int i = 0; i < stages.Count; i++) if (stages[i].Id == conversationId) return stages[i];
            return null;
        }

        private static bool IsPerformingSocial(IResident resident)
        {
            ActionItem a = resident.CurrentAction;
            return a != null && a.Request.Kind == ActionKind.Social && a.State == ActionState.Performing;
        }

        /// <summary>Real seconds a game-minute duration lasts at the current speed (never below the bubble minimum).</summary>
        private float RealSeconds(float gameMinutes)
        {
            float speed = clock != null ? clock.TimeScale : Time.timeScale;
            if (speed <= 0f) speed = 1f;
            return Mathf.Max(GameConstants.BubbleMinRealSeconds, gameMinutes / speed);
        }
    }
}
