using System.Collections.Generic;
using HL.Contracts;
using TMPro;
using UnityEngine;

namespace HL.Game.Social
{
    /// <summary>
    /// Shows, pools and lays out the world-space bubbles of spec 5.3 (architecture 8.2):
    /// <see cref="SpeechSpoken"/> → speech bubble (topic icon + line) over the speaker, <see cref="ReactionShown"/> →
    /// reaction balloon over the listener, <see cref="ThoughtShown"/> → thought cloud (skipped while the resident talks),
    /// <see cref="ConversationLeft"/> → the leaver's conversation bubbles fade and a short goodbye line appears,
    /// <see cref="ConversationEnded"/> → remaining conversation bubbles fade.
    /// Every bubble faces the camera, keeps a constant on-screen size within world-scale limits, fades with distance,
    /// stacks above the head anchor (never over the head) and is pushed up on screen so that bubbles of different residents
    /// never overlap. Life times run in game minutes (they freeze while paused) but never shorter than
    /// <see cref="GameConstants.BubbleMinRealSeconds"/> real seconds. No allocations per frame.
    /// Lives on the SocialRoot prefab; configured by <see cref="SocialRoot"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BubbleManager : MonoBehaviour
    {
        private const int MaxPerResident = 4;
        private const float ReferenceHeight = CanvasOrders.ReferenceHeight;

        [Header("Size on screen")]
        [Tooltip("Size multiplier on screen (1 = one canvas unit per pixel at 1080 p).")]
        [SerializeField] private float screenScale = 1f;
        [Tooltip("Smallest world size of one canvas unit, in metres (close-up limit).")]
        [SerializeField] private float minWorldScale = 0.0035f;
        [Tooltip("Largest world size of one canvas unit, in metres (beyond it bubbles shrink on screen with distance).")]
        [SerializeField] private float maxWorldScale = 0.045f;
        [Tooltip("Camera depth in metres where bubbles start to fade out.")]
        [SerializeField] private float fadeStartDistance = 120f;
        [Tooltip("Camera depth in metres beyond which bubbles are hidden.")]
        [SerializeField] private float fadeEndDistance = 170f;

        [Header("Stacking")]
        [Tooltip("Gap above the head anchor in metres (keeps the mood ring and head clear).")]
        [SerializeField] private float headClearanceWorld = 0.25f;
        [Tooltip("Extra gap above the head anchor in canvas units.")]
        [SerializeField] private float headClearanceUnits = 14f;
        [Tooltip("Gap between stacked bubbles of one resident, in canvas units.")]
        [SerializeField] private float stackGapUnits = 6f;
        [Tooltip("Gap between bubble stacks of different residents, in screen pixels.")]
        [SerializeField] private float groupGapPixels = 4f;

        [Header("Timing and pool")]
        [SerializeField] private float fadeInSeconds = 0.15f;
        [SerializeField] private float fadeOutSeconds = 0.25f;
        [SerializeField] private float goodbyeSeconds = 1.6f;
        [SerializeField] private int maxActive = 48;
        [SerializeField] private int prewarmPerKind = 6;
        [Tooltip("Draw bubbles over trees and walls (UI materials with ZTest Always).")]
        [SerializeField] private bool drawOnTop = true;

        private static readonly string[] goodbyeLines =
        {
            "Bye!", "See you!", "Take care!", "See you around!", "Have a nice day!", "Bye for now!"
        };

        private IconLibrary icons;
        private SpeechBubble speechPrefab;
        private ReactionBubble reactionPrefab;
        private ThoughtBubble thoughtPrefab;
        private TMP_FontAsset preferredFont;
        private BubbleFonts fonts;
        private Transform container;

        private IResidentViews views;
        private IResidentRegistry residents;
        private ICameraRig cameraRig;
        private IClock clock;
        private bool warnedNoCamera;
        private bool warnedNoViews;
        private bool started;
        private float serviceRetryTimer;
        private Camera lastCamera;
        private int serial;

        private readonly List<BubbleView> active = new List<BubbleView>(64);
        private readonly Stack<SpeechBubble> speechPool = new Stack<SpeechBubble>(16);
        private readonly Stack<ReactionBubble> reactionPool = new Stack<ReactionBubble>(16);
        private readonly Stack<ThoughtBubble> thoughtPool = new Stack<ThoughtBubble>(16);

        // per-frame layout scratch (sized in Awake, never reallocated)
        private int[] groupResident;
        private int[] groupMembers;
        private int[] groupMemberCount;
        private int[] groupOrder;
        private float[] groupX, groupY, groupW, groupH, groupDepth, groupScale, groupPxPerUnit, groupFade;
        private bool[] groupHidden;
        private bool[] groupPlaced;
        private bool[] releaseFlags;

        /// <summary>Bubbles currently on screen (including fading ones).</summary>
        public int ActiveCount { get { return active.Count; } }

        /// <summary>True when TMP renders the bubble text (false: built-in font fallback).</summary>
        public bool UsesTextMeshPro { get { return fonts != null && fonts.UsesTmp; } }

        /// <summary>Hands over the assets. Called by <see cref="SocialRoot"/> in Awake.</summary>
        public void Initialise(IconLibrary library, SpeechBubble speech, ReactionBubble reaction, ThoughtBubble thought, TMP_FontAsset font)
        {
            icons = library;
            speechPrefab = speech;
            reactionPrefab = reaction;
            thoughtPrefab = thought;
            preferredFont = font;
        }

        private void Awake()
        {
            maxActive = Mathf.Max(4, maxActive);
            groupResident = new int[maxActive];
            groupMembers = new int[maxActive * MaxPerResident];
            groupMemberCount = new int[maxActive];
            groupOrder = new int[maxActive];
            groupX = new float[maxActive];
            groupY = new float[maxActive];
            groupW = new float[maxActive];
            groupH = new float[maxActive];
            groupDepth = new float[maxActive];
            groupScale = new float[maxActive];
            groupPxPerUnit = new float[maxActive];
            groupFade = new float[maxActive];
            groupHidden = new bool[maxActive];
            groupPlaced = new bool[maxActive];
            releaseFlags = new bool[maxActive];

            var go = new GameObject("Bubbles");
            go.layer = Layers.Bubbles;
            container = go.transform;
            container.SetParent(transform, false);
        }

        private void Start()
        {
            if (icons == null)
            {
                HLLog.Error("Social: BubbleManager has no icon library; bubbles use the fallback icon");
                icons = IconLibrary.CreateRuntimeFallback();
            }
            fonts = BubbleFonts.Resolve(preferredFont, drawOnTop);
            ResolveServices(true);

            IEventHub hub = Services.Events;
            hub.Subscribe<SpeechSpoken>(OnSpeech);
            hub.Subscribe<ReactionShown>(OnReaction);
            hub.Subscribe<ThoughtShown>(OnThought);
            hub.Subscribe<ConversationLeft>(OnConversationLeft);
            hub.Subscribe<ConversationEnded>(OnConversationEnded);
            hub.Subscribe<ResidentViewRemoved>(OnViewRemoved);
            hub.Subscribe<ResidentAwayChanged>(OnAwayChanged);
            hub.Subscribe<ResidentsReset>(OnResidentsReset);
            started = true;

            for (int i = 0; i < prewarmPerKind; i++)
            {
                speechPool.Push(CreateSpeech());
                reactionPool.Push(CreateReaction());
                thoughtPool.Push(CreateThought());
            }
            HLLog.Info("Social: bubbles ready (" + (fonts.UsesTmp ? "TextMeshPro" : "built-in font") + " text)");
        }

        private void OnDestroy()
        {
            if (started)
            {
                IEventHub hub = Services.Events;
                hub.Unsubscribe<SpeechSpoken>(OnSpeech);
                hub.Unsubscribe<ReactionShown>(OnReaction);
                hub.Unsubscribe<ThoughtShown>(OnThought);
                hub.Unsubscribe<ConversationLeft>(OnConversationLeft);
                hub.Unsubscribe<ConversationEnded>(OnConversationEnded);
                hub.Unsubscribe<ResidentViewRemoved>(OnViewRemoved);
                hub.Unsubscribe<ResidentAwayChanged>(OnAwayChanged);
                hub.Unsubscribe<ResidentsReset>(OnResidentsReset);
            }
            if (fonts != null) fonts.Dispose();
        }

        private void ResolveServices(bool logMissing)
        {
            if (views == null && !Services.TryGet(out views) && logMissing && !warnedNoViews)
            {
                warnedNoViews = true;
                HLLog.Error("Social: IResidentViews is not registered; bubbles cannot find heads until it is");
            }
            if (residents == null) Services.TryGet(out residents);
            if (clock == null) Services.TryGet(out clock);
            if (cameraRig == null && !Services.TryGet(out cameraRig) && logMissing)
                HLLog.Warn("Social: ICameraRig is not registered; bubbles face Camera.main");
        }

        // ------------------------------------------------------------------ public API (also used by tests)

        /// <summary>Shows a speech bubble with a topic icon and line over a resident for <paramref name="gameMinutes"/>.</summary>
        public void ShowSpeech(int residentId, int conversationId, string iconKey, string line, float gameMinutes)
        {
            if (!started || residentId == 0) return;
            SpeechBubble bubble = FindSpeech(residentId, false);
            bool reuse = bubble != null;
            if (!reuse) bubble = TakeSpeech();
            if (bubble == null) return;
            Begin(bubble, residentId, conversationId, gameMinutes, reuse);
            bubble.Show(icons.GetSprite(iconKey), line);
            if (conversationId != 0) return;
            SpeechBubble bye = FindSpeech(residentId, true); // a line outside any conversation replaces a goodbye
            if (bye != null) Close(bye);
        }

        /// <summary>Shows the goodbye line over a resident who leaves a conversation.</summary>
        public void ShowGoodbye(int residentId, int conversationId)
        {
            if (!started || residentId == 0) return;
            SpeechBubble bubble = FindSpeech(residentId, true);
            bool reuse = bubble != null;
            if (!reuse) bubble = TakeSpeech();
            if (bubble == null) return;
            Begin(bubble, residentId, conversationId, 0f, reuse);
            bubble.MinRealSeconds = goodbyeSeconds;
            bubble.IsGoodbye = true;
            int index = (residentId * 7 + conversationId) % goodbyeLines.Length;
            if (index < 0) index += goodbyeLines.Length;
            bubble.Show(icons.GetSprite(IconKeys.Social(SocialKind.SayGoodbye)), goodbyeLines[index]);
        }

        /// <summary>Shows a reaction balloon over a resident for <paramref name="gameMinutes"/>.</summary>
        public void ShowReaction(int residentId, int conversationId, ReactionType reaction, float gameMinutes)
        {
            if (!started || residentId == 0) return;
            ReactionBubble bubble = (ReactionBubble)Find(residentId, BubbleKind.Reaction);
            bool reuse = bubble != null;
            if (!reuse) bubble = TakeReaction();
            if (bubble == null) return;
            Begin(bubble, residentId, conversationId, gameMinutes, false);
            bubble.Show(icons.ReactionBalloon(reaction));
        }

        /// <summary>Shows a thought cloud with a need icon; ignored while the resident speaks or is in a conversation.</summary>
        public void ShowThought(int residentId, NeedType need, string iconKey, float gameMinutes)
        {
            if (!started || residentId == 0) return;
            if (FindSpeech(residentId, false) != null) return;
            IResident resident = residents != null ? residents.Get(residentId) : null;
            if (resident != null && (resident.ConversationId != 0 || resident.IsAway)) return;
            bool critical = resident != null && resident.GetNeed(need) < GameConstants.CriticalNeed;
            ThoughtBubble bubble = (ThoughtBubble)Find(residentId, BubbleKind.Thought);
            bool reuse = bubble != null;
            if (!reuse) bubble = TakeThought();
            if (bubble == null) return;
            Begin(bubble, residentId, 0, gameMinutes, reuse);
            bubble.Show(icons.GetSprite(string.IsNullOrEmpty(iconKey) ? IconKeys.Need(need) : iconKey), critical);
        }

        /// <summary>True when a (non-goodbye) speech bubble is up over the resident.</summary>
        public bool HasSpeech(int residentId) { return FindSpeech(residentId, false) != null; }

        /// <summary>Fades out every bubble of a resident (optionally keeping the goodbye line).</summary>
        public void ClearResident(int residentId, bool keepGoodbye)
        {
            for (int i = 0; i < active.Count; i++)
            {
                BubbleView b = active[i];
                if (b.ResidentId != residentId) continue;
                if (keepGoodbye && b.IsGoodbye) continue;
                Close(b);
            }
        }

        /// <summary>Fades out the speech and reaction bubbles of a conversation (goodbye lines stay).</summary>
        public void ClearConversation(int conversationId)
        {
            if (conversationId == 0) return;
            for (int i = 0; i < active.Count; i++)
            {
                BubbleView b = active[i];
                if (b.ConversationId == conversationId && !b.IsGoodbye) Close(b);
            }
        }

        /// <summary>Removes every bubble at once (new game, load).</summary>
        public void ClearAll()
        {
            for (int i = active.Count - 1; i >= 0; i--) Release(i);
        }

        // ------------------------------------------------------------------ events

        private void OnSpeech(SpeechSpoken e)
        {
            ShowSpeech(e.SpeakerId, e.ConversationId, e.IconKey, e.Line, e.Minutes);
            // a new speaker's line ends any thought cloud they still had
            BubbleView thought = Find(e.SpeakerId, BubbleKind.Thought);
            if (thought != null) Close(thought);
        }

        private void OnReaction(ReactionShown e) { ShowReaction(e.ResidentId, e.ConversationId, e.Reaction, e.Minutes); }

        private void OnThought(ThoughtShown e) { ShowThought(e.ResidentId, e.Need, e.IconKey, e.Minutes); }

        private void OnConversationLeft(ConversationLeft e)
        {
            bool keepLine = false;
            for (int i = 0; i < active.Count; i++)
            {
                BubbleView b = active[i];
                if (b.ResidentId != e.ResidentId || b.IsGoodbye || b.Kind == BubbleKind.Thought) continue;
                // a line outside any conversation (EDU-2 neighbour answer) stays and replaces the goodbye
                if (b.Kind == BubbleKind.Speech && b.ConversationId == 0 && !b.Closing) { keepLine = true; continue; }
                Close(b);
            }
            if (keepLine) return;
            if (views == null) ResolveServices(false);
            IResidentView view = views != null ? views.Get(e.ResidentId) : null;
            if (view != null && view.IsVisible) ShowGoodbye(e.ResidentId, e.ConversationId);
        }

        private void OnConversationEnded(ConversationEnded e) { ClearConversation(e.ConversationId); }

        private void OnViewRemoved(ResidentViewRemoved e) { ReleaseResident(e.ResidentId); }

        private void OnAwayChanged(ResidentAwayChanged e) { if (e.IsAway) ReleaseResident(e.ResidentId); }

        private void OnResidentsReset(ResidentsReset e) { ClearAll(); }

        // ------------------------------------------------------------------ life time and layout

        private void LateUpdate()
        {
            if (!started || active.Count == 0) return;
            if (views == null || cameraRig == null || residents == null)
            {
                serviceRetryTimer -= Time.unscaledDeltaTime;
                if (serviceRetryTimer <= 0f) { serviceRetryTimer = 1f; ResolveServices(false); }
            }

            float dtGame = Time.deltaTime;
            float dtReal = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            UpdateLifetimes(dtGame, dtReal);
            if (active.Count == 0) return;

            Camera cam = ResolveCamera();
            if (cam == null || views == null)
            {
                for (int i = 0; i < active.Count; i++) active[i].ApplyAlpha(0f);
                return;
            }
            if (cam != lastCamera)
            {
                lastCamera = cam;
                for (int i = 0; i < active.Count; i++) active[i].SetCamera(cam);
            }
            Layout(cam);
        }

        private void UpdateLifetimes(float dtGame, float dtReal)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                BubbleView b = active[i];
                b.RealAge += dtReal;
                if (!b.Closing)
                {
                    b.RemainingGameMinutes -= dtGame;
                    if (b.RemainingGameMinutes <= 0f && b.RealAge >= b.MinRealSeconds) Close(b);
                }
                if (b.Closing)
                {
                    b.CloseAge += dtReal;
                    if (b.CloseAge >= fadeOutSeconds) Release(i);
                }
            }
        }

        private Camera ResolveCamera()
        {
            Camera cam = cameraRig != null ? cameraRig.Camera : null;
            if (cam == null) cam = Camera.main;
            if (cam == null && !warnedNoCamera)
            {
                warnedNoCamera = true;
                HLLog.Warn("Social: no camera found; bubbles are hidden until one exists");
            }
            return cam;
        }

        private void Layout(Camera cam)
        {
            int count = active.Count;
            int groups = 0;
            for (int i = 0; i < count; i++) releaseFlags[i] = false;

            // group bubbles by resident, members sorted bottom-up by priority then age
            for (int i = 0; i < count; i++)
            {
                BubbleView b = active[i];
                int g = -1;
                for (int k = 0; k < groups; k++) if (groupResident[k] == b.ResidentId) { g = k; break; }
                if (g < 0)
                {
                    g = groups++;
                    groupResident[g] = b.ResidentId;
                    groupMemberCount[g] = 0;
                }
                int n = groupMemberCount[g];
                if (n >= MaxPerResident) { releaseFlags[i] = true; continue; }
                int baseIndex = g * MaxPerResident;
                int pos = n;
                while (pos > 0)
                {
                    BubbleView prev = active[groupMembers[baseIndex + pos - 1]];
                    if (prev.Priority < b.Priority || (prev.Priority == b.Priority && prev.Serial < b.Serial)) break;
                    groupMembers[baseIndex + pos] = groupMembers[baseIndex + pos - 1];
                    pos--;
                }
                groupMembers[baseIndex + pos] = i;
                groupMemberCount[g] = n + 1;
            }

            Transform camT = cam.transform;
            Quaternion camRot = camT.rotation;
            Vector3 camUp = camT.up;
            float screenH = Mathf.Max(1f, cam.pixelHeight);
            float uiScale = screenH / ReferenceHeight * screenScale;
            float tanHalf = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float near = cam.nearClipPlane + 0.05f;

            for (int g = 0; g < groups; g++)
            {
                groupHidden[g] = true;
                groupPlaced[g] = false;
                int id = groupResident[g];
                IResidentView view = views.Get(id);
                int baseIndex = g * MaxPerResident;
                if (view == null || !view.IsVisible)
                {
                    for (int m = 0; m < groupMemberCount[g]; m++) releaseFlags[groupMembers[baseIndex + m]] = true;
                    continue;
                }
                Transform anchor = view.HeadAnchor;
                Vector3 head = anchor != null ? anchor.position : view.Root.position + Vector3.up * (GameConstants.ResidentHeight + 0.3f);
                head += camUp * headClearanceWorld;
                Vector3 sp = cam.WorldToScreenPoint(head);
                float depth = sp.z;
                if (depth < near) continue;
                float fade = 1f - Mathf.InverseLerp(fadeStartDistance, fadeEndDistance, depth);
                if (fade <= 0f) continue;

                float unitsPerPixel = cam.orthographic ? 2f * cam.orthographicSize / screenH : 2f * depth * tanHalf / screenH;
                if (unitsPerPixel <= 0f) continue;
                float scale = Mathf.Clamp(unitsPerPixel * uiScale, minWorldScale, maxWorldScale);
                float pxPerUnit = scale / unitsPerPixel;

                float width = 0f;
                float height = 0f;
                int members = groupMemberCount[g];
                for (int m = 0; m < members; m++)
                {
                    Vector2 size = active[groupMembers[baseIndex + m]].Size;
                    if (size.x > width) width = size.x;
                    height += size.y;
                }
                height += stackGapUnits * (members - 1);

                groupHidden[g] = false;
                groupDepth[g] = depth;
                groupScale[g] = scale;
                groupPxPerUnit[g] = pxPerUnit;
                groupFade[g] = fade;
                groupW[g] = width * pxPerUnit;
                groupH[g] = height * pxPerUnit;
                groupX[g] = sp.x - groupW[g] * 0.5f;
                groupY[g] = sp.y + headClearanceUnits * pxPerUnit;
            }

            // nearest stacks keep their natural place; farther ones are pushed up until nothing overlaps
            int ordered = 0;
            for (int g = 0; g < groups; g++)
            {
                if (groupHidden[g]) continue;
                int pos = ordered++;
                while (pos > 0 && groupDepth[groupOrder[pos - 1]] > groupDepth[g])
                {
                    groupOrder[pos] = groupOrder[pos - 1];
                    pos--;
                }
                groupOrder[pos] = g;
            }
            for (int o = 0; o < ordered; o++)
            {
                int g = groupOrder[o];
                for (int guard = 0; guard <= ordered; guard++)
                {
                    bool moved = false;
                    for (int p = 0; p < o; p++)
                    {
                        int q = groupOrder[p];
                        if (!groupPlaced[q]) continue;
                        if (groupX[g] < groupX[q] + groupW[q] + groupGapPixels && groupX[q] < groupX[g] + groupW[g] + groupGapPixels &&
                            groupY[g] < groupY[q] + groupH[q] + groupGapPixels && groupY[q] < groupY[g] + groupH[g] + groupGapPixels)
                        {
                            groupY[g] = groupY[q] + groupH[q] + groupGapPixels;
                            moved = true;
                        }
                    }
                    if (!moved) break;
                }
                groupPlaced[g] = true;
            }

            // place every bubble of every visible stack
            for (int g = 0; g < groups; g++)
            {
                int baseIndex = g * MaxPerResident;
                int members = groupMemberCount[g];
                if (groupHidden[g])
                {
                    for (int m = 0; m < members; m++) active[groupMembers[baseIndex + m]].ApplyAlpha(0f);
                    continue;
                }
                float pxPerUnit = groupPxPerUnit[g];
                float centreX = groupX[g] + groupW[g] * 0.5f;
                float y = groupY[g];
                for (int m = 0; m < members; m++)
                {
                    BubbleView b = active[groupMembers[baseIndex + m]];
                    Vector3 world = cam.ScreenToWorldPoint(new Vector3(centreX, y, groupDepth[g]));
                    Transform t = b.transform;
                    t.SetPositionAndRotation(world, camRot);
                    float s = groupScale[g] * b.PopScale(b.RealAge);
                    t.localScale = new Vector3(s, s, s);
                    b.ApplyAlpha(LifeAlpha(b) * groupFade[g]);
                    y += (b.Size.y + stackGapUnits) * pxPerUnit;
                }
            }

            for (int i = count - 1; i >= 0; i--) if (releaseFlags[i]) Release(i);
        }

        private float LifeAlpha(BubbleView b)
        {
            if (b.Closing) return fadeOutSeconds > 0f ? Mathf.Clamp01(1f - b.CloseAge / fadeOutSeconds) : 0f;
            return fadeInSeconds > 0f ? Mathf.Clamp01(b.RealAge / fadeInSeconds) : 1f;
        }

        // ------------------------------------------------------------------ pool

        private void Begin(BubbleView bubble, int residentId, int conversationId, float gameMinutes, bool keepVisible)
        {
            bool wasActive = active.Contains(bubble);
            float age = keepVisible && wasActive && !bubble.Closing ? Mathf.Max(bubble.RealAge, fadeInSeconds + 0.2f) : 0f;
            float alpha = bubble.AppliedAlpha;
            bubble.ResetState(residentId, conversationId, Mathf.Max(0f, gameMinutes), GameConstants.BubbleMinRealSeconds, ++serial);
            if (age > 0f)
            {
                bubble.RealAge = age;
                bubble.ApplyAlpha(alpha);
            }
            if (!wasActive)
            {
                if (lastCamera != null) bubble.SetCamera(lastCamera);
                bubble.gameObject.SetActive(true);
                active.Add(bubble);
            }
        }

        private void Close(BubbleView b)
        {
            if (b.Closing) return;
            b.Closing = true;
            // a bubble that never became fully visible fades out from its current alpha
            float life = fadeInSeconds > 0f ? Mathf.Clamp01(b.RealAge / fadeInSeconds) : 1f;
            b.CloseAge = (1f - life) * fadeOutSeconds;
        }

        private void ReleaseResident(int residentId)
        {
            for (int i = active.Count - 1; i >= 0; i--) if (active[i].ResidentId == residentId) Release(i);
        }

        private void Release(int index)
        {
            BubbleView b = active[index];
            int last = active.Count - 1;
            active[index] = active[last];
            active.RemoveAt(last);
            if (b == null) return;
            b.ApplyAlpha(0f);
            b.gameObject.SetActive(false);
            switch (b.Kind)
            {
                case BubbleKind.Speech: speechPool.Push((SpeechBubble)b); break;
                case BubbleKind.Reaction: reactionPool.Push((ReactionBubble)b); break;
                default: thoughtPool.Push((ThoughtBubble)b); break;
            }
        }

        private bool MakeRoom()
        {
            if (active.Count < maxActive) return true;
            // drop the oldest bubble, preferring thoughts and bubbles that are already fading
            int victim = -1;
            int best = int.MaxValue;
            for (int i = 0; i < active.Count; i++)
            {
                BubbleView b = active[i];
                int rank = b.Serial - (b.Closing ? 1000000 : 0) - (b.Kind == BubbleKind.Thought ? 500000 : 0);
                if (rank < best) { best = rank; victim = i; }
            }
            if (victim < 0) return false;
            Release(victim);
            return true;
        }

        private SpeechBubble TakeSpeech()
        {
            if (!MakeRoom()) return null;
            while (speechPool.Count > 0)
            {
                SpeechBubble b = speechPool.Pop();
                if (b != null) return b;
            }
            return CreateSpeech();
        }

        private ReactionBubble TakeReaction()
        {
            if (!MakeRoom()) return null;
            while (reactionPool.Count > 0)
            {
                ReactionBubble b = reactionPool.Pop();
                if (b != null) return b;
            }
            return CreateReaction();
        }

        private ThoughtBubble TakeThought()
        {
            if (!MakeRoom()) return null;
            while (thoughtPool.Count > 0)
            {
                ThoughtBubble b = thoughtPool.Pop();
                if (b != null) return b;
            }
            return CreateThought();
        }

        private SpeechBubble CreateSpeech()
        {
            SpeechBubble b = speechPrefab != null ? Instantiate(speechPrefab, container, false) : Reparent(BubbleFactory.CreateSpeech(icons));
            return Finish(b);
        }

        private ReactionBubble CreateReaction()
        {
            ReactionBubble b = reactionPrefab != null ? Instantiate(reactionPrefab, container, false) : Reparent(BubbleFactory.CreateReaction(icons));
            return Finish(b);
        }

        private ThoughtBubble CreateThought()
        {
            ThoughtBubble b = thoughtPrefab != null ? Instantiate(thoughtPrefab, container, false) : Reparent(BubbleFactory.CreateThought(icons));
            return Finish(b);
        }

        private T Reparent<T>(T view) where T : BubbleView
        {
            view.transform.SetParent(container, false);
            return view;
        }

        private T Finish<T>(T view) where T : BubbleView
        {
            view.Prepare(lastCamera, fonts);
            view.ApplyAlpha(0f);
            view.gameObject.SetActive(false);
            return view;
        }

        private SpeechBubble FindSpeech(int residentId, bool goodbye)
        {
            for (int i = 0; i < active.Count; i++)
            {
                BubbleView b = active[i];
                if (b.ResidentId == residentId && b.Kind == BubbleKind.Speech && b.IsGoodbye == goodbye && !b.Closing) return (SpeechBubble)b;
            }
            return null;
        }

        private BubbleView Find(int residentId, BubbleKind kind)
        {
            for (int i = 0; i < active.Count; i++)
            {
                BubbleView b = active[i];
                if (b.ResidentId == residentId && b.Kind == kind && !b.Closing) return b;
            }
            return null;
        }
    }
}
