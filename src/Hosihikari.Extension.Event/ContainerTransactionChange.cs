namespace Hosihikari.Extension.Event;

/// <summary>One container-side stack change in a container transaction.</summary>
/// <remarks>
/// Appears in <see cref="ContainerTransactionChangingEvent.Changes"/>. The change describes the
/// stack on the container side; <see cref="PlayerSlot"/> is the uniquely paired player-inventory
/// slot when the carrier could pair one, and <c>-1</c> otherwise. A handler may replace
/// <see cref="Amount"/> to request that the carrier move a different quantity before executing the
/// transaction; the carrier applies the replacement when it can rewrite the paired transaction
/// actions consistently and leaves the original quantity otherwise. Endstone and the self-hosted
/// Bedrock carrier publish this record; LeviLamina does not yet. This release supports quantity
/// writeback only: <see cref="ItemType"/> and <see cref="Meta"/> stay read-only.
/// </remarks>
public sealed class ContainerTransactionChange
{
    private int _amount;

    /// <summary>Creates one container-side stack change.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="amount"/> is less than 1, or <paramref name="slot"/> or
    /// <paramref name="playerSlot"/> is less than -1.
    /// </exception>
    /// <exception cref="ArgumentNullException"><paramref name="itemType"/> is <see langword="null"/>.</exception>
    public ContainerTransactionChange(
        string itemType,
        int amount,
        ContainerTransactionAction action,
        int slot = -1,
        int playerSlot = -1,
        ItemMetaSnapshot? meta = null
    )
    {
        ValidateAction(action);
        ValidateAmount(amount, nameof(amount));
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

        ItemType = itemType ?? throw new ArgumentNullException(nameof(itemType));
        _amount = amount;
        Action = action;
        Slot = slot;
        PlayerSlot = playerSlot;
        Meta = meta ?? ItemMetaSnapshot.Empty;
    }

    /// <summary>The moved stack's identifier, for example <c>minecraft:stone</c>.</summary>
    public string ItemType { get; }

    /// <summary>
    /// The number of items the stack changes by. Replacing it asks the carrier to move that many
    /// items instead; the value must stay at least 1.
    /// </summary>
    public int Amount
    {
        get => _amount;
        set
        {
            ValidateAmount(value, nameof(value));
            _amount = value;
        }
    }

    /// <summary>Whether the stack goes into the container or comes out of it.</summary>
    public ContainerTransactionAction Action { get; }

    /// <summary>
    /// The container-side slot index the stack changes in, or <c>-1</c> when the carrier could
    /// not report one.
    /// </summary>
    public int Slot { get; }

    /// <summary>
    /// The player-inventory slot paired with the container-side change, or <c>-1</c> when the
    /// carrier could not pair one uniquely.
    /// </summary>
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

    private static void ValidateAmount(int amount, string parameterName)
    {
        if (amount < 1)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                amount,
                "A changed stack must move at least one item."
            );
        }
    }
}
