using System.Runtime.InteropServices;

namespace Hosihikari.Extension.Event.LeviLamina;

/// <summary>Reads an <c>ActorDefinitionIdentifier</c> name through the LeviLamina shim helper.</summary>
/// <remarks>
/// The projected <c>SpawningMobEvent.identifier()</c> exposes the native
/// <c>ActorDefinitionIdentifier const*</c> as a raw pointer. The shim's helper returns the
/// canonical identifier name as a borrowed C string valid for the callback; the result is copied
/// into a managed string before returning.
/// </remarks>
internal sealed unsafe class LeviLaminaEntityIdentifier : IDisposable
{
    private const string IdentifierExport = "hosihikari_levilamina_entity_identifier_name";

    private nint _library;
    private delegate* unmanaged[Cdecl]<nint, nint> _read;

    internal LeviLaminaEntityIdentifier(string shimPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(shimPath);
        var library = NativeLibrary.Load(shimPath);
        try
        {
            _read = (delegate* unmanaged[Cdecl]<nint, nint>)
                NativeLibrary.GetExport(library, IdentifierExport);
        }
        catch
        {
            NativeLibrary.Free(library);
            throw;
        }

        _library = library;
    }

    internal string Read(nint identifier)
    {
        if (identifier == 0 || _library == 0 || _read == null)
        {
            return string.Empty;
        }

        var pointer = _read(identifier);
        if (pointer == 0)
        {
            return string.Empty;
        }

        return Marshal.PtrToStringUTF8(pointer) ?? string.Empty;
    }

    public void Dispose()
    {
        if (_library == 0)
        {
            return;
        }

        NativeLibrary.Free(_library);
        _library = 0;
        _read = null;
    }
}
