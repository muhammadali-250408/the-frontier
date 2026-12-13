namespace Frontier.Contracts
{
    /// <summary>Anything the player can use by looking at it and pressing interact: a door, a carcass, a campfire.</summary>
    public interface IInteractable
    {
        /// <summary>Short verb phrase shown on screen, e.g. "Light fire".</summary>
        string Prompt { get; }

        bool CanInteract(IPlayer player);

        void Interact(IPlayer player);
    }
}
