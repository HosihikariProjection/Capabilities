using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Hosihikari.Extension.Event.LeviLamina;

/// <summary>The LeviLamina shim's drop hook exports over the loaded shim library.</summary>
/// <remarks>
/// The carrier bootstrap already loads the shim for its binding table; binding the drop exports
/// here only reopens the same library. The reverse entry decodes the small native record and
/// hands the borrowed player/item pointers to the service sink; every failure is logged and
/// swallowed so no managed exception crosses into the game.
/// </remarks>
internal sealed unsafe class LeviLaminaDropBridge : ILeviLaminaDropBridge
{
    /// <summary>The shim file name, beside the carrier package.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.LeviLamina.Shim.dll";

    private const string AttachExport = "hosihikari_levilamina_drop_attach";
    private const string DetachExport = "hosihikari_levilamina_drop_detach";
    private const string LastErrorExport = "hosihikari_levilamina_drop_last_error";

    internal const uint RecordVersion = 1;
    internal const uint RecordSize = 32;

    private readonly nint _library;
    private readonly Action<string> _log;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _attach;
    private readonly delegate* unmanaged[Cdecl]<void> _detach;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    private Action<LeviLaminaDropRecord>? _sink;
    private GCHandle _handle;

    internal LeviLaminaDropBridge(string shimPath, Action<string> log)
    {
        ArgumentException.ThrowIfNullOrEmpty(shimPath);
        ArgumentNullException.ThrowIfNull(log);
        _library = NativeLibrary.Load(shimPath);
        try
        {
            _attach = (delegate* unmanaged[Cdecl]<nint, nint, int>)
                NativeLibrary.GetExport(_library, AttachExport);
            _detach = (delegate* unmanaged[Cdecl]<void>)
                NativeLibrary.GetExport(_library, DetachExport);
            _lastError = (delegate* unmanaged[Cdecl]<nint>)
                NativeLibrary.GetExport(_library, LastErrorExport);
        }
        catch
        {
            NativeLibrary.Free(_library);
            throw;
        }

        _log = log;
    }

    public int Attach(Action<LeviLaminaDropRecord> sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (_handle.IsAllocated)
        {
            throw new InvalidOperationException("The drop bridge is already attached.");
        }

        _sink = sink;
        _handle = GCHandle.Alloc(this);
        var result = _attach(
            (nint)(delegate* unmanaged[Cdecl]<nint, NativeDropEvent*, void>)&OnEvent,
            GCHandle.ToIntPtr(_handle)
        );
        if (result != 0)
        {
            _sink = null;
            _handle.Free();
        }

        return result;
    }

    public void Detach()
    {
        if (!_handle.IsAllocated)
        {
            return;
        }

        // The shim drains in-flight callbacks before returning, so the sink and handle stay
        // valid until after this call.
        _detach();
        _sink = null;
        _handle.Free();
    }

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
            var directory = System.IO.Path.GetDirectoryName(
                typeof(LeviLaminaDropBridge).Assembly.Location
            );
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            return System.IO.Path.Combine(directory, ShimFileName);
        }
    }

    /// <summary>Copies one native drop record out of the shim's layout.</summary>
    internal static LeviLaminaDropRecord Decode(NativeDropEvent native) =>
        new() { Player = native.Player, Item = native.Item };

    /// <summary>Copies the sink's cancel decision back into the shim's layout.</summary>
    internal static void WriteDecision(NativeDropEvent* native, LeviLaminaDropRecord record) =>
        native->Cancel = record.Cancel ? 1 : 0;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnEvent(nint userData, NativeDropEvent* native)
    {
        LeviLaminaDropBridge? bridge;
        try
        {
            bridge =
                userData == 0
                    ? null
                    : GCHandle.FromIntPtr(userData).Target as LeviLaminaDropBridge;
        }
        catch
        {
            return;
        }

        bridge?.Dispatch(native);
    }

    private void Dispatch(NativeDropEvent* native)
    {
        if (native == null)
        {
            return;
        }

        try
        {
            if (
                native->Size < RecordSize
                || native->Version != RecordVersion
                || native->Player == 0
                || native->Item == 0
            )
            {
                _log(
                    $"Ignoring a LeviLamina drop event with size {native->Size}, version {native->Version}, player {native->Player:x} and item {native->Item:x}."
                );
                return;
            }

            var sink = _sink;
            if (sink == null)
            {
                return;
            }

            var record = Decode(*native);
            sink(record);
            WriteDecision(native, record);
        }
        catch (Exception exception)
        {
            _log($"A LeviLamina drop callback threw: {exception}");
        }
    }
}

/// <summary>The drop record the LeviLamina shim hands over, mirroring its C layout.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeDropEvent
{
    public uint Size;
    public uint Version;
    public nint Player;
    public nint Item;
    public int Cancel;
    public int Reserved;
}
