namespace Hosihikari.Extension.Hook.Endstone;

/// <summary>The shim's hook exports, behind an interface so tests can fake them.</summary>
internal interface IEndstoneHookBridge
{
    /// <summary>Plans a detour without activating it; non-zero carries <see cref="LastError"/>.</summary>
    int Prepare(
        nint target,
        nint detour,
        int priority,
        int suspendThreads,
        out nint handle,
        out nint original
    );

    /// <summary>Activates a prepared detour.</summary>
    int Commit(nint handle);

    /// <summary>Removes a detour by its handle.</summary>
    int Unhook(nint handle, int suspendThreads);

    /// <summary>The shim's last error, if any.</summary>
    string? LastError();

    /// <summary>The loaded server module's base address.</summary>
    nint ModuleBase();
}
