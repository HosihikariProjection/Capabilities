using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A packet is being sent to a client.</summary>
/// <remarks>
/// <para>
/// Endstone publishes this from its native <c>PacketSendEvent</c> for every packet sent through
/// its batched network peer; LeviLamina and the self-hosted Bedrock carrier do not publish it
/// yet. Cancelling asks the carrier to drop the outbound packet.
/// </para>
/// <para>
/// <see cref="Player"/> is <see langword="null"/> until login completes. <see cref="Payload"/>
/// is the carrier's string projection of the packet body (excluding the header) and is read-only;
/// payload replacement is not written back in this batch.
/// </para>
/// </remarks>
public sealed class PacketSendEvent : CancellableExtensionEvent
{
    /// <summary>Creates the event for the outbound packet.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="payload"/> is <see langword="null"/>.</exception>
    public PacketSendEvent(IPlayerView? player, int packetId, string payload)
    {
        Player = player;
        PacketId = packetId;
        Payload = payload ?? throw new ArgumentNullException(nameof(payload));
    }

    /// <summary>The player the packet is sent to, or <see langword="null"/> before login completes.</summary>
    public IPlayerView? Player { get; }

    /// <summary>The packet's id.</summary>
    public int PacketId { get; }

    /// <summary>The packet's payload as the carrier's string projection, excluding the header.</summary>
    public string Payload { get; }
}
