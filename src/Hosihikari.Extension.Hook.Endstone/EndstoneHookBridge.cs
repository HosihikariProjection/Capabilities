using System.Runtime.InteropServices;

namespace Hosihikari.Extension.Hook.Endstone;

/// <summary>The Endstone shim's hook exports over the library loaded for this assembly.</summary>
/// <remarks>
/// The carrier bootstrap loads the shim for its binding table; binding the exports here only
/// reopens the already-loaded library. The library stays loaded for the process: patches jump
/// into it and must never outlive it.
/// </remarks>
internal sealed unsafe class EndstoneHookBridge : IEndstoneHookBridge
{
    /// <summary>The shim file name, beside the carrier package, per platform.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Endstone.Shim.dll";

    private const string UnixShimFileName = "libHosihikari.Binding.Endstone.Shim.so";

    private const string PrepareExport = "hosihikari_endstone_hook_prepare";
    private const string CommitExport = "hosihikari_endstone_hook_commit";
    private const string UnhookExport = "hosihikari_endstone_hook_unhook";
    private const string LastErrorExport = "hosihikari_endstone_hook_last_error";
    private const string ModuleBaseExport = "hosihikari_endstone_module_base";

    private readonly nint _library;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int, int, nint*, nint*, int> _prepare;
    private readonly delegate* unmanaged[Cdecl]<nint, int> _commit;
    private readonly delegate* unmanaged[Cdecl]<nint, int, int> _unhook;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;
    private readonly delegate* unmanaged[Cdecl]<nint> _moduleBase;

    internal EndstoneHookBridge(string shimPath)
    {
        _library = NativeLibrary.Load(shimPath);
        _prepare = (delegate* unmanaged[Cdecl]<nint, nint, int, int, nint*, nint*, int>)
            NativeLibrary.GetExport(_library, PrepareExport);
        _commit = (delegate* unmanaged[Cdecl]<nint, int>)
            NativeLibrary.GetExport(_library, CommitExport);
        _unhook = (delegate* unmanaged[Cdecl]<nint, int, int>)
            NativeLibrary.GetExport(_library, UnhookExport);
        _lastError = (delegate* unmanaged[Cdecl]<nint>)
            NativeLibrary.GetExport(_library, LastErrorExport);
        _moduleBase = (delegate* unmanaged[Cdecl]<nint>)
            NativeLibrary.GetExport(_library, ModuleBaseExport);
    }

    public int Prepare(
        nint target,
        nint detour,
        int priority,
        int suspendThreads,
        out nint handle,
        out nint original
    )
    {
        nint localHandle = 0;
        nint localOriginal = 0;
        var result = _prepare(target, detour, priority, suspendThreads, &localHandle, &localOriginal);
        handle = localHandle;
        original = localOriginal;
        return result;
    }

    public int Commit(nint handle) => _commit(handle);

    public int Unhook(nint handle, int suspendThreads) => _unhook(handle, suspendThreads);

    public string? LastError()
    {
        var pointer = _lastError();
        return pointer == 0 ? null : Marshal.PtrToStringUTF8(pointer);
    }

    public nint ModuleBase() => _moduleBase();

    /// <summary>The shim next to this assembly, where the carrier package places it.</summary>
    internal static string DefaultPath
    {
        get
        {
            var directory = System.IO.Path.GetDirectoryName(typeof(EndstoneHookBridge).Assembly.Location);
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            return System.IO.Path.Combine(
                directory,
                OperatingSystem.IsWindows() ? ShimFileName : UnixShimFileName
            );
        }
    }
}
