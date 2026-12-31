namespace Hosihikari.Extension.Event;

/// <summary>A non-player entity is being teleported.</summary>
/// <remarks>
/// <para>
/// <see cref="EntityType"/> and <see cref="EntityId"/> identify the teleported actor;
/// <see cref="From"/> and <see cref="To"/> are location snapshots. Endstone publishes from its
/// native <c>ActorTeleportEvent</c> (which covers non-player actors); LeviLamina and the
/// self-hosted Bedrock carrier publish from their teleport entry points through the native
/// bridges and skip players. Unreadable fields are normalized to an empty world name and zero
/// coordinates.
/// </para>
/// <para>
/// Cancelling asks the carrier to keep the entity at <see cref="From"/>. A handler may replace
/// <see cref="From"/> or <see cref="To"/>; the adapter writes a replacement destination back to
/// the carrier. The world name of a replacement location is informational: the carrier keeps the
/// entity's current dimension. Endstone's native teleport hook uses only the destination
/// coordinates and does not apply a changed rotation; the other carriers likewise apply the
/// destination xyz and leave rotation unchanged.
/// </para>
/// </remarks>
public sealed class EntityTeleportEvent : CancellableExtensionEvent
{
    private PlayerLocation _from;
    private PlayerLocation _to;

    /// <summary>Creates the event for the teleport.</summary>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entityType"/>, <paramref name="from"/> or <paramref name="to"/> is
    /// <see langword="null"/>.
    /// </exception>
    public EntityTeleportEvent(
        string entityType,
        long entityId,
        PlayerLocation from,
        PlayerLocation to
    )
    {
        EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
        EntityId = entityId;
        _from = from ?? throw new ArgumentNullException(nameof(from));
        _to = to ?? throw new ArgumentNullException(nameof(to));
    }

    /// <summary>The teleported entity's type identifier, or empty when the carrier could not report it.</summary>
    public string EntityType { get; }

    /// <summary>The teleported entity's unique id, or <c>0</c> when the carrier could not report one.</summary>
    public long EntityId { get; }

    /// <summary>The location the entity is teleported from.</summary>
    public PlayerLocation From
    {
        get => _from;
        set => _from = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>The location the entity is teleported to; a replacement is used instead.</summary>
    public PlayerLocation To
    {
        get => _to;
        set => _to = value ?? throw new ArgumentNullException(nameof(value));
    }
}
