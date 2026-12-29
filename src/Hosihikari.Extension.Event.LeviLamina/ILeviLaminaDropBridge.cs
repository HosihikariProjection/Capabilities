namespace Hosihikari.Extension.Event.LeviLamina;

/// <summary>One pre-drop record the LeviLamina shim hands to the adapter.</summary>
/// <remarks>
/// The player and item pointers are borrowed from the native callback and are only valid while
/// the callback runs. The adapter resolves the item metadata and the player view before it
/// returns; setting <see cref="Cancel"/> asks the shim to return <see langword="false"/> from
/// <c>Player::$drop</c> without calling the original.
/// </remarks>
internal sealed class LeviLaminaDropRecord
{
    /// <summary>The borrowed native <c>Player*</c>.</summary>
    public nint Player { get; init; }

    /// <summary>The borrowed native <c>ItemStack const*</c>.</summary>
    public nint Item { get; init; }

    /// <summary>Whether the drop should be cancelled.</summary>
    public bool Cancel { get; set; }
}

/// <summary>The LeviLamina shim's drop hook exports, behind an interface so tests can fake them.</summary>
internal interface ILeviLaminaDropBridge
{
    /// <summary>Installs the hook and registers the single sink; non-zero carries <see cref="LastError"/>.</summary>
    int Attach(Action<LeviLaminaDropRecord> sink);

    /// <summary>Removes the hook and waits for in-flight callbacks to leave.</summary>
    void Detach();

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();
}
