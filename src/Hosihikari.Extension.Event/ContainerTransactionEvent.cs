using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player moved an item stack into or out of a container block.</summary>
/// <remarks>
/// Published once per changed stack after a successful container transaction (for example a
/// chest, barrel, shulker box or hopper); a transaction that changes several stacks publishes
/// one event per stack. Player-inventory rearrangements, item drops and pickups, and crafting
/// are not container transactions. The event is a read-only observation: it cannot cancel the
/// transfer. <see cref="ContainerType"/> is the container block's identifier when the carrier
/// can resolve it, and empty otherwise.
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
        string containerType = ""
    )
    {
        ValidateAction(action);
        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        ItemType = itemType ?? throw new ArgumentNullException(nameof(itemType));
        Amount = amount;
        Action = action;
        ContainerType = containerType ?? throw new ArgumentNullException(nameof(containerType));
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

    private static void ValidateAction(ContainerTransactionAction action)
    {
        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown transaction action.");
        }
    }
}
