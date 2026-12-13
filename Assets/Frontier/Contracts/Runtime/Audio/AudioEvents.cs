using Frontier.Core;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>The score moved to a new state. UI and debug overlays listen.</summary>
    public struct MusicStateChanged : IGameEvent
    {
        public MusicState From;
        public MusicState To;
        /// <summary>Reason of the request that won, or why it was released.</summary>
        public string Reason;
    }

    /// <summary>
    /// A sound with a caption started (accessibility: sound captions and directional hints for deaf and
    /// hard-of-hearing players). Only published for <see cref="AudioEventDefinition"/>s with a caption.
    /// </summary>
    public struct SoundCaptioned : IGameEvent
    {
        public string EventId;
        public string Caption;
        public Vector3 Position;
        /// <summary>False for 2D sounds, which have no direction.</summary>
        public bool Spatial;
    }
}
