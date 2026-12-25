namespace Hosihikari.Extension.Event;

/// <summary>The hand a player used for an item action.</summary>
/// <remarks>
/// The values match Endstone's <c>EquipmentSlot</c> values for the two hands.
/// </remarks>
public enum PlayerHand
{
    /// <summary>The player's main hand.</summary>
    MainHand = 0,

    /// <summary>The player's off hand.</summary>
    OffHand = 1,
}
