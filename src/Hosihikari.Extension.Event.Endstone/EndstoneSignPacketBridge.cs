using System.Runtime.InteropServices;
using System.Text;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>The Endstone shim's sign packet parsing exports over the loaded library.</summary>
/// <remarks>
/// The carrier bootstrap loads the shim for its binding table; opening it by path here only
/// reopens the already-loaded library. The handle is kept for the process: the shim backs every
/// live game object and must not be unloaded.
/// </remarks>
internal sealed unsafe class EndstoneSignPacketBridge : IEndstoneSignPacketBridge
{
    /// <summary>The shim file name, beside the carrier package, per platform.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Endstone.Shim.dll";

    private const string UnixShimFileName = "libHosihikari.Binding.Endstone.Shim.so";

    private const string OpenExport = "hosihikari_endstone_sign_open_packet";
    private const string EditExport = "hosihikari_endstone_sign_edit_packet";
    private const string LastErrorExport = "hosihikari_endstone_sign_last_error";

    private const int LineCount = 4;
    private const int MaxPayloadBytes = 1 << 20;

    private readonly nint _library;
    private readonly delegate* unmanaged[Cdecl]<nint, int*, int*, int*, int*, int> _open;
    private readonly delegate* unmanaged[Cdecl]<nint, NativeSignEditInfo*, byte*, nuint, nuint*, int> _edit;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    internal EndstoneSignPacketBridge(string shimPath)
    {
        _library = NativeLibrary.Load(shimPath);
        try
        {
            _open = (delegate* unmanaged[Cdecl]<nint, int*, int*, int*, int*, int>)
                NativeLibrary.GetExport(_library, OpenExport);
            _edit = (delegate* unmanaged[Cdecl]<
                nint,
                NativeSignEditInfo*,
                byte*,
                nuint,
                nuint*,
                int
            >)
                NativeLibrary.GetExport(_library, EditExport);
            _lastError = (delegate* unmanaged[Cdecl]<nint>)
                NativeLibrary.GetExport(_library, LastErrorExport);
        }
        catch
        {
            NativeLibrary.Free(_library);
            throw;
        }
    }

    public EndstoneSignPacketStatus Open(nint eventHandle)
    {
        int x = 0;
        int y = 0;
        int z = 0;
        int isFront = 0;
        return (EndstoneSignPacketStatus)_open(eventHandle, &x, &y, &z, &isFront);
    }

    public EndstoneSignPacketStatus ReadEdit(nint eventHandle, out EndstoneSignEditRecord? record)
    {
        record = null;
        var info = default(NativeSignEditInfo);
        nuint required = 0;
        var status = (EndstoneSignPacketStatus) _edit(eventHandle, &info, null, 0, &required);
        if (status != EndstoneSignPacketStatus.Ok)
        {
            return status;
        }

        if (required == 0 || required > MaxPayloadBytes)
        {
            return EndstoneSignPacketStatus.InternalError;
        }

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var capacity = required;
            var payload = new byte[(int)capacity];
            nuint length = 0;
            fixed (byte* payloadPointer = payload)
            {
                status = (EndstoneSignPacketStatus)
                    _edit(eventHandle, &info, payloadPointer, capacity, &length);
            }

            if (status == EndstoneSignPacketStatus.Ok)
            {
                if (length > capacity || !TryDecodeLines(payload, (int)length, out var lines))
                {
                    return EndstoneSignPacketStatus.InternalError;
                }

                record = new EndstoneSignEditRecord
                {
                    X = info.X,
                    Y = info.Y,
                    Z = info.Z,
                    IsFront = info.IsFront != 0,
                    Lines = lines,
                };
                return EndstoneSignPacketStatus.Ok;
            }

            if (
                status == EndstoneSignPacketStatus.InvalidArgument
                && length > capacity
                && length <= MaxPayloadBytes
            )
            {
                required = length;
                continue;
            }

            return status;
        }

        return EndstoneSignPacketStatus.InternalError;
    }

    public string? LastError()
    {
        var pointer = _lastError();
        return pointer == 0 ? null : Marshal.PtrToStringUTF8(pointer);
    }

    /// <summary>Decodes the shim's four NUL-terminated UTF-8 sign lines.</summary>
    internal static bool TryDecodeLines(byte[] payload, int length, out string[] lines)
    {
        lines = [];
        if (length < 0 || length > payload.Length)
        {
            return false;
        }

        var decoded = new string[LineCount];
        var offset = 0;
        for (var index = 0; index < LineCount; index++)
        {
            if (offset >= length)
            {
                return false;
            }

            var end = Array.IndexOf(payload, (byte)0, offset, length - offset);
            if (end < 0)
            {
                return false;
            }

            decoded[index] = Encoding.UTF8.GetString(payload, offset, end - offset);
            offset = end + 1;
        }

        if (offset != length)
        {
            return false;
        }

        lines = decoded;
        return true;
    }

    /// <summary>The shim next to this assembly, where the carrier package places it.</summary>
    internal static string DefaultPath
    {
        get
        {
            var directory = Path.GetDirectoryName(
                typeof(EndstoneSignPacketBridge).Assembly.Location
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
}

/// <summary>The shim's sign edit information, mirroring <c>HosihikariSignEditInfo</c>.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeSignEditInfo
{
    public int X;
    public int Y;
    public int Z;
    public int IsFront;
}
