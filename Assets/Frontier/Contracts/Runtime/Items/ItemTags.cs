namespace Frontier.Contracts
{
    /// <summary>
    /// Well-known item tags (see <see cref="ItemDefinition.Tags"/>). Modules may add their own tags; add a constant here
    /// when more than one module reads it, so spellings never drift.
    /// </summary>
    public static class ItemTags
    {
        public const string Food = "food";
        public const string Drink = "drink";
        public const string Meat = "meat";
        public const string Medicine = "medicine";
        public const string Fuel = "fuel";
        public const string Tinder = "tinder";
        public const string Material = "material";
        public const string Hide = "hide";
        public const string Pelt = "pelt";
        public const string TradeGood = "trade_good";
        public const string Clothing = "clothing";
        public const string Ammunition = "ammunition";
        public const string Firearm = "firearm";

        /// <summary>Any tool; also tag the specific kind below.</summary>
        public const string Tool = "tool";
        /// <summary>Knives and blades: skinning, butchering, carving. Recipes and <c>IHarvestable</c> match on this.</summary>
        public const string EdgeTool = "edge_tool";
        public const string ChoppingTool = "chopping_tool";
        public const string FireStarter = "fire_starter";
        public const string CookingVessel = "cooking_vessel";
        public const string WaterVessel = "water_vessel";

        /// <summary>
        /// The tag that lets an item go into an equipment slot: <c>equip_head</c>, <c>equip_torso_outer</c>,
        /// <c>equip_primary_weapon</c> and so on.
        /// </summary>
        public static string EquipTag(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Head: return "equip_head";
                case EquipSlot.TorsoInner: return "equip_torso_inner";
                case EquipSlot.TorsoOuter: return "equip_torso_outer";
                case EquipSlot.Hands: return "equip_hands";
                case EquipSlot.Legs: return "equip_legs";
                case EquipSlot.Feet: return "equip_feet";
                case EquipSlot.Belt: return "equip_belt";
                case EquipSlot.Back: return "equip_back";
                case EquipSlot.PrimaryWeapon: return "equip_primary_weapon";
                case EquipSlot.Sidearm: return "equip_sidearm";
                case EquipSlot.Hand: return "equip_hand";
                default: return null;
            }
        }
    }
}
