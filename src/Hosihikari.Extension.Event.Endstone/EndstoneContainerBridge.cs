using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>The Endstone shim's container transaction exports over the loaded shim library.</summary>
/// <remarks>
/// The carrier bootstrap loads the shim for its binding table; binding the exports here only
/// reopens the already-loaded library. The library stays loaded for the process: the detour
/// calls back into it and must never outlive it. The reverse entry decodes the native record and
/// hands it to the service sink; every failure inside the entry is logged and swallowed so no
/// managed exception crosses into the game.
/// </remarks>
internal sealed unsafe class EndstoneContainerBridge : IEndstoneContainerBridge
{
    /// <summary>The shim file name, beside the carrier package, per platform.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Endstone.Shim.dll";

    private const string UnixShimFileName = "libHosihikari.Binding.Endstone.Shim.so";

    private const string AttachExport = "hosihikari_endstone_container_attach";
    private const string DetachExport = "hosihikari_endstone_container_detach";
    private const string LastErrorExport = "hosihikari_endstone_container_last_error";

    private const uint Version2 = 2;
    private const uint Version3 = 3;
    private const uint Version4 = 4;
    private const uint Version2Size = 120;
    private const uint Version3Size = 160;
    private const uint TransactionSize = 104;
    private const int MaxTransactionChanges = 4096;

    private readonly nint _library;
    private readonly Action<string> _log;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _attach;
    private readonly delegate* unmanaged[Cdecl]<void> _detach;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    private Action<EndstoneContainerRecord>? _sink;
    private Action<EndstoneContainerTransactionRecord>? _changing;
    private GCHandle _handle;

    internal EndstoneContainerBridge(string shimPath, Action<string> log)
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

    public int Attach(
        Action<EndstoneContainerRecord> sink,
        Action<EndstoneContainerTransactionRecord>? changing = null
    )
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (_handle.IsAllocated)
        {
            throw new InvalidOperationException("The container bridge is already attached.");
        }

        _sink = sink;
        _changing = changing;
        _handle = GCHandle.Alloc(this);
        var result = _attach(
            (nint)(delegate* unmanaged[Cdecl]<nint, NativeContainerEvent*, void>)&OnEvent,
            GCHandle.ToIntPtr(_handle)
        );
        if (result != 0)
        {
            _sink = null;
            _changing = null;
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
        _changing = null;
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
                typeof(EndstoneContainerBridge).Assembly.Location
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
    internal static EndstoneContainerRecord Decode(NativeContainerEvent* native)
    {
        var hasVersion3 = native->Version >= Version3 && native->Size >= Version3Size;
        return new EndstoneContainerRecord
        {
            Player = native->Player,
            PlayerName = DecodeString(native->PlayerName),
            PlayerXuid = DecodeString(native->PlayerXuid),
            World = DecodeString(native->World),
            ItemType = DecodeString(native->ItemType),
            ContainerId = native->ContainerId,
            ContainerType = native->ContainerType,
            X = native->X,
            Y = native->Y,
            Z = native->Z,
            HasBlock = native->HasBlock != 0,
            Amount = native->Amount,
            Action = native->Action,
            Slot = native->Slot,
            PlayerSlot = hasVersion3 ? native->PlayerSlot : -1,
            Meta = hasVersion3
                ? new ItemMetaSnapshot(
                    native->ItemData,
                    DecodeString(native->DisplayName),
                    DecodeLore(DecodeString(native->Lore))
                )
                : ItemMetaSnapshot.Empty,
        };
    }

    private static IReadOnlyList<string> DecodeLore(string json)
    {
        if (string.IsNullOrEmpty(json) || json == "[]")
        {
            return Array.Empty<string>();
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<string>();
            }

            var lore = new List<string>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String)
                {
                    return Array.Empty<string>();
                }

                lore.Add(item.GetString() ?? string.Empty);
            }

            return lore.Count == 0 ? Array.Empty<string>() : lore;
        }
        catch (JsonException)
        {
            return Array.Empty<string>();
        }
    }

    /// <summary>Copies one record from a managed copy of the native layout.</summary>
    internal static EndstoneContainerRecord Decode(NativeContainerEvent native) => Decode(&native);

    /// <summary>Copies one pre-execution transaction out of the shim's version 4 layout.</summary>
    internal static EndstoneContainerTransactionRecord DecodeTransaction(
        NativeContainerTransactionEvent native
    )
    {
        var count = (int)Math.Min(native.ChangeCount, (uint)MaxTransactionChanges);
        var changes = new EndstoneContainerChangeRecord[count];
        unsafe
        {
            var pointer = (NativeContainerChange*)native.Changes;
            for (var index = 0; index < count; index++)
            {
                if (pointer == null)
                {
                    changes[index] = new EndstoneContainerChangeRecord();
                    continue;
                }

                var item = pointer[index];
                changes[index] = new EndstoneContainerChangeRecord
                {
                    Slot = item.Slot,
                    PlayerSlot = item.PlayerSlot,
                    Amount = item.Amount,
                    Action = item.Action,
                    ItemType = DecodeString(item.ItemType),
                    Meta = new ItemMetaSnapshot(
                        item.ItemData,
                        DecodeString(item.DisplayName),
                        DecodeLore(DecodeString(item.Lore))
                    ),
                    WriteAmount = item.WriteAmount >= 1 ? item.WriteAmount : item.Amount,
                };
            }
        }

        return new EndstoneContainerTransactionRecord
        {
            Player = native.Player,
            PlayerName = DecodeString(native.PlayerName),
            PlayerXuid = DecodeString(native.PlayerXuid),
            World = DecodeString(native.World),
            ContainerId = native.ContainerId,
            ContainerType = native.ContainerType,
            X = native.X,
            Y = native.Y,
            Z = native.Z,
            HasBlock = native.HasBlock != 0,
            Changes = Array.AsReadOnly(changes),
        };
    }

    /// <summary>Copies a changing sink's decision back into the shim's version 4 layout.</summary>
    internal static void WriteTransactionDecision(
        NativeContainerTransactionEvent* native,
        EndstoneContainerTransactionRecord record
    )
    {
        native->Cancel = record.Cancel ? 1 : 0;
        var pointer = (NativeContainerChange*)native->Changes;
        if (pointer == null)
        {
            return;
        }

        var count = (int)Math.Min(native->ChangeCount, (uint)record.Changes.Count);
        for (var index = 0; index < count; index++)
        {
            pointer[index].WriteAmount = record.Changes[index].WriteAmount;
        }
    }

    private static string DecodeString(NativeContainerStringView view)
    {
        if (view.Data == 0 || view.Size == 0 || view.Size > int.MaxValue)
        {
            return string.Empty;
        }

        return Marshal.PtrToStringUTF8(view.Data, (int)view.Size) ?? string.Empty;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnEvent(nint userData, NativeContainerEvent* native)
    {
        EndstoneContainerBridge? bridge;
        try
        {
            bridge =
                userData == 0
                    ? null
                    : GCHandle.FromIntPtr(userData).Target as EndstoneContainerBridge;
        }
        catch
        {
            return;
        }

        bridge?.Dispatch(native);
    }

    private void Dispatch(NativeContainerEvent* native)
    {
        if (native == null)
        {
            return;
        }

        try
        {
            if (native->Version == Version4)
            {
                if (native->Size < TransactionSize)
                {
                    _log(
                        $"Ignoring a container transaction event with size {native->Size} and version {native->Version}."
                    );
                    return;
                }

                DispatchTransaction((NativeContainerTransactionEvent*)native);
                return;
            }

            if (
                native->Version is < Version2 or > Version3
                || native->Size < Version2Size
                || (native->Version == Version3 && native->Size < Version3Size)
            )
            {
                _log(
                    $"Ignoring a container transaction event with size {native->Size} and version {native->Version}."
                );
                return;
            }

            var sink = _sink;
            sink?.Invoke(Decode(native));
        }
        catch (Exception exception)
        {
            _log($"A container transaction callback threw: {exception}");
        }
    }

    private void DispatchTransaction(NativeContainerTransactionEvent* native)
    {
        var sink = _changing;
        if (sink == null || native->ChangeCount == 0)
        {
            return;
        }

        if (native->ChangeCount > MaxTransactionChanges || native->Changes == 0)
        {
            _log(
                $"Ignoring a container transaction with {native->ChangeCount} changes."
            );
            return;
        }

        var record = DecodeTransaction(*native);
        sink(record);
        WriteTransactionDecision(native, record);
    }
}

/// <summary>One string view in the Endstone shim's container record.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeContainerStringView
{
    public nint Data;
    public nuint Size;
}

/// <summary>The shim's container record, mirroring <c>HosihikariContainerEvent</c>.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeContainerEvent
{
    public uint Size;
    public uint Version;
    public nint Player;
    public NativeContainerStringView PlayerName;
    public NativeContainerStringView PlayerXuid;
    public NativeContainerStringView World;
    public NativeContainerStringView ItemType;
    public int ContainerId;
    public int ContainerType;
    public int X;
    public int Y;
    public int Z;
    public int HasBlock;
    public int Amount;
    public int Action;
    public int Slot;

    // Version 3 additions, in declaration order after the version 2 slot (offset 116).
    public int PlayerSlot;
    public int ItemData;
    public NativeContainerStringView DisplayName;
    public NativeContainerStringView Lore;
}

/// <summary>One change in the shim's pre-execution container transaction record.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeContainerChange
{
    public int Slot;
    public int PlayerSlot;
    public int Amount;
    public int Action;
    public int ItemData;
    public int WriteAmount;
    public int Reserved;
    public int Padding;
    public NativeContainerStringView ItemType;
    public NativeContainerStringView DisplayName;
    public NativeContainerStringView Lore;
}

/// <summary>The shim's version 4 pre-execution container transaction record.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeContainerTransactionEvent
{
    public uint Size;
    public uint Version;
    public nint Player;
    public NativeContainerStringView PlayerName;
    public NativeContainerStringView PlayerXuid;
    public NativeContainerStringView World;
    public int X;
    public int Y;
    public int Z;
    public int HasBlock;
    public int ContainerId;
    public int ContainerType;
    public uint ChangeCount;
    public int Cancel;
    public nint Changes;
}
