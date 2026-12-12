using System.Runtime.InteropServices;
using Hosihikari.Binding.Bedrock.Interop;

namespace Hosihikari.Extension.UI.Bedrock;

/// <summary>The shim's form exports over the library loaded for this assembly.</summary>
/// <remarks>
/// The shim carries the binding table too, so <see cref="NativeMethods.Load"/> runs first. The
/// load below adds a reference of its own; a command component that already loaded the same
/// file keeps its own, and stopping either only drops its own.
/// </remarks>
internal sealed unsafe class BedrockBridge : IFormBridge
{
    /// <summary>The shim file name; the command component uses the same one beside the package.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Bedrock.Shim.dll";

    private const string AttachExport = "hosihikari_bedrock_ui_attach";
    private const string LastErrorExport = "hosihikari_bedrock_ui_last_error";

    private readonly nint _library;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _attach;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    /// <summary>Loads the shim and binds the form exports.</summary>
    /// <exception cref="InvalidOperationException">The shim has no form exports.</exception>
    public BedrockBridge(string shimPath)
    {
        NativeMethods.Load(shimPath);
        _library = NativeLibrary.Load(shimPath);
        try
        {
            _attach = (delegate* unmanaged[Cdecl]<nint, nint, int>)
                NativeLibrary.GetExport(_library, AttachExport);
            _lastError = (delegate* unmanaged[Cdecl]<nint>)
                NativeLibrary.GetExport(_library, LastErrorExport);
        }
        catch
        {
            NativeLibrary.Free(_library);
            throw;
        }
    }

    public int Attach(nint callback, nint userData) => _attach(callback, userData);

    public string? LastError()
    {
        var pointer = _lastError();
        return pointer == 0 ? null : System.Runtime.InteropServices.Marshal.PtrToStringUTF8(pointer);
    }

    /// <summary>The shim next to this assembly, where the carrier package places it.</summary>
    internal static string DefaultPath
    {
        get
        {
            var directory = System.IO.Path.GetDirectoryName(
                typeof(BedrockBridge).Assembly.Location
            );
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            return System.IO.Path.Combine(directory, ShimFileName);
        }
    }

    /// <summary>Drops this binding's library reference.</summary>
    public void Release() => NativeLibrary.Free(_library);
}
