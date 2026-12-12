namespace Frontier.Contracts
{
    /// <summary>
    /// The coarse behaviour an animal is in, readable by any module (tracking, audio, UI, NPC hunters).
    /// Each LOD tier runs these at its own fidelity; Far and Abstract tiers only use Graze, Drink, BedDown, Travel.
    /// </summary>
    public enum AnimalBehaviour
    {
        Idle = 0,
        Graze = 1,
        Drink = 2,
        BedDown = 3,
        Travel = 4,
        /// <summary>Noticed something, head up, deciding.</summary>
        Alert = 5,
        Flee = 6,
        Stalk = 7,
        Chase = 8,
        Attack = 9,
        FeedOnKill = 10,
        /// <summary>Defending young or territory.</summary>
        Defend = 11,
        Dead = 12,
    }

    /// <summary>Role inside a herd or pack.</summary>
    public enum HerdRole
    {
        /// <summary>Not in a group (bears, cougars).</summary>
        Solitary = 0,
        /// <summary>Decides when and where the group moves.</summary>
        Leader = 1,
        /// <summary>Follows the leader after finishing its current action.</summary>
        Follower = 2,
        /// <summary>Watches while others graze; raises the alarm first.</summary>
        Sentinel = 3,
        Young = 4,
    }
}
