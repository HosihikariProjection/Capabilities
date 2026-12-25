using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>The Endstone shim's inventory event exports over the loaded shim library.</summary>
/// <remarks>
/// The carrier bootstrap loads the shim for its binding table; binding the exports here only
/// reopens the already-loaded library. The library stays loaded for the process: the detour calls
/// back into it and must never outlive it. The reverse entry decodes the native record and hands
/// it to the service sink; every failure inside the entry is logged and swallowed so no managed
/// exception crosses into the game.
/// </remarks>
internal sealed unsafe class EndstoneInventoryBridge : IEndstoneInventoryBridge
{
    /// <summary>The shim file name, beside the carrier package, per platform.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Endstone.Shim.dll";

    private const string UnixShimFileName = "libHosihikari.Binding.Endstone.Shim.so";

    private const string AttachExport = "hosihikari_endstone_inventory_attach";
    private const string DetachExport = "hosihikari_endstone_inventory_detach";
    private const string LastErrorExport = "hosihikari_endstone_inventory_last_error";

    private const uint EventVersion = 1;
    private const uint EventSize = 152;

    private readonly nint _library;
    private readonly Action<string> _log;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _attach;
    private readonly delegate* unmanaged[Cdecl]<void> _detach;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    private Action<EndstoneInventoryRecord>? _sink;
    private GCHandle _handle;

    internal EndstoneInventoryBridge(string shimPath, Action<string> log)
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

    public int Attach(Action<EndstoneInventoryRecord> sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (_handle.IsAllocated)
        {
            throw new InvalidOperationException("The inventory bridge is already attached.");
        }

        _sink = sink;
        _handle = GCHandle.Alloc(this);
        var result = _attach(
            (nint)(delegate* unmanaged[Cdecl]<nint, NativeInventoryEvent*, void>)&OnEvent,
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
                typeof(EndstoneInventoryBridge).Assembly.Location
            );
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

    /// <summary>Copies one record out of the shim's native layout; the views stay borrowed.</summary>
    internal static EndstoneInventoryRecord Decode(NativeInventoryEvent* native) =>
        new()
        {
            Kind = native->Kind,
            Player = native->Player,
            PlayerName = DecodeString(native->PlayerName),
            PlayerXuid = DecodeString(native->PlayerXuid),
            World = DecodeString(native->World),
            X = native->X,
            Y = native->Y,
            Z = native->Z,
            HasBlock = native->HasBlock != 0,
            ContainerTypeId = native->ContainerTypeId,
            Slot = native->Slot,
            Amount = native->Amount,
            Data = native->Data,
            PreviousAmount = native->PreviousAmount,
            PreviousData = native->PreviousData,
            IsQuantityChangedOnly = native->IsQuantityChangedOnly != 0,
            EntityId = native->EntityId,
            ItemType = DecodeString(native->ItemType),
            PreviousItemType = DecodeString(native->PreviousItemType),
        };

    /// <summary>Copies one record from a managed copy of the native layout.</summary>
    internal static EndstoneInventoryRecord Decode(NativeInventoryEvent native) => Decode(&native);

    private static string DecodeString(NativeInventoryStringView view)
    {
        if (view.Data == 0 || view.Size == 0 || view.Size > int.MaxValue)
        {
            return string.Empty;
        }

        return Marshal.PtrToStringUTF8(view.Data, (int)view.Size) ?? string.Empty;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnEvent(nint userData, NativeInventoryEvent* native)
    {
        EndstoneInventoryBridge? bridge;
        try
        {
            bridge =
                userData == 0
                    ? null
                    : GCHandle.FromIntPtr(userData).Target as EndstoneInventoryBridge;
        }
        catch
        {
            return;
        }

        bridge?.Dispatch(native);
    }

    private void Dispatch(NativeInventoryEvent* native)
    {
        if (native == null)
        {
            return;
        }

        try
        {
            if (native->Size < EventSize || native->Version != EventVersion)
            {
                _log(
                    $"Ignoring an inventory event with size {native->Size} and version {native->Version}."
                );
                return;
            }

            var sink = _sink;
            sink?.Invoke(Decode(native));
        }
        catch (Exception exception)
        {
            _log($"An inventory event callback threw: {exception}");
        }
    }
}

/// <summary>One string view in the Endstone shim's inventory record.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeInventoryStringView
{
    public nint Data;
    public nuint Size;
}

/// <summary>The shim's inventory record, mirroring <c>HosihikariInventoryEvent</c>.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeInventoryEvent
{
    public uint Size;
    public uint Version;
    public nint Player;
    public int Kind;
    public int X;
    public int Y;
    public int Z;
    public int HasBlock;
    public int ContainerTypeId;
    public int Slot;
    public int Amount;
    public int Data;
    public int PreviousAmount;
    public int PreviousData;
    public int IsQuantityChangedOnly;
    public long EntityId;
    public NativeInventoryStringView PlayerName;
    public NativeInventoryStringView PlayerXuid;
    public NativeInventoryStringView World;
    public NativeInventoryStringView ItemType;
    public NativeInventoryStringView PreviousItemType;
}
