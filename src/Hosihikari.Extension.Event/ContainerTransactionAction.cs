namespace Hosihikari.Extension.Event;

/// <summary>The direction of a container transaction stack.</summary>
public enum ContainerTransactionAction
{
    /// <summary>The player moved the stack into the container.</summary>
    Added = 0,

    /// <summary>The player took the stack out of the container.</summary>
    Removed = 1,
}
