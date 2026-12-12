namespace Hosihikari.Extension.UI.Bedrock;

/// <summary>The shim's form exports, as the service sees them; a fake stands in for unit tests.</summary>
internal unsafe interface IFormBridge
{
    /// <summary>Installs the response hook and registers <paramref name="callback"/>.</summary>
    /// <returns>0 on success, -1 when the hook cannot be installed.</returns>
    int Attach(nint callback, nint userData);

    /// <summary>The shim's last error text, if any.</summary>
    string? LastError();
}

/// <summary>One decoded response, mirroring the shim's C layout.</summary>
internal enum FormResultKind
{
    Close = 0,
    Choice = 1,
    Index = 2,
}

/// <summary>The shim's response record; the player is borrowed for the call only.</summary>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
internal struct NativeFormResponse
{
    public nint Player;
    public uint FormId;
    public FormResultKind Kind;
    public int Choice;
    public ulong Index;
}
