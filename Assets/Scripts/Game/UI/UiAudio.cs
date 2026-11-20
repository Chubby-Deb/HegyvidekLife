using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.UI
{
    /// <summary>
    /// The game's single non-speech sound service (<see cref="IAudioService"/>): short UI sounds from the skin (a random
    /// variant per play, same sound at most every 50 ms, round-robin over a few 2D sources) and the quiet day ambience loop
    /// that fades with <see cref="IWeatherService.Daylight01"/>. UI and ambience volumes are M8's own player preferences
    /// (<c>HL.UiVolume</c>, <c>HL.AmbienceVolume</c>); master volume is <see cref="GameSettings.MasterVolume"/> applied by
    /// M9 to the AudioListener. Created and registered by <see cref="UIRoot"/> in Awake. Uses unscaled time only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiAudio : MonoBehaviour, IAudioService
    {
        /// <summary>PlayerPrefs key of the UI sound volume 0…1.</summary>
        public const string UiVolumeKey = "HL.UiVolume";
        /// <summary>PlayerPrefs key of the ambience volume 0…1.</summary>
        public const string AmbienceVolumeKey = "HL.AmbienceVolume";

        private const int SourceCount = 4;
        private const float MinRepeatSeconds = 0.05f;
        private const float AmbienceBaseVolume = 0.32f;
        private const float AmbienceNightFactor = 0.12f;
        private const float AmbienceFadePerSecond = 0.25f;

        private readonly AudioSource[] sources = new AudioSource[SourceCount];
        private readonly Dictionary<int, UiSkin.SoundEntry> entries = new Dictionary<int, UiSkin.SoundEntry>();
        private readonly float[] lastPlayed = new float[16];
        private AudioSource ambienceSource;
        private int nextSource;
        private float uiVolume = 0.8f;
        private float ambienceVolume = 0.5f;
        private IWeatherService weather;
        private bool warnedEmpty;

        /// <summary>UI sound volume 0…1 (persisted).</summary>
        public float UiVolume
        {
            get { return uiVolume; }
            set { uiVolume = Mathf.Clamp01(value); SavePref(UiVolumeKey, uiVolume); }
        }

        /// <summary>Ambience volume 0…1 (persisted).</summary>
        public float AmbienceVolume
        {
            get { return ambienceVolume; }
            set { ambienceVolume = Mathf.Clamp01(value); SavePref(AmbienceVolumeKey, ambienceVolume); }
        }

        /// <summary>True when the skin delivered an ambience clip.</summary>
        public bool HasAmbience { get { return ambienceSource != null && ambienceSource.clip != null; } }

        /// <summary>Sets up the sources from the skin (call once, from UIRoot.Awake).</summary>
        public void Init(UiSkin skin)
        {
            uiVolume = PlayerPrefs.GetFloat(UiVolumeKey, 0.8f);
            ambienceVolume = PlayerPrefs.GetFloat(AmbienceVolumeKey, 0.5f);
            for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = -10f;

            for (int i = 0; i < SourceCount; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = false;
                s.spatialBlend = 0f;
                s.bypassReverbZones = true;
                s.priority = 64;
                sources[i] = s;
            }

            entries.Clear();
            if (skin != null)
            {
                var list = skin.Sounds;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].Clips != null && list[i].Clips.Length > 0) entries[(int)list[i].Sound] = list[i];
                }
            }

            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.playOnAwake = false;
            ambienceSource.loop = true;
            ambienceSource.spatialBlend = 0f;
            ambienceSource.priority = 200;
            ambienceSource.volume = 0f;
            ambienceSource.clip = skin != null ? skin.Ambience : null;
            if (ambienceSource.clip != null) ambienceSource.Play();
            else HLLog.Warn("UI: no ambience clip in the skin; the day ambience is silent");

            if (entries.Count == 0) HLLog.Warn("UI: the skin has no UI sound clips (run UIBuilder); UI sounds are silent");
        }

        /// <inheritdoc/>
        public void Play(UiSound sound)
        {
            UiSkin.SoundEntry entry;
            if (!entries.TryGetValue((int)sound, out entry))
            {
                if (!warnedEmpty && entries.Count > 0)
                {
                    warnedEmpty = true;
                    HLLog.Warn("UI: no clip for sound " + sound);
                }
                return;
            }
            int index = (int)sound;
            float now = Time.unscaledTime;
            if (index >= 0 && index < lastPlayed.Length)
            {
                if (now - lastPlayed[index] < MinRepeatSeconds) return;
                lastPlayed[index] = now;
            }
            AudioClip clip = entry.Clips[entry.Clips.Length == 1 ? 0 : Random.Range(0, entry.Clips.Length)];
            if (clip == null) return;
            var source = sources[nextSource];
            nextSource = (nextSource + 1) % SourceCount;
            if (source == null) return;
            source.pitch = Random.Range(0.97f, 1.03f);
            source.PlayOneShot(clip, Mathf.Clamp01(entry.Volume <= 0f ? 1f : entry.Volume) * uiVolume);
        }

        private void Update()
        {
            if (ambienceSource == null || ambienceSource.clip == null) return;
            if (weather == null) Services.TryGet(out weather);
            float daylight = weather != null ? weather.Daylight01 : 1f;
            float target = ambienceVolume * AmbienceBaseVolume * Mathf.Lerp(AmbienceNightFactor, 1f, daylight);
            float current = ambienceSource.volume;
            if (!Mathf.Approximately(current, target))
                ambienceSource.volume = Mathf.MoveTowards(current, target, AmbienceFadePerSecond * Time.unscaledDeltaTime);
        }

        /// <summary>Writes the volume preferences to disk (called when the settings menu closes).</summary>
        public void Flush() { PlayerPrefs.Save(); }

        private static void SavePref(string key, float value) { PlayerPrefs.SetFloat(key, value); }
    }
}
