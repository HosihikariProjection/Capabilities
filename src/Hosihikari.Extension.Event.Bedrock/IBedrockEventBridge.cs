namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>The player event kinds the shim reports.</summary>
internal enum BedrockEventKind
{
    Join = 0,
    Leave = 1,
    Chat = 2,
}

/// <summary>What the shim should do with the native handler call.</summary>
internal enum BedrockEventAction
{
    Allow = 0,
    Cancel = 1,
    Rewrite = 2,
}

/// <summary>One decoded player event and the action the service chose for it.</summary>
internal sealed class BedrockEvent
{
    /// <summary>Which event fired.</summary>
    public required BedrockEventKind Kind { get; init; }

    /// <summary>The borrowed native player pointer, valid for the callback only.</summary>
    public nint Player { get; init; }

    /// <summary>The player's name, as the server reports it.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The player's Xbox user id, or an empty string.</summary>
    public string Xuid { get; init; } = string.Empty;

    /// <summary>The chat message, for <see cref="BedrockEventKind.Chat"/> only.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>The native rewrite buffer's byte capacity, for chat only.</summary>
    public int RewriteCapacity { get; init; }

    /// <summary>Set by the service when a handler cancelled a chat message.</summary>
    public bool Cancelled { get; set; }

    /// <summary>Set by the service when a handler replaced a chat message.</summary>
    public string? RewrittenMessage { get; set; }
}

/// <summary>The shim's player event exports, behind an interface so tests can fake them.</summary>
internal interface IBedrockEventBridge
{
    /// <summary>Installs the three hooks and registers the single sink; non-zero carries <see cref="LastError"/>.</summary>
    int Attach(Action<BedrockEvent> sink);

    /// <summary>Removes the hooks and waits for in-flight callbacks to leave.</summary>
    void Detach();

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();
}
