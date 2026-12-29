using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>The Bedrock shim's container hook exports over the loaded shim library.</summary>
/// <remarks>
/// The shim mirrors the Endstone container bridge's version 4 transaction record and version 3
/// success record. The reverse entry decodes the native record, hands it to the service sink and
/// writes the changing sink's cancel/quantity decision back into the transaction record. Every
/// failure inside the entry is logged and swallowed so no managed exception crosses into the
/// game.
/// </remarks>
internal sealed unsafe class BedrockContainerBridge : IBedrockContainerBridge
{
    /// <summary>The shim file name, beside this assembly in the carrier package.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Bedrock.Shim.dll";

    private const string AttachExport = "hosihikari_bedrock_container_attach";
    private const string DetachExport = "hosihikari_bedrock_container_detach";
    private const string LastErrorExport = "hosihikari_bedrock_container_last_error";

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

    private Action<BedrockContainerRecord>? _sink;
    private Action<BedrockContainerTransactionRecord>? _changing;
    private GCHandle _handle;

    internal BedrockContainerBridge(string shimPath, Action<string> log)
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
        Action<BedrockContainerRecord> sink,
        Action<BedrockContainerTransactionRecord>? changing = null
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
            (nint)(delegate* unmanaged[Cdecl]<nint, NativeBedrockContainerEvent*, void>)&OnEvent,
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
                typeof(BedrockContainerBridge).Assembly.Location
            );
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            return System.IO.Path.Combine(directory, ShimFileName);
        }
    }

    /// <summary>Copies one successful record out of the shim's version 3 layout.</summary>
    internal static BedrockContainerRecord Decode(NativeBedrockContainerEvent* native)
    {
        var hasVersion3 = native->Version >= Version3 && native->Size >= Version3Size;
        return new BedrockContainerRecord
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

    /// <summary>Copies one successful record from a managed copy of the native layout.</summary>
    internal static BedrockContainerRecord Decode(NativeBedrockContainerEvent native) =>
        Decode(&native);

    /// <summary>Copies one pre-execution transaction out of the shim's version 4 layout.</summary>
    internal static BedrockContainerTransactionRecord DecodeTransaction(
        NativeBedrockContainerTransactionEvent native
    )
    {
        var count = (int)Math.Min(native.ChangeCount, (uint)MaxTransactionChanges);
        var changes = new BedrockContainerChangeRecord[count];
        unsafe
        {
            var pointer = (NativeBedrockContainerChange*)native.Changes;
            for (var index = 0; index < count; index++)
            {
                if (pointer == null)
                {
                    changes[index] = new BedrockContainerChangeRecord();
                    continue;
                }

                var item = pointer[index];
                changes[index] = new BedrockContainerChangeRecord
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

        return new BedrockContainerTransactionRecord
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
        NativeBedrockContainerTransactionEvent* native,
        BedrockContainerTransactionRecord record
    )
    {
        native->Cancel = record.Cancel ? 1 : 0;
        var pointer = (NativeBedrockContainerChange*)native->Changes;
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

    private static string DecodeString(NativeBedrockContainerStringView view)
    {
        if (view.Data == 0 || view.Size == 0 || view.Size > int.MaxValue)
        {
            return string.Empty;
        }

        return Marshal.PtrToStringUTF8(view.Data, (int)view.Size) ?? string.Empty;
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

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnEvent(nint userData, NativeBedrockContainerEvent* native)
    {
        BedrockContainerBridge? bridge;
        try
        {
            bridge =
                userData == 0
                    ? null
                    : GCHandle.FromIntPtr(userData).Target as BedrockContainerBridge;
        }
        catch
        {
            return;
        }

        bridge?.Dispatch(native);
    }

    private void Dispatch(NativeBedrockContainerEvent* native)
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
                        $"Ignoring a Bedrock container transaction event with size {native->Size} and version {native->Version}."
                    );
                    return;
                }

                DispatchTransaction((NativeBedrockContainerTransactionEvent*)native);
                return;
            }

            if (
                native->Version is < Version2 or > Version3
                || native->Size < Version2Size
                || (native->Version == Version3 && native->Size < Version3Size)
            )
            {
                _log(
                    $"Ignoring a Bedrock container transaction event with size {native->Size} and version {native->Version}."
                );
                return;
            }

            var sink = _sink;
            sink?.Invoke(Decode(native));
        }
        catch (Exception exception)
        {
            _log($"A Bedrock container transaction callback threw: {exception}");
        }
    }

    private void DispatchTransaction(NativeBedrockContainerTransactionEvent* native)
    {
        var sink = _changing;
        if (sink == null || native->ChangeCount == 0)
        {
            return;
        }

        if (native->ChangeCount > MaxTransactionChanges || native->Changes == 0)
        {
            _log($"Ignoring a Bedrock container transaction with {native->ChangeCount} changes.");
            return;
        }

        var record = DecodeTransaction(*native);
        sink(record);
        WriteTransactionDecision(native, record);
    }
}

/// <summary>One string view in the Bedrock shim's container record.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeBedrockContainerStringView
{
    public nint Data;
    public nuint Size;
}

/// <summary>The shim's successful container record, mirroring its version 3 layout.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeBedrockContainerEvent
{
    public uint Size;
    public uint Version;
    public nint Player;
    public NativeBedrockContainerStringView PlayerName;
    public NativeBedrockContainerStringView PlayerXuid;
    public NativeBedrockContainerStringView World;
    public NativeBedrockContainerStringView ItemType;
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
    public NativeBedrockContainerStringView DisplayName;
    public NativeBedrockContainerStringView Lore;
}

/// <summary>One change in the shim's pre-execution container transaction record.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeBedrockContainerChange
{
    public int Slot;
    public int PlayerSlot;
    public int Amount;
    public int Action;
    public int ItemData;
    public int WriteAmount;
    public int Reserved;
    public int Padding;
    public NativeBedrockContainerStringView ItemType;
    public NativeBedrockContainerStringView DisplayName;
    public NativeBedrockContainerStringView Lore;
}

/// <summary>The shim's version 4 pre-execution container transaction record.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeBedrockContainerTransactionEvent
{
    public uint Size;
    public uint Version;
    public nint Player;
    public NativeBedrockContainerStringView PlayerName;
    public NativeBedrockContainerStringView PlayerXuid;
    public NativeBedrockContainerStringView World;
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
