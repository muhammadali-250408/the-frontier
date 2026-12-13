using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// What to play and where. Pass to <see cref="IAudioService.Play"/>. Build with the static helpers:
    /// <c>SoundRequest.At("audio.rifle.springfield_shot", muzzle).From(playerId)</c>.
    /// <para>Whether the sound loops, its bus, distances and AI loudness come from the <see cref="AudioEventDefinition"/>.</para>
    /// </summary>
    public struct SoundRequest
    {
        /// <summary>Id of an <see cref="AudioEventDefinition"/>, e.g. "audio.footstep.gravel".</summary>
        public string EventId;

        /// <summary>World position, metres. Ignored for 2D events and when <see cref="Attach"/> is set.</summary>
        public Vector3 Position;

        /// <summary>Optional transform to follow (a looping campfire, a galloping horse). Null = stays at <see cref="Position"/>.</summary>
        public Transform Attach;

        /// <summary>
        /// Volume change in dB on top of the definition, default 0. Negative is quieter: -6 dB is half the amplitude
        /// (a crouched footstep), -20 dB a tenth. The same offset applies to the AI noise loudness, so a quieter sound
        /// carries less far for animals too. Clamped to at most +12 dB.
        /// </summary>
        public float VolumeOffsetDb;

        /// <summary>Who made the sound: the emitter's <see cref="IPerceivable.PerceivableId"/>, 0 if none. Copied into the AI noise.</summary>
        public int SourceId;

        /// <summary>
        /// Default false: if the event is heard by AI, the audio service emits the noise to <see cref="INoiseService"/>.
        /// Set true when the caller emits its own noise for this sound (so it is not heard twice) or the sound is
        /// purely for the player (UI, memories, the player's heartbeat).
        /// </summary>
        public bool SuppressNoise;

        public const float MaxVolumeOffsetDb = 12f;

        /// <summary><see cref="VolumeOffsetDb"/> clamped to at most <see cref="MaxVolumeOffsetDb"/>.</summary>
        public float EffectiveOffsetDb => Mathf.Min(VolumeOffsetDb, MaxVolumeOffsetDb);

        /// <summary>Linear gain for <see cref="EffectiveOffsetDb"/> (0 dB = 1, -6 dB ≈ 0.5).</summary>
        public float LinearGain => Mathf.Pow(10f, EffectiveOffsetDb / 20f);

        public static SoundRequest At(string eventId, Vector3 position)
        {
            return new SoundRequest { EventId = eventId, Position = position };
        }

        /// <summary>For 2D events (UI, stingers). Also fine for 3D events that should play at the listener.</summary>
        public static SoundRequest TwoD(string eventId)
        {
            return new SoundRequest { EventId = eventId };
        }

        public static SoundRequest Following(string eventId, Transform target)
        {
            return new SoundRequest { EventId = eventId, Attach = target, Position = target != null ? target.position : Vector3.zero };
        }

        public SoundRequest From(int sourceId) { var r = this; r.SourceId = sourceId; return r; }

        public SoundRequest WithOffsetDb(float offsetDb) { var r = this; r.VolumeOffsetDb = offsetDb; return r; }

        public SoundRequest WithoutNoise() { var r = this; r.SuppressNoise = true; return r; }

        /// <summary>Current world position: the attached transform's if any, else <see cref="Position"/>.</summary>
        public Vector3 ResolvePosition() => Attach != null ? Attach.position : Position;
    }
}
