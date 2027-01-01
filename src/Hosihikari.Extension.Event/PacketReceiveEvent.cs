using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A packet was received from a client.</summary>
/// <remarks>
/// <para>
/// Endstone publishes this from its native <c>PacketReceiveEvent</c> for every packet handled by
/// its batched network peer; LeviLamina and the self-hosted Bedrock carrier do not publish it
/// yet. Cancelling asks the carrier to stop handling the inbound packet.
/// </para>
/// <para>
/// <see cref="Player"/> is <see langword="null"/> until login completes. <see cref="Payload"/>
/// is the carrier's string projection of the packet body (excluding the header) and is read-only;
/// payload replacement is not written back in this batch.
/// </para>
/// </remarks>
public sealed class PacketReceiveEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the received packet.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="payload"/> is <see langword="null"/>.</exception>
    public PacketReceiveEvent(IPlayerView? player, int packetId, string payload)
    {
        Player = player;
        PacketId = packetId;
        Payload = payload ?? throw new ArgumentNullException(nameof(payload));
    }

    /// <summary>The player that sent the packet, or <see langword="null"/> before login completes.</summary>
    public IPlayerView? Player { get; }

    /// <summary>The packet's id.</summary>
    public int PacketId { get; }

    /// <summary>The packet's payload as the carrier's string projection, excluding the header.</summary>
    public string Payload { get; }
}
