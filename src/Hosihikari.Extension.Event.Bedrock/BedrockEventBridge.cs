using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Hosihikari.Binding.Bedrock.Interop;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>The shim's player event exports over the library loaded for this assembly.</summary>
/// <remarks>
/// The shim carries the binding table too, so <see cref="NativeMethods.Load"/> runs first. The
/// library stays loaded for the process: hooks jump into it and must never outlive it. The
/// reverse entry decodes the native record, hands it to the service sink, and writes the chosen
/// action (and rewrite bytes) back into the native record. Every failure inside the entry is
/// logged and leaves the action at allow; no managed exception crosses into the game.
/// </remarks>
internal sealed unsafe class BedrockEventBridge : IBedrockEventBridge
{
    /// <summary>The shim file name, beside the carrier package.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Bedrock.Shim.dll";

    private const string AttachExport = "hosihikari_bedrock_event_attach";
    private const string DetachExport = "hosihikari_bedrock_event_detach";
    private const string LastErrorExport = "hosihikari_bedrock_event_last_error";

    private const uint EventVersion = 1;

    private readonly nint _library;
    private readonly Action<string> _log;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _attach;
    private readonly delegate* unmanaged[Cdecl]<void> _detach;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    private Action<BedrockEvent>? _sink;
    private GCHandle _handle;

    internal BedrockEventBridge(string shimPath, Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(log);
        NativeMethods.Load(shimPath);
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

    public int Attach(Action<BedrockEvent> sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (_handle.IsAllocated)
        {
            throw new InvalidOperationException("The event bridge is already attached.");
        }

        _sink = sink;
        _handle = GCHandle.Alloc(this);
        var result = _attach(
            (nint)(delegate* unmanaged[Cdecl]<nint, NativeEvent*, void>)&OnEvent,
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
                typeof(BedrockEventBridge).Assembly.Location
            );
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            return System.IO.Path.Combine(directory, ShimFileName);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnEvent(nint userData, NativeEvent* native)
    {
        BedrockEventBridge? bridge;
        try
        {
            bridge = userData == 0 ? null : GCHandle.FromIntPtr(userData).Target as BedrockEventBridge;
        }
        catch
        {
            return;
        }

        bridge?.Dispatch(native);
    }

    private void Dispatch(NativeEvent* native)
    {
        if (native == null)
        {
            return;
        }

        // The shim initializes the action to allow; the entry owns the write-back from here.
        native->Action = (int)BedrockEventAction.Allow;
        native->RewriteSize = 0;
        try
        {
            if (native->Size < (uint)sizeof(NativeEvent) || native->Version != EventVersion)
            {
                return;
            }

            var sink = _sink;
            if (sink is null)
            {
                return;
            }

            var kind = (BedrockEventKind)native->Kind;
            var rewriteCapacity =
                native->RewriteCapacity > int.MaxValue ? int.MaxValue : (int)native->RewriteCapacity;
            var isChat = kind == BedrockEventKind.Chat;
            var decoded = new BedrockEvent
            {
                Kind = kind,
                Player = native->Player,
                Name = Decode(native->Name),
                Xuid = Decode(native->Xuid),
                Message = isChat ? Decode(native->Message) : string.Empty,
                RewriteCapacity = isChat && native->Rewrite != 0 ? rewriteCapacity : 0,
            };
            sink(decoded);
            if (!isChat)
            {
                return;
            }

            if (decoded.Cancelled)
            {
                native->Action = (int)BedrockEventAction.Cancel;
                return;
            }

            var rewritten = decoded.RewrittenMessage;
            if (rewritten is null)
            {
                return;
            }

            if (native->Rewrite == 0 || native->RewriteCapacity == 0)
            {
                _log("A chat rewrite was refused: the shim supplied no rewrite buffer.");
                return;
            }

            var count = Encoding.UTF8.GetByteCount(rewritten);
            if (count == 0 || (nuint)count > native->RewriteCapacity)
            {
                _log(
                    $"A chat rewrite of {count} bytes was refused (capacity {native->RewriteCapacity}); the original message is kept."
                );
                return;
            }

            var written = Encoding.UTF8.GetBytes(
                rewritten,
                new Span<byte>((void*)native->Rewrite, count)
            );
            native->RewriteSize = (nuint)written;
            native->Action = (int)BedrockEventAction.Rewrite;
        }
        catch (Exception exception)
        {
            native->Action = (int)BedrockEventAction.Allow;
            native->RewriteSize = 0;
            _log($"A player event callback threw: {exception}");
        }
    }

    private static string Decode(NativeStringView view)
    {
        if (view.Data == 0 || view.Size == 0 || view.Size > int.MaxValue)
        {
            return string.Empty;
        }

        return Marshal.PtrToStringUTF8(view.Data, (int)view.Size) ?? string.Empty;
    }
}

/// <summary>One string view in the shim's event record.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeStringView
{
    public nint Data;
    public nuint Size;
}

/// <summary>The shim's event record, mirroring <c>HosihikariEvent</c> in <c>event_bridge.h</c>.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeEvent
{
    public uint Size;
    public uint Version;
    public int Kind;
    public int Action;
    public nint Player;
    public NativeStringView Name;
    public NativeStringView Xuid;
    public NativeStringView Message;
    public nint Rewrite;
    public nuint RewriteCapacity;
    public nuint RewriteSize;
}
