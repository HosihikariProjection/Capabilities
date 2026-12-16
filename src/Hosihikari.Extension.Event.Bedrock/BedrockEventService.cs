using System.Text;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>The event capability over the self-hosted carrier's player hooks.</summary>
/// <remarks>
/// Join and leave publish the matching contract events; chat publishes a cancellable
/// <see cref="PlayerChatEvent"/> and turns the handler decision into the shim's action. Events
/// dispatch synchronously on the server thread, inside the native handler, so handlers must not
/// block and the player view is only valid for the callback. A rewrite that would not fit the
/// shim's buffer falls back to the original message instead of being truncated.
/// </remarks>
internal sealed class BedrockEventService
{
    private readonly IBedrockEventBridge _bridge;
    private readonly IEventBus _bus;
    private readonly Action<string> _log;
    private readonly Lock _gate = new();
    private int _running;
    private int _stopped;

    internal BedrockEventService(IBedrockEventBridge bridge, IEventBus bus, Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(bridge);
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(log);
        _bridge = bridge;
        _bus = bus;
        _log = log;
    }

    /// <summary>Attaches the native hooks and marks the capability available on success.</summary>
    /// <exception cref="InvalidOperationException">The hooks could not be installed.</exception>
    internal void Start()
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _stopped) != 0)
            {
                throw new InvalidOperationException("The event service has been stopped.");
            }

            if (Interlocked.Exchange(ref _running, 1) == 1)
            {
                throw new InvalidOperationException("The event service is already started.");
            }
        }

        var result = _bridge.Attach(OnEvent);
        if (result != 0)
        {
            Volatile.Write(ref _running, 0);
            throw new InvalidOperationException(
                $"The event hooks could not be attached: {_bridge.LastError() ?? result.ToString()}."
            );
        }

        EventExtension.MarkAvailable();
    }

    /// <summary>Removes the hooks; idempotent.</summary>
    internal void Stop()
    {
        bool detach;
        lock (_gate)
        {
            detach = Interlocked.Exchange(ref _stopped, 1) == 0;
        }

        if (!detach)
        {
            return;
        }

        Volatile.Write(ref _running, 0);
        _bridge.Detach();
    }

    private void OnEvent(BedrockEvent source)
    {
        if (Volatile.Read(ref _running) == 0 || Volatile.Read(ref _stopped) != 0)
        {
            return;
        }

        try
        {
            switch (source.Kind)
            {
                case BedrockEventKind.Join:
                    _bus.Publish(new PlayerJoinEvent(new BedrockPlayerView(source)));
                    break;
                case BedrockEventKind.Leave:
                    _bus.Publish(new PlayerLeaveEvent(new BedrockPlayerView(source)));
                    break;
                case BedrockEventKind.Chat:
                    DispatchChat(source);
                    break;
            }
        }
        catch (Exception exception)
        {
            _log($"A player event handler threw: {exception}");
        }
    }

    private void DispatchChat(BedrockEvent source)
    {
        var contract = new PlayerChatEvent(new BedrockPlayerView(source), source.Message);
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            source.Cancelled = true;
            return;
        }

        if (string.Equals(contract.Message, source.Message, StringComparison.Ordinal))
        {
            return;
        }

        var bytes = Encoding.UTF8.GetByteCount(contract.Message);
        if (bytes == 0 || bytes > source.RewriteCapacity)
        {
            _log(
                $"A chat rewrite of {bytes} bytes was refused (capacity {source.RewriteCapacity}); the original message is kept."
            );
            return;
        }

        source.RewrittenMessage = contract.Message;
    }
}
