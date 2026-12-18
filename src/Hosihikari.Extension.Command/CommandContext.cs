namespace Hosihikari.Extension.Command;

/// <summary>What a handler gets when its command runs.</summary>
/// <remarks>
/// Valid only for the call. Arguments are read by the names the definition declared; reading one
/// that was optional and omitted, or reading it as the wrong type, throws
/// <see cref="InvalidOperationException"/> rather than returning a quiet default.
/// </remarks>
public sealed class CommandContext
{
    private readonly Func<string, CommandArgumentKind?, object?> _read;

    /// <summary>Creates the context over a sender and an argument reader.</summary>
    /// <param name="sender">Who ran the command.</param>
    /// <param name="read">Reads an argument by name, optionally checking the kind it was declared as.</param>
    /// <param name="reply">Writes a line back to the sender.</param>
    public CommandContext(
        ICommandSender sender,
        Func<string, CommandArgumentKind?, object?> read,
        Action<string> reply
    )
    {
        Sender = sender ?? throw new ArgumentNullException(nameof(sender));
        _read = read ?? throw new ArgumentNullException(nameof(read));
        Reply = reply ?? throw new ArgumentNullException(nameof(reply));
    }

    /// <summary>Who ran the command.</summary>
    public ICommandSender Sender { get; }

    /// <summary>Writes a line back to the sender.</summary>
    public Action<string> Reply { get; }

    /// <summary>Reads a whole-number argument.</summary>
    /// <param name="name">The argument name the definition declared.</param>
    public int GetInt(string name) => Read<int>(name, CommandArgumentKind.Integer);

    /// <summary>Reads a floating point argument.</summary>
    /// <param name="name">The argument name the definition declared.</param>
    public float GetFloat(string name) => Read<float>(name, CommandArgumentKind.Float);

    /// <summary>Reads a boolean argument.</summary>
    /// <param name="name">The argument name the definition declared.</param>
    public bool GetBool(string name) => Read<bool>(name, CommandArgumentKind.Boolean);

    /// <summary>Reads a text argument.</summary>
    /// <param name="name">The argument name the definition declared.</param>
    public string GetString(string name) => Read<string>(name, CommandArgumentKind.String);

    /// <summary>Reads a raw trailing-text argument.</summary>
    /// <param name="name">The argument name the definition declared.</param>
    public string GetMessage(string name) => Read<string>(name, CommandArgumentKind.Message);

    private T Read<T>(string name, CommandArgumentKind kind)
    {
        var value = _read(name, kind);
        return value is T typed
            ? typed
            : throw new InvalidOperationException($"Argument '{name}' is not a {kind}.");
    }
}
