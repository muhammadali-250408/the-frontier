using System;

namespace Frontier.Contracts
{
    /// <summary>Mixer groups. Every sound plays on exactly one bus; the options menu sets a volume per bus.</summary>
    public enum AudioBus
    {
        Sfx = 0,
        Ambience = 1,
        Music = 2,
        Voice = 3,
        Ui = 4,
    }

    /// <summary>
    /// Krause's soundscape split, used to group ambience layers so they can be ducked separately:
    /// animals fall silent after a gunshot (biophony) while wind and rain keep going (geophony).
    /// </summary>
    public enum SoundscapeLayer
    {
        /// <summary>Animal chorus: birds, insects, frogs, distant elk and coyotes.</summary>
        Biophony = 0,
        /// <summary>Wind, rain, rivers, thunder, rockfall.</summary>
        Geophony = 1,
        /// <summary>People: distant axes, wagons, camp chatter, a settlement's bell.</summary>
        Anthrophony = 2,
    }

    /// <summary>Whole-mix states the audio module blends between (reverb, low-pass, bus ducking).</summary>
    public enum AudioSnapshot
    {
        Default = 0,
        /// <summary>Crouched and stalking: ambience and music duck, nearby detail comes up.</summary>
        Stealth = 1,
        /// <summary>Inside a cabin, tent or trading post: outdoor layers muffled.</summary>
        Interior = 2,
        /// <summary>Head under water.</summary>
        Underwater = 3,
        /// <summary>Ringing ears after a close gunshot or explosion.</summary>
        Deafened = 4,
        /// <summary>Pause or main menu: world muffled, UI and music clear.</summary>
        Menu = 5,
    }

    /// <summary>Bit mask of <see cref="Frontier.Core.Season"/> values, for ambience layers that only play in some seasons.</summary>
    [Flags]
    public enum SeasonMask
    {
        None = 0,
        Spring = 1 << 0,
        Summer = 1 << 1,
        Autumn = 1 << 2,
        Winter = 1 << 3,
        All = Spring | Summer | Autumn | Winter,
    }

    public static class SeasonMaskExtensions
    {
        public static bool Contains(this SeasonMask mask, Frontier.Core.Season season)
        {
            return (mask & (SeasonMask)(1 << (int)season)) != 0;
        }
    }

    /// <summary>
    /// Identifies one playing sound. <c>default</c> is <see cref="None"/> (nothing played, for example an unknown id,
    /// the instance limit was hit, or the sound is on cooldown). Handles are never reused within a session.
    /// </summary>
    public readonly struct SoundHandle : IEquatable<SoundHandle>
    {
        public static readonly SoundHandle None = default;

        public readonly int Value;

        public SoundHandle(int value) { Value = value; }

        public bool IsValid => Value != 0;

        public bool Equals(SoundHandle other) => Value == other.Value;
        public override bool Equals(object obj) => obj is SoundHandle other && Equals(other);
        public override int GetHashCode() => Value;
        public override string ToString() => IsValid ? "sound#" + Value : "sound#none";

        public static bool operator ==(SoundHandle a, SoundHandle b) => a.Value == b.Value;
        public static bool operator !=(SoundHandle a, SoundHandle b) => a.Value != b.Value;
    }
}
