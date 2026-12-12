using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// The smell channel. Scent sources (the player, NPCs, camps, carcasses, predators) register and update their
    /// position; animals sample the scent field at their nose. Scent travels downwind, so the real service reads
    /// wind from the weather module and a hunter approaching from upwind is smelled from much farther away.
    /// <para>Main thread only. Sources update their position at most once per SimTick; sampling is cheap.</para>
    /// <para>Fake: <c>FakeScentService</c> uses a settable wind vector and a simple elongated plume.</para>
    /// </summary>
    public interface IScentService
    {
        /// <summary>Adds or moves a source. <paramref name="strength01"/>: 1 is an unwashed person, 0.2 a scent-masked hunter.</summary>
        void SetSource(int sourceId, PerceivableKind kind, Vector3 position, float strength01);

        void RemoveSource(int sourceId);

        /// <summary>
        /// Strongest scent at <paramref name="position"/>, 0 to 1 before the species' own sensitivity is applied.
        /// Returns 0 and leaves <paramref name="strongest"/> default when nothing reaches this point.
        /// </summary>
        float Sample01(Vector3 position, out ScentSample strongest);
    }

    /// <summary>The source that dominates a scent sample.</summary>
    public struct ScentSample
    {
        public int SourceId;
        public PerceivableKind Kind;
        /// <summary>Where the source actually is. Agents should only use the direction (upwind), not this exact point.</summary>
        public Vector3 SourcePosition;
        public float Strength01;
    }
}
