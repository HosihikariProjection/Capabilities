using System.Runtime.InteropServices;
using Hosihikari.Binding.Bedrock.Interop;

namespace Hosihikari.Extension.Hook.Bedrock;

/// <summary>The shim's hook exports over the library loaded for this assembly.</summary>
/// <remarks>
/// The shim carries the binding table too, so <see cref="NativeMethods.Load"/> runs first. The
/// library stays loaded for the process: patches jump into it and must never outlive it.
/// </remarks>
internal sealed unsafe class BedrockHookBridge : IBedrockHookBridge
{
    /// <summary>The shim file name, beside the carrier package.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Bedrock.Shim.dll";

    private const string PrepareExport = "hosihikari_bedrock_hook_prepare";
    private const string CommitExport = "hosihikari_bedrock_hook_commit";
    private const string UnhookExport = "hosihikari_bedrock_hook_unhook";
    private const string LastErrorExport = "hosihikari_bedrock_hook_last_error";
    private const string ModuleBaseExport = "hosihikari_bedrock_module_base";

    private readonly delegate* unmanaged[Cdecl]<nint, nint, int, int, nint*, nint*, int> _prepare;
    private readonly delegate* unmanaged[Cdecl]<nint, int> _commit;
    private readonly delegate* unmanaged[Cdecl]<nint, int, int> _unhook;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;
    private readonly delegate* unmanaged[Cdecl]<nint> _moduleBase;

    internal BedrockHookBridge(string shimPath)
    {
        NativeMethods.Load(shimPath);
        var library = NativeLibrary.Load(shimPath);
        _prepare = (delegate* unmanaged[Cdecl]<nint, nint, int, int, nint*, nint*, int>)
            NativeLibrary.GetExport(library, PrepareExport);
        _commit = (delegate* unmanaged[Cdecl]<nint, int>)
            NativeLibrary.GetExport(library, CommitExport);
        _unhook = (delegate* unmanaged[Cdecl]<nint, int, int>)
            NativeLibrary.GetExport(library, UnhookExport);
        _lastError = (delegate* unmanaged[Cdecl]<nint>)
            NativeLibrary.GetExport(library, LastErrorExport);
        _moduleBase = (delegate* unmanaged[Cdecl]<nint>)
            NativeLibrary.GetExport(library, ModuleBaseExport);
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
            var directory = System.IO.Path.GetDirectoryName(typeof(BedrockHookBridge).Assembly.Location);
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            return System.IO.Path.Combine(directory, ShimFileName);
        }
    }
}
