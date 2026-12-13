using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Anything an animal can see: the player, NPCs, horses, other animals. The player module implements this for
    /// the player (visibility from stance, cover, clothing and light); wildlife implements it for every animal.
    /// Main thread only. Values are read every perception tick, so keep the getters cheap.
    /// </summary>
    public interface IPerceivable
    {
        /// <summary>Stable non-zero id for the lifetime of the object. Used as <see cref="PerceivedStimulus.SourceId"/>.</summary>
        int PerceivableId { get; }

        PerceivableKind Kind { get; }

        /// <summary>World position of the eyes/head area other agents look at, metres.</summary>
        Vector3 Position { get; }

        /// <summary>World velocity in metres per second. Motion-sensitive species notice moving targets sooner.</summary>
        Vector3 VelocityMetresPerSecond { get; }

        /// <summary>
        /// How visible the target is before distance and the viewer's eyesight are applied, 0 (invisible) to 1
        /// (standing in the open at noon). The implementer folds in stance, cover, vegetation and light level.
        /// </summary>
        float Visibility01 { get; }
    }

    /// <summary>
    /// Spatial lookup of every registered <see cref="IPerceivable"/>, so a sight check does not need physics queries
    /// against every collider. Owned by wildlife, also used by NPC perception later. Main thread only.
    /// Fake: <c>FakePerceivableRegistry</c>, a linear list scan.
    /// </summary>
    public interface IPerceivableRegistry
    {
        void Register(IPerceivable perceivable);
        void Unregister(IPerceivable perceivable);

        /// <summary>
        /// Clears <paramref name="results"/> and fills it with registered perceivables within
        /// <paramref name="radiusMetres"/> of <paramref name="centre"/>. Returns the count. No allocation.
        /// </summary>
        int QueryNearby(Vector3 centre, float radiusMetres, System.Collections.Generic.List<IPerceivable> results);
    }
}
