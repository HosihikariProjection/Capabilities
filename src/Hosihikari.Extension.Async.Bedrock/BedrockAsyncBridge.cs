using System.Runtime.InteropServices;
using Hosihikari.Binding.Bedrock.Interop;

namespace Hosihikari.Extension.Async.Bedrock;

/// <summary>The shim's tick exports over the library loaded for this assembly.</summary>
/// <remarks>
/// The shim carries the binding table too, so <see cref="NativeMethods.Load"/> runs first. The
/// library stays loaded for the process: a target patched into the shim must never outlive it.
/// </remarks>
internal sealed unsafe class BedrockAsyncBridge : IBedrockAsyncBridge
{
    /// <summary>The shim file name, beside the carrier package.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Bedrock.Shim.dll";

    private const string AttachExport = "hosihikari_bedrock_tick_attach";
    private const string DetachExport = "hosihikari_bedrock_tick_detach";
    private const string AddressExport = "hosihikari_bedrock_tick_address";
    private const string LastErrorExport = "hosihikari_bedrock_hook_last_error";

    private readonly nint _library;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _attach;
    private readonly delegate* unmanaged[Cdecl]<void> _detach;
    private readonly delegate* unmanaged[Cdecl]<nint> _address;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    internal BedrockAsyncBridge(string shimPath)
    {
        NativeMethods.Load(shimPath);
        _library = NativeLibrary.Load(shimPath);
        _attach = (delegate* unmanaged[Cdecl]<nint, nint, int>)
            NativeLibrary.GetExport(_library, AttachExport);
        _detach = (delegate* unmanaged[Cdecl]<void>)NativeLibrary.GetExport(_library, DetachExport);
        _address = (delegate* unmanaged[Cdecl]<nint>)NativeLibrary.GetExport(_library, AddressExport);
        _lastError = (delegate* unmanaged[Cdecl]<nint>)
            NativeLibrary.GetExport(_library, LastErrorExport);
    }

    public bool IsAvailable { get; private set; } = true;

    public int AttachTick(nint callback, nint userData) => _attach(callback, userData);

    public void DetachTick()
    {
        if (!IsAvailable)
        {
            return;
        }

        IsAvailable = false;
        _detach();
    }

    public nint TickAddress() => _address();

    public string? LastError()
    {
        var pointer = _lastError();
        return pointer == 0 ? null : Marshal.PtrToStringUTF8(pointer);
    }

    /// <summary>The shim next to this assembly, where the carrier package places it.</summary>
    internal static string DefaultPath
    {
        get
        {
            var directory = System.IO.Path.GetDirectoryName(typeof(BedrockAsyncBridge).Assembly.Location);
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            return System.IO.Path.Combine(directory, ShimFileName);
        }
    }
}
