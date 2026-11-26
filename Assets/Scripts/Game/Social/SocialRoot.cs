using HL.Contracts;
using TMPro;
using UnityEngine;

namespace HL.Game.Social
{
    /// <summary>
    /// Root of M4 (social presentation), on <c>Assets/Generated/Social/SocialRoot.prefab</c> (instanced as "Social" in
    /// Main.unity). In Awake it registers the <see cref="IconLibrary"/> as <see cref="IIconService"/> (a generated fallback
    /// library when the asset is missing, so the service always exists) and hands the generated assets to its sibling
    /// components: <see cref="BubbleManager"/> (speech, reaction and thought bubbles), <see cref="ConversationChoreographer"/>
    /// (approach spots, facing, gestures, unlocking), <see cref="SpeechBlips"/> and <see cref="SocialEncounters"/> (chance
    /// conversations by proximity). Missing components are added, so a bare SocialRoot still works.
    /// </summary>
    [DefaultExecutionOrder(ExecutionOrder.ModuleRoot)]
    [DisallowMultipleComponent]
    public sealed class SocialRoot : MonoBehaviour
    {
        [SerializeField] private IconLibrary iconLibrary;
        [SerializeField] private SpeechBubble speechPrefab;
        [SerializeField] private ReactionBubble reactionPrefab;
        [SerializeField] private ThoughtBubble thoughtPrefab;
        [SerializeField] private AudioClip[] blipClips = new AudioClip[0];
        [SerializeField] private TMP_FontAsset bubbleFont;

        private IconLibrary registeredLibrary;
        private bool ownsLibrary;

        /// <summary>The icon library in use (the generated asset or the run-time fallback).</summary>
        public IconLibrary Icons { get { return registeredLibrary != null ? registeredLibrary : iconLibrary; } }
        /// <summary>Bubble presenter.</summary>
        public BubbleManager Bubbles { get; private set; }
        /// <summary>Conversation choreography.</summary>
        public ConversationChoreographer Choreographer { get; private set; }
        /// <summary>Speech blips.</summary>
        public SpeechBlips Blips { get; private set; }
        /// <summary>Chance encounters.</summary>
        public SocialEncounters Encounters { get; private set; }

        /// <summary>
        /// Stores the generated assets. Called only by <c>HL.EditorTools.SocialBuilder</c> before it saves the prefab.
        /// </summary>
        public void Configure(IconLibrary library, SpeechBubble speech, ReactionBubble reaction, ThoughtBubble thought, AudioClip[] clips, TMP_FontAsset font)
        {
            iconLibrary = library;
            speechPrefab = speech;
            reactionPrefab = reaction;
            thoughtPrefab = thought;
            blipClips = clips ?? new AudioClip[0];
            bubbleFont = font;
        }

        private void Awake()
        {
            gameObject.layer = Layers.Bubbles;
            registeredLibrary = iconLibrary;
            if (registeredLibrary == null)
            {
                HLLog.Error("Social: SocialRoot has no IconLibrary (run HL.EditorTools.SocialBuilder.Build); every icon shows the fallback");
                registeredLibrary = IconLibrary.CreateRuntimeFallback();
                ownsLibrary = true;
            }
            Services.Register<IIconService>(registeredLibrary);

            if (speechPrefab == null || reactionPrefab == null || thoughtPrefab == null)
                HLLog.Warn("Social: bubble prefabs missing on SocialRoot; bubbles are built in code");

            Bubbles = GetOrAdd<BubbleManager>();
            Choreographer = GetOrAdd<ConversationChoreographer>();
            Blips = GetOrAdd<SpeechBlips>();
            Encounters = GetOrAdd<SocialEncounters>();
            Bubbles.Initialise(registeredLibrary, speechPrefab, reactionPrefab, thoughtPrefab, bubbleFont);
            Blips.Initialise(blipClips);
            SocialReachability.Install(); // review round 1, CROSS #5: no conversations through walls
        }

        private void OnDestroy()
        {
            SocialReachability.Uninstall();
            if (registeredLibrary != null) Services.Unregister<IIconService>(registeredLibrary);
            if (ownsLibrary && registeredLibrary != null) Destroy(registeredLibrary);
            registeredLibrary = null;
        }

        private T GetOrAdd<T>() where T : Component
        {
            T c = GetComponent<T>();
            return c != null ? c : gameObject.AddComponent<T>();
        }
    }
}
