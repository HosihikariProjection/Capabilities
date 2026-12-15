namespace Hosihikari.Extension.Async.Bedrock;

/// <summary>The shim's tick exports, behind an interface so tests can fake them.</summary>
internal interface IBedrockAsyncBridge
{
    /// <summary>Attaches the tick callback; non-zero carries <see cref="LastError"/>.</summary>
    int AttachTick(nint callback, nint userData);

    /// <summary>Removes the tick hook.</summary>
    void DetachTick();

    /// <summary>The address the tick hook fires from.</summary>
    nint TickAddress();

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();

    /// <summary>Whether the shim has been stopped.</summary>
    bool IsAvailable { get; }
}
