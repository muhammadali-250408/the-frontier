using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Turns population counts into live agents and back. Phase 0 exposes only explicit spawn and despawn, which the
    /// debug console (<c>spawn elk 3</c>) and play-mode tests use; biome, season and time-of-day spawn tables come in
    /// WS 8.2. Main thread only. Fake: <c>FakeSpawnDirector</c>, which creates <c>FakeAnimalAgent</c>s in a herd.
    /// </summary>
    public interface ISpawnDirector
    {
        /// <summary>
        /// Spawns <paramref name="count"/> animals of <paramref name="speciesId"/> near <paramref name="position"/>.
        /// Two or more of a herding species form one herd. Returns the herd id, or the single agent's id for a
        /// solitary species, or 0 if the species is unknown or count is less than 1.
        /// </summary>
        int Spawn(string speciesId, Vector3 position, int count);

        /// <summary>Removes the agent without killing it (no carcass, no <see cref="AnimalKilled"/>). False if unknown.</summary>
        bool Despawn(int agentId);
    }
}
