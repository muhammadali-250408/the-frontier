namespace Frontier.Contracts
{
    /// <summary>The player's body state. Swimming is set by the water module, Mounted by the horse module (later phases).</summary>
    public enum PlayerStance
    {
        Standing = 0,
        Crouching = 1,
        Swimming = 2,
        Mounted = 3,
    }
}
