using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player moved an item stack into or out of an entity-owned container.</summary>
/// <remarks>
/// Published once per changed stack after a player interaction with an entity container such as
/// an armor stand or an item frame (for example equipping, swapping or removing armor, or
/// placing or taking a framed item); a change that swaps one item for another publishes a
/// <see cref="ContainerTransactionAction.Removed"/> event for the old item followed by a
/// <see cref="ContainerTransactionAction.Added"/> event for the new one. Like
/// <see cref="ContainerTransactionEvent"/> the event is a read-only observation and cannot
/// cancel the transfer.
/// <para>
/// On Bedrock an item frame is a block entity rather than an actor: carriers that model it that
/// way report <see cref="ActorId"/> and <see cref="ActorRuntimeId"/> as <c>0</c> and use
/// <see cref="ActorType"/> and <see cref="ContainerType"/> for the normalized frame identifier.
/// </para>
/// </remarks>
public sealed class EntityContainerTransactionEvent : ExtensionEvent
{
    /// <summary>Creates the event for one changed item stack of an entity container.</summary>
    public EntityContainerTransactionEvent(
        IPlayerView player,
        string world,
        int x,
        int y,
        int z,
        string actorType,
        long actorId,
        ulong actorRuntimeId,
        string containerType,
        int slot,
        string itemType,
        int amount,
        ContainerTransactionAction action,
        string? facing = null
    )
    {
        ValidateAction(action);
        if (slot < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "The slot must not be negative.");
        }

        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        ActorType = actorType ?? throw new ArgumentNullException(nameof(actorType));
        ActorId = actorId;
        ActorRuntimeId = actorRuntimeId;
        ContainerType = containerType ?? throw new ArgumentNullException(nameof(containerType));
        Slot = slot;
        ItemType = itemType ?? throw new ArgumentNullException(nameof(itemType));
        Amount = amount;
        Action = action;
        Facing = string.IsNullOrEmpty(facing) ? null : facing;
    }

    /// <summary>The player that moved the stack.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the container was in.</summary>
    public string World { get; }

    /// <summary>The container's block x coordinate.</summary>
    public int X { get; }

    /// <summary>The container's block y coordinate.</summary>
    public int Y { get; }

    /// <summary>The container's block z coordinate.</summary>
    public int Z { get; }

    /// <summary>
    /// The container-owning actor's type identifier, for example <c>minecraft:armor_stand</c>;
    /// for a block-entity item frame, <c>minecraft:item_frame</c> or
    /// <c>minecraft:glow_item_frame</c>.
    /// </summary>
    public string ActorType { get; }

    /// <summary>
    /// The owning actor's unique id, or <c>0</c> when the container is not an actor (an item
    /// frame block entity) or the carrier supplied no id.
    /// </summary>
    public long ActorId { get; }

    /// <summary>
    /// The owning actor's runtime id, or <c>0</c> when the container is not an actor or the
    /// carrier supplied no id.
    /// </summary>
    public ulong ActorRuntimeId { get; }

    /// <summary>
    /// The normalized container identifier: <c>minecraft:armor_stand</c>,
    /// <c>minecraft:item_frame</c> or <c>minecraft:glow_item_frame</c> on current carriers.
    /// </summary>
    public string ContainerType { get; }

    /// <summary>
    /// The touched slot, using CoreProtect's armor-stand order: feet <c>0</c>, legs <c>1</c>,
    /// chest <c>2</c>, head <c>3</c>, main hand <c>4</c>, off hand <c>5</c>; item frames use
    /// <c>0</c>.
    /// </summary>
    public int Slot { get; }

    /// <summary>The moved stack's identifier, for example <c>minecraft:stone</c>.</summary>
    public string ItemType { get; }

    /// <summary>
    /// The number of items the stack changed by; an item frame always holds a single item, so
    /// its events report <c>1</c>.
    /// </summary>
    public int Amount { get; }

    /// <summary>Whether the stack went into the container or came out of it.</summary>
    public ContainerTransactionAction Action { get; }

    /// <summary>
    /// The item frame's facing direction as <c>NORTH</c>, <c>SOUTH</c>, <c>EAST</c>,
    /// <c>WEST</c>, <c>UP</c> or <c>DOWN</c>; <see langword="null"/> for other containers or
    /// when the carrier could not resolve it.
    /// </summary>
    public string? Facing { get; }

    private static void ValidateAction(ContainerTransactionAction action)
    {
        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown transaction action.");
        }
    }
}
