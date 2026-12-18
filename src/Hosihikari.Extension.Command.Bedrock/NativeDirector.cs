using System.Runtime.InteropServices;
using Hosihikari.Binding.Bedrock.Interop;

namespace Hosihikari.Extension.Command.Bedrock;

/// <summary>The shim director as the service sees it; a fake stands in for unit tests.</summary>
/// <remarks>
/// Values cross as text/pointers because the native side already normalized them: argument values
/// are the parsed slots rendered to text, origins and outputs stay opaque pointers, and every call
/// answers through <see cref="LastError"/> when it fails.
/// </remarks>
internal unsafe interface IDirector
{
    /// <summary>Registers <paramref name="callback"/> to run once when the registry is captured.</summary>
    /// <returns>0 on success, -1 when the hook cannot be installed.</returns>
    int Capture(nint callback, nint userData);

    /// <summary>0 absent, 1 registered by this shim, 2 registered by someone else, -1 error.</summary>
    int Probe(nint registry, string name);

    /// <summary>Creates or refreshes a registration; see the shim export for the return values.</summary>
    int Register(
        nint registry,
        string name,
        string description,
        int permission,
        ushort flags,
        IReadOnlyList<CommandArgument> arguments,
        int optionalCount,
        nint invoke,
        nint userData
    );

    /// <summary>The origin's reported name; valid only during the call.</summary>
    string SenderName(nint origin);

    /// <summary>The origin's entity, or zero for a non-entity origin.</summary>
    nint SenderPlayer(nint origin);

    /// <summary>The origin's permission level; valid only during the call.</summary>
    CommandPermission SenderPermission(nint origin);

    /// <summary>Writes one success line; one call per line.</summary>
    void Success(nint output, string line);

    /// <summary>Writes one error line; one call per line.</summary>
    void Error(nint output, string line);

    /// <summary>The shim's last error text, if any.</summary>
    string? LastError();
}

/// <summary>The shim's string view: UTF-8 bytes, not NUL terminated.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeStringView
{
    public nint Data;
    public nuint Size;
}

/// <summary>One argument declaration as the shim takes it.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeArgumentSpec
{
    public int Kind;
    public NativeStringView Name;
}

/// <summary>The direct export binding over the loaded shim.</summary>
internal sealed unsafe class NativeDirector : IDirector
{
    // Keep the enum inside the class namespaced apart from the contract's kind order: the shim
    // numbers these itself (int, bool, float, string) because the parse rules branch on them.
    internal const int KindInt = 0;
    internal const int KindBool = 1;
    internal const int KindFloat = 2;
    internal const int KindString = 3;

    private readonly nint _library;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _capture;
    private readonly delegate* unmanaged[Cdecl]<nint, NativeStringView, int> _probe;
    private readonly delegate* unmanaged[Cdecl]<
        nint,
        NativeStringView,
        NativeStringView,
        int,
        ushort,
        NativeArgumentSpec*,
        nuint,
        nuint,
        nint,
        nint,
        nint*,
        int> _register;
    private readonly delegate* unmanaged[Cdecl]<nint, nint> _senderName;
    private readonly delegate* unmanaged[Cdecl]<nint, nint> _senderPlayer;
    private readonly delegate* unmanaged[Cdecl]<nint, int> _senderPermission;
    private readonly delegate* unmanaged[Cdecl]<nint, NativeStringView, void> _success;
    private readonly delegate* unmanaged[Cdecl]<nint, NativeStringView, void> _error;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    /// <summary>Binds every director export of the shim at <paramref name="shimPath"/>.</summary>
    /// <remarks>The table is loaded first so the rest of the surface works too; the returned
    /// library reference is freed by the component on stop.</remarks>
    public NativeDirector(string shimPath)
    {
        NativeMethods.Load(shimPath);
        _library = NativeLibrary.Load(shimPath);
        try
        {
            _capture = (delegate* unmanaged[Cdecl]<nint, nint, int>)
                NativeLibrary.GetExport(_library, "hosihikari_bedrock_command_capture");
            _probe = (delegate* unmanaged[Cdecl]<nint, NativeStringView, int>)
                NativeLibrary.GetExport(_library, "hosihikari_bedrock_command_probe");
            _register = (delegate* unmanaged[Cdecl]<
                nint, NativeStringView, NativeStringView, int, ushort, NativeArgumentSpec*, nuint, nuint, nint, nint, nint*, int>)
                NativeLibrary.GetExport(_library, "hosihikari_bedrock_command_register");
            _senderName = (delegate* unmanaged[Cdecl]<nint, nint>)
                NativeLibrary.GetExport(_library, "hosihikari_bedrock_command_sender_name");
            _senderPlayer = (delegate* unmanaged[Cdecl]<nint, nint>)
                NativeLibrary.GetExport(_library, "hosihikari_bedrock_command_sender_player");
            // Optional: the frozen 1.21.3 shim carries it; a shim without it falls back to the
            // managed interop call below.
            if (
                NativeLibrary.TryGetExport(
                    _library,
                    "hosihikari_bedrock_command_sender_permission",
                    out var senderPermission
                )
            )
            {
                _senderPermission = (delegate* unmanaged[Cdecl]<nint, int>)senderPermission;
            }
            _success = (delegate* unmanaged[Cdecl]<nint, NativeStringView, void>)
                NativeLibrary.GetExport(_library, "hosihikari_bedrock_command_output_success");
            _error = (delegate* unmanaged[Cdecl]<nint, NativeStringView, void>)
                NativeLibrary.GetExport(_library, "hosihikari_bedrock_command_output_error");
            _lastError = (delegate* unmanaged[Cdecl]<nint>)
                NativeLibrary.GetExport(_library, "hosihikari_bedrock_command_last_error");
        }
        catch
        {
            NativeLibrary.Free(_library);
            throw;
        }
    }

    /// <summary>Drops this binding's library reference; the shim stays loaded for the table's users.</summary>
    public void Release() => NativeLibrary.Free(_library);

    public int Capture(nint callback, nint userData) => _capture(callback, userData);

    public int Probe(nint registry, string name)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(name);
        fixed (byte* data = bytes)
        {
            return _probe(registry, new NativeStringView { Data = (nint)data, Size = (nuint)bytes.Length });
        }
    }

    public int Register(
        nint registry,
        string name,
        string description,
        int permission,
        ushort flags,
        IReadOnlyList<CommandArgument> arguments,
        int optionalCount,
        nint invoke,
        nint userData
    )
    {
        var nameBytes = System.Text.Encoding.UTF8.GetBytes(name);
        var descriptionBytes = System.Text.Encoding.UTF8.GetBytes(description);
        var names = new byte[arguments.Count][];
        var blockSize = 0;
        for (var index = 0; index < arguments.Count; ++index)
        {
            names[index] = System.Text.Encoding.UTF8.GetBytes(arguments[index].Name);
            blockSize += names[index].Length;
        }

        var block = new byte[Math.Max(blockSize, 1)];
        var specs = new NativeArgumentSpec[Math.Max(arguments.Count, 1)];
        fixed (byte* nameData = nameBytes)
        fixed (byte* descriptionData = descriptionBytes)
        fixed (byte* blockData = block)
        fixed (NativeArgumentSpec* specData = specs)
        {
            var cursor = 0;
            for (var index = 0; index < arguments.Count; ++index)
            {
                var bytes = names[index];
                bytes.CopyTo(block.AsSpan(cursor));
                specs[index] = new NativeArgumentSpec
                {
                    Kind = KindOf(arguments[index].Kind),
                    Name = new NativeStringView
                    {
                        Data = (nint)(blockData + cursor),
                        Size = (nuint)bytes.Length,
                    },
                };
                cursor += bytes.Length;
            }

            return _register(
                registry,
                new NativeStringView { Data = (nint)nameData, Size = (nuint)nameBytes.Length },
                new NativeStringView { Data = (nint)descriptionData, Size = (nuint)descriptionBytes.Length },
                permission,
                flags,
                specData,
                (nuint)arguments.Count,
                (nuint)optionalCount,
                invoke,
                userData,
                null
            );
        }
    }

    public string SenderName(nint origin)
    {
        var pointer = _senderName(origin);
        return pointer == 0 ? "" : Marshal.PtrToStringUTF8(pointer) ?? "";
    }

    public nint SenderPlayer(nint origin) => _senderPlayer(origin);

    public CommandPermission SenderPermission(nint origin) =>
        _senderPermission != null
            ? (CommandPermission)_senderPermission(origin)
            : (CommandPermission)CommandOrigin.Borrow(origin).getPermissionsLevel();

    public void Success(nint output, string line)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(line);
        fixed (byte* data = bytes)
        {
            _success(output, new NativeStringView { Data = (nint)data, Size = (nuint)bytes.Length });
        }
    }

    public void Error(nint output, string line)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(line);
        fixed (byte* data = bytes)
        {
            _error(output, new NativeStringView { Data = (nint)data, Size = (nuint)bytes.Length });
        }
    }

    public string? LastError()
    {
        var pointer = _lastError();
        return pointer == 0 ? null : Marshal.PtrToStringUTF8(pointer);
    }

    internal static int KindOf(CommandArgumentKind kind) =>
        kind switch
        {
            CommandArgumentKind.Integer => KindInt,
            CommandArgumentKind.Boolean => KindBool,
            CommandArgumentKind.Float => KindFloat,
            CommandArgumentKind.String => KindString,
            CommandArgumentKind.Message => throw new NotSupportedException(
                "The Bedrock carrier does not support the Message argument kind."
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown argument kind."),
        };
}
