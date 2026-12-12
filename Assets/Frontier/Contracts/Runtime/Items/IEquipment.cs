namespace Frontier.Contracts
{
    /// <summary>
    /// Body and weapon slots. Clothing layers follow the survival research: inner and outer torso layers,
    /// head, hands, legs, feet. An item fits a slot when it has <see cref="ItemTags.EquipTag"/> for it.
    /// </summary>
    public enum EquipSlot
    {
        Head = 0,
        TorsoInner = 1,
        TorsoOuter = 2,
        Hands = 3,
        Legs = 4,
        Feet = 5,
        /// <summary>Cartridge belt, knife sheath, possibles bag.</summary>
        Belt = 6,
        /// <summary>Bedroll or pack frame.</summary>
        Back = 7,
        /// <summary>Long gun carried on a sling.</summary>
        PrimaryWeapon = 8,
        /// <summary>Holstered revolver.</summary>
        Sidearm = 9,
        /// <summary>What is in the player's hands right now (weapon, tool, torch, lantern).</summary>
        Hand = 10,
    }

    /// <summary>
    /// What a character is wearing and carrying in hand. The player's equipment is a service:
    /// <c>Services.Get&lt;IEquipment&gt;()</c>. Equipped items leave the inventory they came from and count
    /// toward carried weight through <see cref="TotalWeightKg"/>. Survival reads clothing from here for insulation;
    /// weapons read <see cref="EquipSlot.Hand"/>. Publishes <see cref="ItemEquipped"/> and <see cref="ItemUnequipped"/>.
    /// Main thread only. <c>Frontier.Fakes.FakeEquipment</c> is the stand-in.
    /// </summary>
    public interface IEquipment
    {
        /// <summary>The item in <paramref name="slot"/>, or <see cref="InventorySlot.Empty"/>.</summary>
        InventorySlot Get(EquipSlot slot);

        bool IsOccupied(EquipSlot slot);

        /// <summary>True if <paramref name="itemId"/> is an item with the equip tag for <paramref name="slot"/>.</summary>
        bool CanEquip(string itemId, EquipSlot slot);

        /// <summary>
        /// Moves one unit from <paramref name="from"/>'s slot <paramref name="inventorySlotIndex"/> into <paramref name="slot"/>.
        /// If the equipment slot is occupied, the old item goes back into <paramref name="from"/>; if it does not fit, nothing changes.
        /// </summary>
        bool TryEquip(IInventory from, int inventorySlotIndex, EquipSlot slot);

        /// <summary>Moves the item into <paramref name="to"/>. False (and nothing changes) if the slot is empty or it does not fit.</summary>
        bool TryUnequip(EquipSlot slot, IInventory to);

        /// <summary>Sets the condition of the equipped item (wear from use or weather). False if the slot is empty.</summary>
        bool SetCondition(EquipSlot slot, float condition01);

        /// <summary>Weight of everything equipped, in kilograms.</summary>
        float TotalWeightKg { get; }
    }
}
