using Hosihikari.Binding.Bedrock.Interop;

namespace Hosihikari.Extension.UI.Bedrock;

/// <summary>Sends one serialized form to a player; a fake stands in for unit tests.</summary>
internal interface IFormTransport
{
    /// <summary>Sends the request for <paramref name="formId"/>; <paramref name="player"/> is a borrowed native player.</summary>
    void Send(nint player, uint formId, string json);
}

/// <summary>The transport over the projected request packet and the shim's player send.</summary>
/// <remarks>
/// The carrier serializes the request during the send, so the request is disposed right after and
/// the player is borrowed for the call. The send itself goes through the shim, whose projected
/// <c>Player.sendNetworkPacket</c> is an empty stub on this surface.
/// </remarks>
internal sealed class NativeFormTransport(BedrockBridge bridge) : IFormTransport
{
    public void Send(nint player, uint formId, string json)
    {
        using var request = ModalFormRequestPacket.Create(formId, json);
        bridge.SendPacket(player, request.Handle);
    }
}
