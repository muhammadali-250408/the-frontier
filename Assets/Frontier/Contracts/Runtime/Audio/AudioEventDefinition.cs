using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// One kind of sound: "audio.rifle.springfield_shot", "audio.footstep.gravel", "audio.ambience.rain_bed".
    /// Gameplay code plays it by id through <see cref="IAudioService.Play"/>; the audio module owns the clips and mixing.
    /// <para>Noise for AI: if <see cref="NoiseLoudnessDb"/> is above 0, playing this event also emits a
    /// <see cref="NoiseEmission"/> on <see cref="INoiseService"/> (done by the audio service, see
    /// <see cref="SoundRequest.SuppressNoise"/>), so loudness is authored once, next to the sound.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/Audio/Audio Event", fileName = "Audio_New", order = 0)]
    public class AudioEventDefinition : Definition
    {
        public const string Prefix = "audio";

        [Tooltip("Variations. One is picked at random (no immediate repeats) each time the event plays.")]
        [SerializeField] private List<AudioClip> clips = new List<AudioClip>();

        [SerializeField] private AudioBus bus = AudioBus.Sfx;

        [Tooltip("Base volume 0..1, before bus and request scaling.")]
        [Range(0f, 1f)]
        [SerializeField] private float volume01 = 1f;

        [Tooltip("Random pitch spread, in semitones either way.")]
        [Range(0f, 12f)]
        [SerializeField] private float pitchJitterSemitones = 0.5f;

        [Tooltip("Loops until stopped (beds, fires, rivers). Otherwise plays once.")]
        [SerializeField] private bool loop;

        [Tooltip("3D sound at a world position. Off = 2D (UI, music stingers, the player's own breathing).")]
        [SerializeField] private bool spatial = true;

        [Tooltip("Full volume inside this distance, metres.")]
        [Min(0.01f)]
        [SerializeField] private float minDistanceMetres = 1f;

        [Tooltip("Inaudible beyond this distance, metres. Gunshots carry kilometres; footsteps tens of metres.")]
        [Min(0.01f)]
        [SerializeField] private float maxDistanceMetres = 50f;

        [Tooltip("Most instances playing at once. 0 = no limit. The oldest is stolen when the limit is hit.")]
        [Min(0)]
        [SerializeField] private int maxInstances = 8;

        [Tooltip("Ignore new plays within this many seconds of the last one (rapid-fire footsteps, UI clicks).")]
        [Min(0f)]
        [SerializeField] private float cooldownSeconds;

        [Header("Heard by AI")]
        [Tooltip("dB SPL at 1 m that animals and NPCs hear. 0 = not heard by AI. See NoiseEmission for reference levels.")]
        [Range(0f, 200f)]
        [SerializeField] private float noiseLoudnessDb;

        [SerializeField] private NoiseKind noiseKind = NoiseKind.Other;

        [Header("Accessibility")]
        [Tooltip("Caption shown when sound captions are on, e.g. \"[Rifle shot, east]\". Empty = no caption.")]
        [SerializeField] private string caption;

        public override string IdPrefix => Prefix;

        public IReadOnlyList<AudioClip> Clips => clips;
        public AudioBus Bus => bus;
        public float Volume01 => volume01;
        public float PitchJitterSemitones => pitchJitterSemitones;
        public bool Loop => loop;
        public bool Spatial => spatial;
        public float MinDistanceMetres => minDistanceMetres;
        public float MaxDistanceMetres => maxDistanceMetres;
        public int MaxInstances => maxInstances;
        public float CooldownSeconds => cooldownSeconds;
        public float NoiseLoudnessDb => noiseLoudnessDb;
        public NoiseKind NoiseKind => noiseKind;
        public string Caption => caption;

        /// <summary>True if playing this event should alert animals and NPCs.</summary>
        public bool IsHeardByAi => noiseLoudnessDb > 0f;

        /// <summary>
        /// Builds the AI noise for one play of this event. Returns false if the event is not heard by AI or the offset
        /// makes it silent. <paramref name="volumeOffsetDb"/> is <see cref="SoundRequest.EffectiveOffsetDb"/>.
        /// </summary>
        public bool TryMakeNoise(Vector3 position, int sourceId, double timeSeconds, float volumeOffsetDb, out NoiseEmission noise)
        {
            noise = default;
            if (!IsHeardByAi) return false;
            float db = noiseLoudnessDb + Mathf.Min(volumeOffsetDb, SoundRequest.MaxVolumeOffsetDb);
            if (db <= 0f) return false;
            noise = new NoiseEmission(position, db, noiseKind, sourceId, timeSeconds);
            return true;
        }

        public override void Validate(List<string> errors)
        {
            base.Validate(errors);
            if (clips.Count == 0) errors.Add($"{Describe()}: needs at least one clip.");
            for (int i = 0; i < clips.Count; i++)
                if (clips[i] == null) errors.Add($"{Describe()}: clip {i} is empty.");
            if (spatial && maxDistanceMetres <= minDistanceMetres)
                errors.Add($"{Describe()}: maxDistanceMetres ({maxDistanceMetres}) must be greater than minDistanceMetres ({minDistanceMetres}).");
            if (maxInstances < 0) errors.Add($"{Describe()}: maxInstances must be >= 0.");
            if (cooldownSeconds < 0f) errors.Add($"{Describe()}: cooldownSeconds must be >= 0.");
            if (noiseLoudnessDb < 0f || noiseLoudnessDb > 200f) errors.Add($"{Describe()}: noiseLoudnessDb must be 0..200.");
            if (loop && cooldownSeconds > 0f) errors.Add($"{Describe()}: a looping event cannot have a cooldown.");
        }

        /// <summary>For tests and editor tooling only. Values are not clamped so tests can check validation.</summary>
        public void SetForAuthoring(AudioBus bus, bool loop, bool spatial, float minDistanceMetres, float maxDistanceMetres,
            int maxInstances = 8, float cooldownSeconds = 0f, float noiseLoudnessDb = 0f, NoiseKind noiseKind = NoiseKind.Other)
        {
            this.bus = bus;
            this.loop = loop;
            this.spatial = spatial;
            this.minDistanceMetres = minDistanceMetres;
            this.maxDistanceMetres = maxDistanceMetres;
            this.maxInstances = maxInstances;
            this.cooldownSeconds = cooldownSeconds;
            this.noiseLoudnessDb = noiseLoudnessDb;
            this.noiseKind = noiseKind;
        }

        /// <summary>For tests and editor tooling only.</summary>
        public void AddClipForAuthoring(AudioClip clip) => clips.Add(clip);

        /// <summary>For tests and editor tooling only.</summary>
        public void SetCaptionForAuthoring(string caption) => this.caption = caption;
    }
}
