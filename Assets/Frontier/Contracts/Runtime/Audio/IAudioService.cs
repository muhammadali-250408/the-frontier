namespace Frontier.Contracts
{
    /// <summary>
    /// Plays sound effects by event id. Owned by the Audio module; <c>FakeAudioService</c> in Frontier.Fakes records
    /// requests without playing anything.
    /// <para>Main thread only. Cheap to call every frame (no allocation); fire-and-forget for one-shots.</para>
    /// <para>AI hearing: when the event's <see cref="AudioEventDefinition.NoiseLoudnessDb"/> is above 0 and the request
    /// does not set <see cref="SoundRequest.SuppressNoise"/>, <see cref="Play"/> also calls <see cref="INoiseService.Emit"/>
    /// with the request's position and source id. Emitters therefore just play the sound; they call
    /// <see cref="INoiseService"/> directly only for noises with no audible sound (off-screen simulation).
    /// Noise is emitted even when the sound is culled for distance (the player cannot hear it but an elk can),
    /// but not when it is on cooldown or the id is unknown.</para>
    /// </summary>
    public interface IAudioService
    {
        /// <summary>
        /// Starts a sound. One-shots end by themselves; looping events play until <see cref="Stop"/>.
        /// Returns <see cref="SoundHandle.None"/> if nothing started (unknown id, or still on cooldown). At the instance
        /// limit the oldest instance of the event is stopped to make room.
        /// Unknown ids log a warning once per id.
        /// </summary>
        SoundHandle Play(SoundRequest request);

        /// <summary>Stops a sound, fading out over <paramref name="fadeSeconds"/> (real seconds). False if it was not playing.</summary>
        bool Stop(SoundHandle handle, float fadeSeconds = 0f);

        /// <summary>True while the sound is audible or fading out.</summary>
        bool IsPlaying(SoundHandle handle);

        /// <summary>Moves a playing sound that is not attached to a transform. False if it is not playing.</summary>
        bool SetPosition(SoundHandle handle, UnityEngine.Vector3 position);

        /// <summary>Changes a playing sound's volume offset in dB (a fire dying down). Does not re-emit AI noise. False if it is not playing.</summary>
        bool SetVolumeOffsetDb(SoundHandle handle, float offsetDb);

        /// <summary>Player-facing volume per bus, 0..1. Saved by the settings menu, not by game saves.</summary>
        float GetBusVolume01(AudioBus bus);

        void SetBusVolume01(AudioBus bus, float volume01);

        /// <summary>The mix state blended toward, see <see cref="AudioSnapshot"/>.</summary>
        AudioSnapshot Snapshot { get; }

        /// <summary>Blend the whole mix to <paramref name="snapshot"/> over <paramref name="fadeSeconds"/> real seconds.</summary>
        void SetSnapshot(AudioSnapshot snapshot, float fadeSeconds = 0.5f);

        /// <summary>Stops every sound (loading a save, returning to menu). Music and ambience are separate services.</summary>
        void StopAll();
    }
}
