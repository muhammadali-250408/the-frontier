using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>Why a recipe cannot be crafted right now. <see cref="None"/> = it can.</summary>
    public enum CraftBlockReason
    {
        None = 0,
        /// <summary>No <see cref="RecipeDefinition"/> with this id in the catalog.</summary>
        UnknownRecipe = 1,
        /// <summary>The recipe exists but the crafter has not learned it.</summary>
        NotLearned = 2,
        MissingInputs = 3,
        /// <summary>No item with a required tool tag in the source inventory.</summary>
        MissingTool = 4,
        /// <summary>The required station (campfire, smoking rack...) is not in range.</summary>
        MissingStation = 5,
        /// <summary>The outputs would not fit in the destination.</summary>
        NoRoomForOutputs = 6,
    }

    /// <summary>Where a craft takes its inputs from and puts its outputs.</summary>
    public struct CraftingContext
    {
        /// <summary>Inventory that supplies inputs and tools (normally the player's).</summary>
        public IInventory Source;

        /// <summary>Inventory that receives outputs. Null = <see cref="Source"/>.</summary>
        public IInventory Destination;

        /// <summary>Station tags in range of the crafter, e.g. <c>campfire</c>, <c>smoking_rack</c>, <c>tanning_frame</c>.
        /// The camp and fire module reports these. Null = none.</summary>
        public IReadOnlyList<string> StationsInRange;

        /// <summary>Who is crafting; <c>player</c> in single player.</summary>
        public string CrafterId;

        public CraftingContext(IInventory source, IReadOnlyList<string> stationsInRange = null,
            IInventory destination = null, string crafterId = "player")
        {
            Source = source;
            Destination = destination;
            StationsInRange = stationsInRange;
            CrafterId = crafterId;
        }
    }

    /// <summary>Answer to "can I craft this?". When blocked, <see cref="MissingId"/> names the first missing thing
    /// (an item id, a tool tag or a station tag) so the UI can show it.</summary>
    public struct CraftCheck
    {
        public CraftBlockReason Reason;
        public string MissingId;
        /// <summary>For <see cref="CraftBlockReason.MissingInputs"/>: how many more units are needed.</summary>
        public int MissingCount;

        public bool CanCraft => Reason == CraftBlockReason.None;

        public static CraftCheck Ok => default;

        public static CraftCheck Blocked(CraftBlockReason reason, string missingId = null, int missingCount = 0) =>
            new CraftCheck { Reason = reason, MissingId = missingId, MissingCount = missingCount };

        public override string ToString() => CanCraft ? "OK" : $"{Reason} {MissingId} {MissingCount}".TrimEnd();
    }

    /// <summary>What a successful craft produced.</summary>
    public struct CraftResult
    {
        public string RecipeId;
        public ItemStack[] Outputs;

        /// <summary>In-game seconds the craft takes (<see cref="RecipeDefinition.CraftSeconds"/>). The service does not
        /// advance the clock; the caller plays the action and advances or skips game time.</summary>
        public float CraftSeconds;
    }

    /// <summary>
    /// Checks and performs crafts described by <see cref="RecipeDefinition"/>s, and tracks which recipes the player knows.
    /// Registered as a service: <c>Services.Get&lt;ICraftingService&gt;()</c>. Main thread only.
    /// Implemented by the Crafting module (WS7.2); <c>Frontier.Fakes.FakeCraftingService</c> is the stand-in.
    /// <para><b>Rules:</b> checks run in the order learned → station → tools → inputs → output room, and report the first
    /// failure. A craft is atomic: if anything is missing nothing is consumed. Inputs are consumed least fresh first.
    /// Tools are matched by tag and not consumed. Outputs are new and fully fresh. Success publishes
    /// <see cref="ItemCrafted"/> (plus the inventories' own <see cref="ItemRemoved"/>/<see cref="ItemAdded"/>).</para>
    /// </summary>
    public interface ICraftingService
    {
        bool IsLearned(string recipeId);

        /// <summary>Marks a recipe as known and publishes <see cref="RecipeLearned"/>. False if unknown id or already learned.</summary>
        bool Learn(string recipeId);

        /// <summary>Every learned recipe id, in id order.</summary>
        IReadOnlyList<string> LearnedRecipeIds { get; }

        CraftCheck Check(string recipeId, in CraftingContext context);

        bool TryCraft(string recipeId, in CraftingContext context, out CraftResult result, out CraftCheck check);

        /// <summary>Appends every learned recipe that <see cref="Check"/> would allow right now (for the crafting menu).</summary>
        void FindCraftable(in CraftingContext context, List<RecipeDefinition> results);
    }
}
