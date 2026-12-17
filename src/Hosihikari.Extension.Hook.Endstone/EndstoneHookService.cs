using System.Collections.Concurrent;

namespace Hosihikari.Extension.Hook.Endstone;

/// <summary>The hook capability over the Endstone shim's generic detour bridge.</summary>
/// <remarks>
/// Attach is two-phase: the shim prepares the node, the token stores the original stub, then the
/// node is committed — so a detour that fires immediately after activation finds its
/// <see cref="IHook.Original"/> already in place.
/// </remarks>
public sealed class EndstoneHookService : IHookService
{
    private readonly IEndstoneHookBridge _bridge;
    private readonly ConcurrentDictionary<EndstoneHook, byte> _installed = new();

    /// <summary>Creates the service over the given shim bridge.</summary>
    internal EndstoneHookService(IEndstoneHookBridge bridge)
    {
        ArgumentNullException.ThrowIfNull(bridge);
        _bridge = bridge;
    }

    /// <inheritdoc/>
    public bool IsAvailable => true;

    /// <inheritdoc/>
    public IHook Attach(
        nint target,
        nint detour,
        HookPriority priority = HookPriority.Normal,
        bool suspendThreads = true
    )
    {
        if (target == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(target));
        }

        if (detour == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(detour));
        }

        var result = _bridge.Prepare(
            target,
            detour,
            (int)priority,
            suspendThreads ? 1 : 0,
            out var handle,
            out var original
        );
        if (result != 0)
        {
            throw new InvalidOperationException(
                $"Could not hook 0x{target:x}: {_bridge.LastError() ?? result.ToString()}."
            );
        }

        var hook = new EndstoneHook(this, target, detour, original, suspendThreads, handle);
        result = _bridge.Commit(handle);
        if (result != 0)
        {
            _bridge.Unhook(handle, suspendThreads ? 1 : 0);
            throw new InvalidOperationException(
                $"Could not commit the hook at 0x{target:x}: {_bridge.LastError() ?? result.ToString()}."
            );
        }

        _installed[hook] = 0;
        return hook;
    }

    /// <summary>Removes every hook still installed.</summary>
    internal void Stop()
    {
        foreach (var hook in _installed.Keys)
        {
            hook.Dispose();
        }
    }

    internal int Unhook(EndstoneHook hook, bool suspendThreads)
    {
        _installed.TryRemove(hook, out _);
        return _bridge.Unhook(hook.Handle, suspendThreads ? 1 : 0);
    }
}

/// <summary>A detour installed through the Endstone hook bridge.</summary>
internal sealed class EndstoneHook(
    EndstoneHookService service,
    nint target,
    nint detour,
    nint original,
    bool suspendThreads,
    nint handle
) : IHook
{
    private int _installed = 1;

    internal nint Handle => handle;

    public nint Target => target;

    public nint Detour => detour;

    public nint Original => original;

    public bool IsInstalled => Volatile.Read(ref _installed) != 0;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _installed, 0) == 0)
        {
            return;
        }

        service.Unhook(this, suspendThreads);
    }
}
