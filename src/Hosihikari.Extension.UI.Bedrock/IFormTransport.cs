using Hosihikari.Binding.Bedrock.Interop;

namespace Hosihikari.Extension.UI.Bedrock;

/// <summary>Sends one serialized form to a player; a fake stands in for unit tests.</summary>
internal interface IFormTransport
{
    /// <summary>Sends the request for <paramref name="formId"/>; <paramref name="player"/> is a borrowed native player.</summary>
    void Send(nint player, uint formId, string json);
}

/// <summary>The transport over the projected request packet and player send.</summary>
/// <remarks>
/// The carrier serializes the request during the send, so the packet is only borrowed and both
/// wrappers are disposed right after: the request owns its native object, the packet borrow does
/// not. The player is borrowed for the call as well.
/// </remarks>
internal sealed class NativeFormTransport : IFormTransport
{
    public void Send(nint player, uint formId, string json)
    {
        using var request = ModalFormRequestPacket.Create(formId, json);
        using var packet = Packet.Borrow(request.Handle);
        Player.Borrow(player).sendNetworkPacket(packet);
    }
}
