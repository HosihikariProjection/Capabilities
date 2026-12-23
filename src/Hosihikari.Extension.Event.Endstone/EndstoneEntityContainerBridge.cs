using System.Runtime.InteropServices;
using System.Text;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>The Endstone shim's item-frame and actor-equipment read exports.</summary>
/// <remarks>
/// The carrier bootstrap loads the shim for its binding table; binding the exports here only
/// reopens the already-loaded library. The handle stays loaded for the process. Both calls run
/// on the server thread and copy their strings into the output buffer, so no borrowed native
/// pointer outlives the call.
/// </remarks>
internal sealed unsafe class EndstoneEntityContainerBridge : IEndstoneEntityContainerBridge
{
    /// <summary>The shim file name, beside the carrier package, per platform.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Endstone.Shim.dll";

    private const string UnixShimFileName = "libHosihikari.Binding.Endstone.Shim.so";

    private const string ItemFrameExport = "hosihikari_endstone_item_frame_read";
    private const string EquipmentExport = "hosihikari_endstone_actor_equipment_read";
    private const string LastErrorExport = "hosihikari_endstone_entity_container_last_error";

    private const int InitialBufferBytes = 256;
    private const int MaxItemTypeBytes = 512;

    private readonly nint _library;
    private readonly delegate* unmanaged[Cdecl]<
        byte*,
        nuint,
        int,
        int,
        int,
        byte*,
        nuint,
        nuint*,
        int*,
        int> _readItemFrame;
    private readonly delegate* unmanaged[Cdecl]<
        nint,
        int,
        byte*,
        nuint,
        nuint*,
        int*,
        int> _readEquipment;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    internal EndstoneEntityContainerBridge(string shimPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(shimPath);
        _library = NativeLibrary.Load(shimPath);
        try
        {
            _readItemFrame = (delegate* unmanaged[Cdecl]<
                byte*,
                nuint,
                int,
                int,
                int,
                byte*,
                nuint,
                nuint*,
                int*,
                int>)
                NativeLibrary.GetExport(_library, ItemFrameExport);
            _readEquipment = (delegate* unmanaged[Cdecl]<
                nint,
                int,
                byte*,
                nuint,
                nuint*,
                int*,
                int>)
                NativeLibrary.GetExport(_library, EquipmentExport);
            _lastError = (delegate* unmanaged[Cdecl]<nint>)
                NativeLibrary.GetExport(_library, LastErrorExport);
        }
        catch
        {
            NativeLibrary.Free(_library);
            throw;
        }
    }

    public EndstoneEntityContainerStatus ReadItemFrame(
        string world,
        int x,
        int y,
        int z,
        out EndstoneItemStackSnapshot item
    )
    {
        item = EndstoneItemStackSnapshot.Empty;
        var worldBytes = Encoding.UTF8.GetBytes(world);
        var buffer = new byte[InitialBufferBytes];
        fixed (byte* worldPointer = worldBytes)
        {
            for (var attempt = 0; attempt < 2; attempt++)
            {
                fixed (byte* bufferPointer = buffer)
                {
                    nuint length = 0;
                    var amount = 0;
                    var status = (EndstoneEntityContainerStatus)
                        _readItemFrame(
                            worldPointer,
                            (nuint)worldBytes.Length,
                            x,
                            y,
                            z,
                            bufferPointer,
                            (nuint)buffer.Length,
                            &length,
                            &amount
                        );
                    if (status == EndstoneEntityContainerStatus.Ok)
                    {
                        item = Decode(buffer, length, amount);
                        return status;
                    }

                    if (
                        status == EndstoneEntityContainerStatus.InvalidArgument
                        && length > (nuint)buffer.Length
                        && length <= MaxItemTypeBytes
                    )
                    {
                        buffer = new byte[(int)length];
                        continue;
                    }

                    return status;
                }
            }
        }

        return EndstoneEntityContainerStatus.InternalError;
    }

    public EndstoneEntityContainerStatus ReadEquipment(
        nint actor,
        int slot,
        out EndstoneItemStackSnapshot item
    )
    {
        item = EndstoneItemStackSnapshot.Empty;
        var buffer = new byte[InitialBufferBytes];
        for (var attempt = 0; attempt < 2; attempt++)
        {
            fixed (byte* bufferPointer = buffer)
            {
                nuint length = 0;
                var amount = 0;
                var status = (EndstoneEntityContainerStatus)
                    _readEquipment(
                        actor,
                        slot,
                        bufferPointer,
                        (nuint)buffer.Length,
                        &length,
                        &amount
                    );
                if (status == EndstoneEntityContainerStatus.Ok)
                {
                    item = Decode(buffer, length, amount);
                    return status;
                }

                if (
                    status == EndstoneEntityContainerStatus.InvalidArgument
                    && length > (nuint)buffer.Length
                    && length <= MaxItemTypeBytes
                )
                {
                    buffer = new byte[(int)length];
                    continue;
                }

                return status;
            }
        }

        return EndstoneEntityContainerStatus.InternalError;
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
            var directory = Path.GetDirectoryName(
                typeof(EndstoneEntityContainerBridge).Assembly.Location
            );
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            return Path.Combine(
                directory,
                OperatingSystem.IsWindows() ? ShimFileName : UnixShimFileName
            );
        }
    }

    /// <summary>Decodes a NUL-terminated item identifier and count from the shim output.</summary>
    internal static EndstoneItemStackSnapshot Decode(byte[] buffer, nuint length, int amount)
    {
        if (amount <= 0 || length == 0)
        {
            return EndstoneItemStackSnapshot.Empty;
        }

        var count = (int)Math.Min(length, (nuint)buffer.Length);
        var text = buffer.AsSpan(0, count);
        var terminator = text.IndexOf((byte)0);
        if (terminator >= 0)
        {
            text = text[..terminator];
        }

        if (text.IsEmpty)
        {
            return EndstoneItemStackSnapshot.Empty;
        }

        return new EndstoneItemStackSnapshot(Encoding.UTF8.GetString(text), amount);
    }
}
