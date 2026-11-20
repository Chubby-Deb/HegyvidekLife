using HL.Contracts;
using UnityEngine;

namespace HL.Game.Social
{
    /// <summary>
    /// Optional speech "blips" (spec 5.6): when someone says a line, a few short plucks from the Kenney Interface Sounds
    /// pack play at the speaker's head, with a pitch that is fixed per speaker (0.9–1.3) and a small random wobble.
    /// Positional (3D) so that far conversations stay quiet; respects <see cref="GameSettings.SpeechBlips"/> (and
    /// <see cref="SettingsChanged"/>); silent while the game is paused. Clips are assigned by the SocialBuilder.
    /// Lives on the SocialRoot prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SpeechBlips : MonoBehaviour
    {
        private struct Sequence
        {
            public int SpeakerId;
            public int Remaining;
            public float NextTime;
            public float Pitch;
            public int ClipIndex;
        }

        [SerializeField] private AudioClip[] clips = new AudioClip[0];
        [SerializeField] [Range(0f, 1f)] private float volume = 0.35f;
        [SerializeField] private int voices = 4;
        [SerializeField] private float minDistance = 6f;
        [SerializeField] private float maxDistance = 70f;
        [SerializeField] private float interval = 0.13f;

        private AudioSource[] sources;
        private Sequence[] sequences;
        private int nextSource;
        private bool enabledBySettings = true;
        private bool started;
        private IResidentViews views;
        private IClock clock;
        private ISettingsService settings;
        private System.Random random = new System.Random(4242);

        /// <summary>True when blips play (setting on and clips available).</summary>
        public bool IsActive { get { return enabledBySettings && clips != null && clips.Length > 0; } }

        /// <summary>Sets the clips. Called by <see cref="SocialRoot"/> (from the builder's serialized list).</summary>
        public void Initialise(AudioClip[] blipClips)
        {
            if (blipClips != null && blipClips.Length > 0) clips = blipClips;
        }

        private void Awake()
        {
            voices = Mathf.Clamp(voices, 1, 8);
            sources = new AudioSource[voices];
            sequences = new Sequence[voices];
            for (int i = 0; i < voices; i++)
            {
                var go = new GameObject("Blip " + i);
                go.transform.SetParent(transform, false);
                var source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = minDistance;
                source.maxDistance = maxDistance;
                source.dopplerLevel = 0f;
                source.volume = volume;
                source.priority = 160;
                sources[i] = source;
            }
        }

        private void Start()
        {
            Services.TryGet(out views);
            Services.TryGet(out clock);
            if (Services.TryGet(out settings) && settings.Current != null) enabledBySettings = settings.Current.SpeechBlips;
            if (clips == null || clips.Length == 0) HLLog.Warn("Social: no speech blip clips assigned; conversations are silent");
            IEventHub hub = Services.Events;
            hub.Subscribe<SpeechSpoken>(OnSpeech);
            hub.Subscribe<SettingsChanged>(OnSettings);
            hub.Subscribe<ResidentsReset>(OnReset);
            started = true;
        }

        private void OnDestroy()
        {
            if (!started) return;
            IEventHub hub = Services.Events;
            hub.Unsubscribe<SpeechSpoken>(OnSpeech);
            hub.Unsubscribe<SettingsChanged>(OnSettings);
            hub.Unsubscribe<ResidentsReset>(OnReset);
        }

        private void OnSettings(SettingsChanged e)
        {
            if (e.Settings == null) return;
            enabledBySettings = e.Settings.SpeechBlips;
            if (!enabledBySettings) StopAll();
        }

        private void OnReset(ResidentsReset e) { StopAll(); }

        private void OnSpeech(SpeechSpoken e)
        {
            if (!IsActive || e.SpeakerId == 0) return;
            if (views == null) Services.TryGet(out views);
            if (views == null) return;
            IResidentView view = views.Get(e.SpeakerId);
            if (view == null || !view.IsVisible) return;

            int slot = -1;
            for (int i = 0; i < sequences.Length; i++) if (sequences[i].SpeakerId == e.SpeakerId) { slot = i; break; }
            if (slot < 0)
            {
                for (int i = 0; i < sequences.Length; i++) if (sequences[i].Remaining <= 0) { slot = i; break; }
            }
            if (slot < 0) return; // every voice busy: skip rather than cut someone off

            uint h = Hash(e.SpeakerId);
            int length = e.Line != null ? e.Line.Length : 12;
            sequences[slot] = new Sequence
            {
                SpeakerId = e.SpeakerId,
                Remaining = Mathf.Clamp(length / 9, 2, 5),
                NextTime = Time.unscaledTime,
                Pitch = 0.9f + (h % 41u) / 100f,
                ClipIndex = (int)((h >> 8) % (uint)clips.Length)
            };
        }

        private void Update()
        {
            if (!started || !IsActive) return;
            bool paused = clock != null ? clock.IsPaused : Time.timeScale <= 0f;
            float now = Time.unscaledTime;
            for (int i = 0; i < sequences.Length; i++)
            {
                if (sequences[i].Remaining <= 0) continue;
                if (paused) { sequences[i].Remaining = 0; continue; }
                if (now < sequences[i].NextTime) continue;
                IResidentView view = views != null ? views.Get(sequences[i].SpeakerId) : null;
                if (view == null || !view.IsVisible) { sequences[i].Remaining = 0; continue; }
                Transform anchor = view.HeadAnchor != null ? view.HeadAnchor : view.Root;
                AudioSource source = sources[nextSource];
                nextSource = (nextSource + 1) % sources.Length;
                source.transform.position = anchor.position;
                source.pitch = sequences[i].Pitch * (0.96f + (float)random.NextDouble() * 0.08f);
                source.volume = volume;
                int clip = (sequences[i].ClipIndex + (sequences[i].Remaining & 1)) % clips.Length;
                if (clips[clip] != null) source.PlayOneShot(clips[clip]);
                sequences[i].Remaining--;
                sequences[i].NextTime = now + interval * (0.85f + (float)random.NextDouble() * 0.35f);
            }
        }

        private void StopAll()
        {
            if (sequences == null) return;
            for (int i = 0; i < sequences.Length; i++) sequences[i].Remaining = 0;
            for (int i = 0; i < sources.Length; i++) if (sources[i] != null) sources[i].Stop();
        }

        private static uint Hash(int id)
        {
            unchecked
            {
                uint x = (uint)id * 2654435761u;
                x ^= x >> 15;
                x *= 2246822519u;
                x ^= x >> 13;
                return x;
            }
        }
    }
}
