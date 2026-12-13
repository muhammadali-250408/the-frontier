using Frontier.Core;
using UnityEngine;

namespace Frontier.Contracts
{
    // Published by the Water module's gameplay layer (WS3.3) when the player's feet go in or out of water,
    // or their wading band changes. Consumers: Survival (wetness, cold), Audio, UI, Weapons (wet powder), Save.

    /// <summary>The player's feet went from dry into water.</summary>
    public struct PlayerEnteredWater : IGameEvent
    {
        /// <summary>Player feet position, world space.</summary>
        public Vector3 Position;
        /// <summary>The water entered.</summary>
        public WaterSample Water;
        /// <summary>Band on entry (usually <see cref="WadingBand.Splash"/>; deeper when jumping or falling in).</summary>
        public WadingBand Band;
    }

    /// <summary>The player's feet left the water.</summary>
    public struct PlayerExitedWater : IGameEvent
    {
        /// <summary>Player feet position, world space.</summary>
        public Vector3 Position;
        /// <summary>Deepest band reached while in the water, so Survival can decide how wet the player got.</summary>
        public WadingBand DeepestBand;
    }

    /// <summary>The player's wading band changed while in water (not published for the Dry transitions above).</summary>
    public struct PlayerWadingBandChanged : IGameEvent
    {
        public WadingBand Previous;
        public WadingBand Current;
        /// <summary>Player feet position, world space.</summary>
        public Vector3 Position;
        /// <summary>The water at the player's position.</summary>
        public WaterSample Water;
    }
}
