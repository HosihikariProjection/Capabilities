using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Hosihikari.Extension.Event.LeviLamina;

/// <summary>The LeviLamina shim's entity hook exports over the loaded shim library.</summary>
/// <remarks>
/// The carrier bootstrap already loads the shim for its binding table; binding the entity exports
/// here only reopens the same library. The reverse entry decodes the native record (copying every
/// borrowed string view into managed memory) and hands it to the service sink; every failure is
/// logged and swallowed so no managed exception crosses into the game.
/// </remarks>
internal sealed unsafe class LeviLaminaEntityBridge : ILeviLaminaEntityBridge
{
    /// <summary>The shim file name, beside the carrier package.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.LeviLamina.Shim.dll";

    private const string AttachExport = "hosihikari_levilamina_entity_attach";
    private const string DetachExport = "hosihikari_levilamina_entity_detach";
    private const string LastErrorExport = "hosihikari_levilamina_entity_last_error";

    internal const uint Version1 = 1;
    internal const uint Version2 = 2;
    internal const uint Version3 = 3;
    internal const uint Version4 = 4;
    internal const uint Version1Size = 112;
    internal const uint Version2Size = 192;
    internal const uint Version3Size = 240;
    internal const uint Version4Size = 248;

    private readonly nint _library;
    private readonly Action<string> _log;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _attach;
    private readonly delegate* unmanaged[Cdecl]<void> _detach;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    private Action<LeviLaminaEntityRecord>? _sink;
    private GCHandle _handle;

    internal LeviLaminaEntityBridge(string shimPath, Action<string> log)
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

    public int Attach(Action<LeviLaminaEntityRecord> sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (_handle.IsAllocated)
        {
            throw new InvalidOperationException("The entity bridge is already attached.");
        }

        _sink = sink;
        _handle = GCHandle.Alloc(this);
        var result = _attach(
            (nint)(delegate* unmanaged[Cdecl]<nint, NativeEntityEvent*, void>)&OnEvent,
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
                typeof(LeviLaminaEntityBridge).Assembly.Location
            );
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            return System.IO.Path.Combine(directory, ShimFileName);
        }
    }

    /// <summary>Copies one native entity record out of the shim's layout.</summary>
    internal static LeviLaminaEntityRecord Decode(NativeEntityEvent native) => Decode(&native);

    /// <summary>Copies one native entity record, reading the appended tails only when present.</summary>
    internal static LeviLaminaEntityRecord Decode(NativeEntityEvent* native)
    {
        var hasTail = native->Version >= Version2 && native->Size >= Version2Size;
        var hasBlockTail = native->Version >= Version3 && native->Size >= Version3Size;
        var hasWorldTail = native->Version >= Version4 && native->Size >= Version4Size;
        return new()
        {
            Kind = native->Kind,
            Actor = native->Actor,
            X = native->X,
            Y = native->Y,
            Z = native->Z,
            EntityId = native->EntityId,
            World = Decode(native->World),
            EntityType = Decode(native->EntityType),
            BlockType = Decode(native->BlockType),
            BlockStates = Decode(native->BlockStates),
            SourceEntityId = hasTail ? native->SourceEntityId : 0,
            SourceEntityType = hasTail ? Decode(native->SourceEntityType) : string.Empty,
            KnockbackX = hasTail ? native->KnockbackX : 0f,
            KnockbackY = hasTail ? native->KnockbackY : 0f,
            KnockbackZ = hasTail ? native->KnockbackZ : 0f,
            FromX = hasTail ? native->FromX : 0f,
            FromY = hasTail ? native->FromY : 0f,
            FromZ = hasTail ? native->FromZ : 0f,
            FromYaw = hasTail ? native->FromYaw : 0f,
            FromPitch = hasTail ? native->FromPitch : 0f,
            ToX = hasTail ? native->ToX : 0f,
            ToY = hasTail ? native->ToY : 0f,
            ToZ = hasTail ? native->ToZ : 0f,
            ToYaw = hasTail ? native->ToYaw : 0f,
            ToPitch = hasTail ? native->ToPitch : 0f,
            SourceItemType = hasBlockTail ? Decode(native->SourceItemType) : string.Empty,
            ResultItemType = hasBlockTail ? Decode(native->ResultItemType) : string.Empty,
            Direction = hasBlockTail ? native->Direction : -1,
            SourceAmount = hasBlockTail ? native->SourceAmount : 0,
            ResultAmount = hasBlockTail ? native->ResultAmount : 0,
            State = hasWorldTail ? native->State : 0,
        };
    }

    /// <summary>Copies the sink's cancel and teleport decisions back into the shim's layout.</summary>
    internal static void WriteDecision(NativeEntityEvent* native, LeviLaminaEntityRecord record)
    {
        native->Cancel = record.Cancel ? 1 : 0;
        if (native->Version >= Version2 && native->Size >= Version2Size)
        {
            native->ToX = record.ToX;
            native->ToY = record.ToY;
            native->ToZ = record.ToZ;
            native->ToYaw = record.ToYaw;
            native->ToPitch = record.ToPitch;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnEvent(nint userData, NativeEntityEvent* native)
    {
        LeviLaminaEntityBridge? bridge;
        try
        {
            bridge =
                userData == 0
                    ? null
                    : GCHandle.FromIntPtr(userData).Target as LeviLaminaEntityBridge;
        }
        catch
        {
            return;
        }

        bridge?.Dispatch(native);
    }

    private void Dispatch(NativeEntityEvent* native)
    {
        if (native == null)
        {
            return;
        }

        try
        {
            if (
                native->Size < Version1Size
                || native->Version < Version1
                || native->Version > Version4
            )
            {
                _log(
                    $"Ignoring a LeviLamina entity event with size {native->Size} and version {native->Version}."
                );
                return;
            }

            if (
                (native->Version >= Version2 && native->Size < Version2Size)
                || (native->Version >= Version3 && native->Size < Version3Size)
                || (native->Version >= Version4 && native->Size < Version4Size)
            )
            {
                _log(
                    $"Ignoring a LeviLamina entity event with size {native->Size} and version {native->Version}."
                );
                return;
            }

            var isActionKind =
                native->Kind == (int)LeviLaminaEntityKind.EntityKnockback
                || native->Kind == (int)LeviLaminaEntityKind.EntityTeleport;
            if (isActionKind && native->Version < Version2)
            {
                _log(
                    $"Ignoring a LeviLamina entity action event with size {native->Size} and version {native->Version}."
                );
                return;
            }

            var isBlockEventKind =
                native->Kind == (int)LeviLaminaEntityKind.BlockCook
                || native->Kind == (int)LeviLaminaEntityKind.BlockPistonExtend
                || native->Kind == (int)LeviLaminaEntityKind.BlockPistonRetract
                || native->Kind == (int)LeviLaminaEntityKind.LeavesDecay;
            if (isBlockEventKind && native->Version < Version3)
            {
                _log(
                    $"Ignoring a LeviLamina block event with size {native->Size} and version {native->Version}."
                );
                return;
            }

            var isWorldEventKind =
                native->Kind == (int)LeviLaminaEntityKind.ChunkLoad
                || native->Kind == (int)LeviLaminaEntityKind.ChunkUnload
                || native->Kind == (int)LeviLaminaEntityKind.WeatherChange
                || native->Kind == (int)LeviLaminaEntityKind.ThunderChange;
            if (isWorldEventKind && native->Version < Version4)
            {
                _log(
                    $"Ignoring a LeviLamina world event with size {native->Size} and version {native->Version}."
                );
                return;
            }

            var sink = _sink;
            if (sink == null)
            {
                return;
            }

            var record = Decode(native);
            sink(record);
            WriteDecision(native, record);
        }
        catch (Exception exception)
        {
            _log($"A LeviLamina entity callback threw: {exception}");
        }
    }

    private static string Decode(NativeEntityStringView view)
    {
        if (view.Data == 0 || view.Size == 0 || view.Size > int.MaxValue)
        {
            return string.Empty;
        }

        return Marshal.PtrToStringUTF8(view.Data, (int)view.Size) ?? string.Empty;
    }
}

/// <summary>One string view in the shim's entity record.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeEntityStringView
{
    public nint Data;
    public nuint Size;
}

/// <summary>The entity record the LeviLamina shim hands over, mirroring its C layout.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeEntityEvent
{
    public uint Size;
    public uint Version;
    public int Kind;
    public int Cancel;
    public nint Actor;
    public int X;
    public int Y;
    public int Z;
    public int Reserved;
    public long EntityId;
    public NativeEntityStringView World;
    public NativeEntityStringView EntityType;
    public NativeEntityStringView BlockType;
    public NativeEntityStringView BlockStates;

    // Version 2 additions, in declaration order at the tail of the version 1 record.
    public long SourceEntityId;
    public NativeEntityStringView SourceEntityType;
    public float KnockbackX;
    public float KnockbackY;
    public float KnockbackZ;
    public float FromX;
    public float FromY;
    public float FromZ;
    public float FromYaw;
    public float FromPitch;
    public float ToX;
    public float ToY;
    public float ToZ;
    public float ToYaw;
    public float ToPitch;

    // Version 3 additions, in declaration order at the tail of the version 2 record.
    public NativeEntityStringView SourceItemType;
    public NativeEntityStringView ResultItemType;
    public int Direction;
    public int SourceAmount;
    public int ResultAmount;
    public int Padding;

    // Version 4 addition, at offset 240 after the version 3 tail's padding (244-247 is trailing
    // padding for the 8-byte struct alignment).
    public int State;
}
