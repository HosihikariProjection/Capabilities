using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Hosihikari.Binding;
using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Async.Bedrock;

/// <summary>The async capability over a server-tick pump.</summary>
/// <remarks>
/// A single hook on the server tick drains a queue each tick; the first tick also installs the
/// server-thread synchronization context, because the tick runs on the server thread. Work is
/// capped per tick so a burst cannot stall one frame. After <see cref="Stop"/> every
/// <see cref="Post"/> throws and pending tasks fault instead of hanging.
/// </remarks>
public sealed unsafe class BedrockAsyncService : IAsyncService
{
    private const int MaxItemsPerTick = 128;

    private readonly IBedrockAsyncBridge _bridge;
    private readonly Action<string> _log;
    private readonly ConcurrentQueue<Action> _queue = new();
    private readonly ConcurrentDictionary<TaskCompletionSource, byte> _pending = new();

    private GCHandle _self;
    private ServerSynchronizationContext? _context;
    private int _contextInstalled;
    private int _running;
    private int _stopped;

    /// <summary>Creates the service over the given shim bridge.</summary>
    internal BedrockAsyncService(IBedrockAsyncBridge bridge, Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(bridge);
        ArgumentNullException.ThrowIfNull(log);
        _bridge = bridge;
        _log = log;
    }

    /// <inheritdoc/>
    public bool IsAvailable => Volatile.Read(ref _running) != 0 && Volatile.Read(ref _stopped) == 0;

    /// <inheritdoc/>
    public bool HasSynchronizationContext =>
        SynchronizationContext.Current is ServerSynchronizationContext;

    /// <inheritdoc/>
    public void Post(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (!IsAvailable)
        {
            throw new CarrierCapabilityUnavailableException("Async", "the self-hosted carrier");
        }

        _queue.Enqueue(work);
    }

    /// <inheritdoc/>
    public Task RunAsync(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[completion] = 0;
        try
        {
            Post(() =>
            {
                try
                {
                    work();
                    completion.TrySetResult();
                }
                catch (Exception exception)
                {
                    completion.TrySetException(exception);
                }
                finally
                {
                    _pending.TryRemove(completion, out _);
                }
            });
        }
        catch
        {
            _pending.TryRemove(completion, out _);
            throw;
        }

        return completion.Task;
    }

    /// <summary>Installs the tick hook; failed installs leave the service unavailable.</summary>
    internal void Start()
    {
        if (Interlocked.Exchange(ref _running, 1) == 1)
        {
            throw new InvalidOperationException("The async service is already started.");
        }

        _self = GCHandle.Alloc(this);
        var attach = (nint)(delegate* unmanaged[Cdecl]<void*, void>)&OnTick;
        var result = _bridge.AttachTick(attach, GCHandle.ToIntPtr(_self));
        if (result != 0)
        {
            Volatile.Write(ref _running, 0);
            _self.Free();
            throw new InvalidOperationException(
                $"The tick hook could not be attached: {_bridge.LastError() ?? result.ToString()}."
            );
        }
    }

    /// <summary>Removes the tick hook, faults pending tasks and clears the context.</summary>
    internal void Stop()
    {
        if (Interlocked.Exchange(ref _stopped, 1) == 1)
        {
            return;
        }

        _bridge.DetachTick();
        Volatile.Write(ref _running, 0);

        foreach (var completion in _pending.Keys)
        {
            completion.TrySetException(
                new CarrierCapabilityUnavailableException("Async", "the self-hosted carrier")
            );
        }

        _pending.Clear();

        if (_context is { } context)
        {
            context.Uninstall();
            _context = null;
        }

        if (_self.IsAllocated)
        {
            _self.Free();
        }
    }

    internal void Enqueue(Action work) => _queue.Enqueue(work);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnTick(void* user)
    {
        BedrockAsyncService service;
        try
        {
            service = (BedrockAsyncService)GCHandle.FromIntPtr((nint)user).Target!;
        }
        catch
        {
            return;
        }

        service.Tick();
    }

    private void Tick()
    {
        if (Volatile.Read(ref _stopped) != 0)
        {
            return;
        }

        try
        {
            if (Interlocked.CompareExchange(ref _contextInstalled, 1, 0) == 0)
            {
                _context = ServerSynchronizationContext.Install(
                    new BedrockServerExecutor(this),
                    exception => _log($"A server-thread continuation threw: {exception}")
                );
            }

            for (var index = 0; index < MaxItemsPerTick && _queue.TryDequeue(out var work); ++index)
            {
                try
                {
                    work();
                }
                catch (Exception exception)
                {
                    _log($"A server-thread work item threw: {exception}");
                }
            }
        }
        catch (Exception exception)
        {
            _log($"The tick pump threw: {exception}");
        }
    }

    private sealed class BedrockServerExecutor(BedrockAsyncService service) : IServerExecutor
    {
        public void Post(Action work) => service.Enqueue(work);
    }
}
