namespace Frontier.Contracts
{
    /// <summary>
    /// What the ground is made of at a point, from the terrain splat layers.
    /// Consumers: footstep audio, tracks, movement speed, horse footing, tool use.
    /// Values are explicit and stable because data assets and saves store them as integers:
    /// add new values at the end, never renumber.
    /// Water is not a surface: under a river or lake this returns the bed material.
    /// Ask <c>IWaterQuery</c> whether a point is wet.
    /// </summary>
    public enum SurfaceType : byte
    {
        Unknown = 0,
        Grass = 1,
        Dirt = 2,
        Mud = 3,
        Sand = 4,
        Gravel = 5,
        Rock = 6,
        Snow = 7,
        Ice = 8,
        /// <summary>Needles, leaf litter and moss under a forest canopy.</summary>
        ForestFloor = 9,
        /// <summary>Hard-packed desert soil (caliche, dry wash beds).</summary>
        Hardpan = 10,
    }
}
