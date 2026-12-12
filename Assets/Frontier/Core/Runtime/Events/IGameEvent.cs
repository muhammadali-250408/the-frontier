namespace Frontier.Core
{
    /// <summary>
    /// Marker for every event published on the event bus. Events are plain structs:
    /// <c>public struct AnimalKilled : IGameEvent { ... }</c>.
    /// Owned by the event bus workstream from Phase 0 onwards.
    /// </summary>
    public interface IGameEvent { }
}
