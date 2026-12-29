using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A container transaction is about to be applied.</summary>
/// <remarks>
/// Raised once per transaction before the carrier executes it, carrying every container-side stack
/// change in <see cref="Changes"/> in the carrier's order. Cancelling rejects the whole
/// transaction, including all of its changes; the successful <see cref="ContainerTransactionEvent"/>
/// events are then not published. A handler can also replace
/// <see cref="ContainerTransactionChange.Amount"/> on individual changes to request a different
/// quantity before execution. The event is published for block containers on Endstone and the
/// self-hosted Bedrock carrier in this release; entity-owned containers and LeviLamina do not
/// publish it yet.
/// </remarks>
public sealed class ContainerTransactionChangingEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for one transaction.</summary>
    /// <exception cref="ArgumentException"><paramref name="changes"/> is empty or contains a null entry.</exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="player"/>, <paramref name="world"/>, <paramref name="containerType"/> or
    /// <paramref name="changes"/> is <see langword="null"/>.
    /// </exception>
    public ContainerTransactionChangingEvent(
        IPlayerView player,
        string world,
        int x,
        int y,
        int z,
        string containerType,
        IReadOnlyList<ContainerTransactionChange> changes
    )
    {
        ArgumentNullException.ThrowIfNull(changes);
        if (changes.Count == 0)
        {
            throw new ArgumentException("A transaction needs at least one change.", nameof(changes));
        }

        var copy = new ContainerTransactionChange[changes.Count];
        for (var index = 0; index < copy.Length; index++)
        {
            copy[index] =
                changes[index]
                ?? throw new ArgumentException("A transaction change cannot be null.", nameof(changes));
        }

        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        ContainerType = containerType ?? throw new ArgumentNullException(nameof(containerType));
        Changes = Array.AsReadOnly(copy);
    }

    /// <summary>The player that requested the transaction.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the container was in.</summary>
    public string World { get; }

    /// <summary>The container block's x coordinate.</summary>
    public int X { get; }

    /// <summary>The container block's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The container block's z coordinate.</summary>
    public int Z { get; }

    /// <summary>
    /// The container block's identifier, for example <c>minecraft:chest</c>; empty when the
    /// carrier could not resolve it.
    /// </summary>
    public string ContainerType { get; }

    /// <summary>The transaction's container-side stack changes in carrier order.</summary>
    public IReadOnlyList<ContainerTransactionChange> Changes { get; }
}
