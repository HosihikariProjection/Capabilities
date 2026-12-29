using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player moved an item stack into or out of a container block.</summary>
/// <remarks>
/// Published once per changed stack after a successful container transaction (for example a
/// chest, barrel, shulker box or hopper); a transaction that changes several stacks publishes
/// one event per stack. The transaction-level <see cref="ContainerTransactionChangingEvent"/> is
/// raised before execution and can cancel the transaction or change a moved quantity; a cancelled
/// transaction publishes no event from this class. Player-inventory rearrangements, item drops
/// and pickups, and crafting are not container transactions; player-inventory slot changes
/// publish <see cref="InventoryClickEvent"/> instead. This event is a read-only observation: it
/// cannot cancel the transfer. It is published on Endstone and the self-hosted Bedrock carrier;
/// LeviLamina does not publish it yet. <see cref="ContainerType"/> is the container block's identifier
/// when the carrier can resolve it, and empty otherwise. <see cref="Slot"/> is the carrier's
/// container-side slot index when available, and <see cref="PlayerSlot"/> the paired
/// player-inventory slot when the carrier can pair one; both default to <c>-1</c>. Entity-owned
/// containers (armor stands, item frames) publish <see cref="EntityContainerTransactionEvent"/>
/// instead.
/// </remarks>
public sealed class ContainerTransactionEvent : ExtensionEvent
{
    /// <summary>Creates the event for one changed item stack.</summary>
    public ContainerTransactionEvent(
        IPlayerView player,
        string world,
        int x,
        int y,
        int z,
        string itemType,
        int amount,
        ContainerTransactionAction action,
        string containerType = "",
        int slot = -1,
        int playerSlot = -1,
        ItemMetaSnapshot? meta = null
    )
    {
        ValidateAction(action);
        if (slot < -1)
        {
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "Unknown slot value.");
        }

        if (playerSlot < -1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(playerSlot),
                playerSlot,
                "Unknown slot value."
            );
        }

        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        ItemType = itemType ?? throw new ArgumentNullException(nameof(itemType));
        Amount = amount;
        Action = action;
        ContainerType = containerType ?? throw new ArgumentNullException(nameof(containerType));
        Slot = slot;
        PlayerSlot = playerSlot;
        Meta = meta ?? ItemMetaSnapshot.Empty;
    }

    /// <summary>The player that moved the stack.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the container was in.</summary>
    public string World { get; }

    /// <summary>The container block's x coordinate.</summary>
    public int X { get; }

    /// <summary>The container block's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The container block's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The moved stack's identifier, for example <c>minecraft:stone</c>.</summary>
    public string ItemType { get; }

    /// <summary>The number of items the stack changed by.</summary>
    public int Amount { get; }

    /// <summary>Whether the stack went into the container or came out of it.</summary>
    public ContainerTransactionAction Action { get; }

    /// <summary>
    /// The container block's identifier, for example <c>minecraft:chest</c>; empty when the
    /// carrier could not resolve it.
    /// </summary>
    public string ContainerType { get; }

    /// <summary>
    /// The container-side slot index the stack changed in, or <c>-1</c> when the carrier could
    /// not report one.
    /// </summary>
    /// <remarks>
    /// The index is the carrier's own container slot (for example a chest slot), reported as-is
    /// without a double-chest or UI remapping. Carriers that cannot supply the index leave it at
    /// <c>-1</c>.
    /// </remarks>
    public int Slot { get; }

    /// <summary>
    /// The player-inventory slot paired with the container-side change, or <c>-1</c> when the
    /// carrier could not pair one uniquely.
    /// </summary>
    /// <remarks>
    /// Populated on Endstone when the shim finds exactly one matching player-inventory action in
    /// the same transaction; swaps and multi-slot transactions that cannot be paired uniquely
    /// leave it at <c>-1</c>. The player-side index is the carrier's own slot index.
    /// </remarks>
    public int PlayerSlot { get; }

    /// <summary>The moved stack's metadata snapshot; empty when the carrier reported none.</summary>
    public ItemMetaSnapshot Meta { get; }

    private static void ValidateAction(ContainerTransactionAction action)
    {
        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown transaction action.");
        }
    }
}
