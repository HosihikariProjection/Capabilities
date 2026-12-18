using Hosihikari.Binding;
using Hosihikari.Binding.Endstone;
using Hosihikari.Carrier;
using Hosihikari.Carrier.Endstone;
using Hosihikari.Extension.Abstractions;
using Microsoft.Extensions.Logging;
using ContractBlockBreak = Hosihikari.Extension.Event.BlockBreakEvent;
using ContractBlockPlace = Hosihikari.Extension.Event.BlockPlaceEvent;
using ContractChat = Hosihikari.Extension.Event.PlayerChatEvent;
using ContractCommand = Hosihikari.Extension.Event.PlayerCommandEvent;
using ContractInteract = Hosihikari.Extension.Event.PlayerInteractEvent;
using ContractInteractAction = Hosihikari.Extension.Event.PlayerInteractAction;
using ContractJoin = Hosihikari.Extension.Event.PlayerJoinEvent;
using ContractLeave = Hosihikari.Extension.Event.PlayerLeaveEvent;
using InteropPlugin = Hosihikari.Binding.Endstone.Interop.endstone.Plugin;
using NativeEvent = Hosihikari.Binding.Endstone.Event;
using NativeInteractAction = Hosihikari.Binding.Endstone.PlayerInteractAction;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>Feeds the carrier's player and block events into the framework bus.</summary>
/// <remarks>
/// The carrier package injects the host plugin handle; without it the component starts with no
/// listeners instead of failing the boot. There is no per-subscription unregister call: stopping
/// drops the managed delegates, and the carrier removes the native handlers when it disables the
/// plugin.
/// <para>
/// Endstone rejects listener registration until the host plugin is enabled, and only logs the
/// rejection — so the listeners are registered through a <see cref="PluginEnableGate"/> and the
/// capability is marked available only afterwards. Marking it earlier would tell plugins events
/// are coming when nothing is attached.
/// </para>
/// </remarks>
public sealed class EventPublisherComponent : ICarrierComponent
{
    private readonly List<EventSubscription> _subscriptions = [];
    private IEventBus? _bus;
    private BindingScope? _scope;
    private Plugin? _plugin;
    private ILogger? _logger;
    private PluginEnableGate? _gate;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_subscriptions.Count != 0 || _gate is not null)
        {
            throw new InvalidOperationException("The event publisher is already started.");
        }

        if (
            context.CarrierServices.GetService(typeof(ICarrierHost))
            is not ICarrierHost { Plugin: not 0 } host
        )
        {
            return ValueTask.CompletedTask;
        }

        var scope = BindingScope.For(typeof(EventPublisherComponent).Assembly);
        _scope = scope;
        _plugin = Plugin.From(InteropPlugin.Borrow(host.Plugin), scope);
        _bus = context.Events;
        _logger = context.Logger;
        _gate = PluginEnableGate.RunWhenEnabled(_plugin, Register, _logger);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask StopAsync(CancellationToken token)
    {
        _gate?.Dispose();
        _gate = null;

        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
        _bus = null;
        _scope = null;
        _plugin = null;
        _logger = null;
        return ValueTask.CompletedTask;
    }

    /// <summary>Registers the native listeners; runs on the server thread after enable.</summary>
    private void Register()
    {
        var plugin = _plugin;
        var bus = _bus;
        var scope = _scope;
        if (plugin is null || bus is null || scope is null)
        {
            return;
        }

        try
        {
            _subscriptions.Add(EventBus.Register(plugin, "PlayerJoinEvent", OnJoin, scope: scope));
            _subscriptions.Add(EventBus.Register(plugin, "PlayerQuitEvent", OnQuit, scope: scope));
            _subscriptions.Add(EventBus.Register(plugin, "PlayerChatEvent", OnChat, scope: scope));
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerCommandEvent", OnCommand, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "BlockBreakEvent", OnBlockBreak, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "BlockPlaceEvent", OnBlockPlace, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerInteractEvent", OnPlayerInteract, scope: scope)
            );
            EventExtension.MarkAvailable();
        }
        catch (Exception exception)
        {
            _logger?.LogError(exception, "The event listeners could not be registered.");
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }
    }

    private void OnJoin(NativeEvent native)
    {
        if (native.AsPlayerJoin() is not { Player: { } player })
        {
            return;
        }

        _bus?.Publish(new ContractJoin(new EndstonePlayerView(player)));
    }

    private void OnQuit(NativeEvent native)
    {
        if (native.AsPlayerQuit() is not { Player: { } player })
        {
            return;
        }

        _bus?.Publish(new ContractLeave(new EndstonePlayerView(player)));
    }

    private void OnChat(NativeEvent native)
    {
        if (native.AsPlayerChat() is not { Player: { } player } chat)
        {
            return;
        }

        var contract = new ContractChat(new EndstonePlayerView(player), chat.Message);
        _bus?.Publish(contract);
        if (contract.Message != chat.Message)
        {
            chat.Message = contract.Message;
        }

        if (contract.IsCancelled)
        {
            chat.Cancel();
        }
    }

    private void OnCommand(NativeEvent native)
    {
        if (native.AsPlayerCommand() is not { Player: { } player } command)
        {
            return;
        }

        var contract = new ContractCommand(new EndstonePlayerView(player), command.Command);
        _bus?.Publish(contract);
        if (contract.Command != command.Command)
        {
            command.Command = contract.Command;
        }

        if (contract.IsCancelled)
        {
            command.Cancel();
        }
    }

    private void OnBlockBreak(NativeEvent native)
    {
        var breakEvent = native.AsBlockBreak();
        if (breakEvent is not { Player: { } player, Block: { } block })
        {
            return;
        }

        using var data = block.Data;
        var contract = new ContractBlockBreak(
            new EndstonePlayerView(player),
            block.Dimension?.getName() ?? string.Empty,
            block.X,
            block.Y,
            block.Z,
            block.Type,
            data?.BlockStates
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            breakEvent.Cancel();
        }
    }

    private void OnBlockPlace(NativeEvent native)
    {
        var placeEvent = native.AsBlockPlace();
        if (placeEvent is not { Player: { } player, BlockPlacedState: { } placed })
        {
            return;
        }

        using var data = placed.Data;
        var contract = new ContractBlockPlace(
            new EndstonePlayerView(player),
            placed.Dimension?.getName() ?? string.Empty,
            placed.X,
            placed.Y,
            placed.Z,
            placed.Type,
            data?.BlockStates
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            placeEvent.Cancel();
        }
    }

    private void OnPlayerInteract(NativeEvent native)
    {
        var interact = native.AsPlayerInteract();
        if (interact is not { Player: { } player })
        {
            return;
        }

        var action = MapAction(interact.Action);
        ContractInteract contract;
        if (interact.HasBlock && interact.Block is { } block)
        {
            using var data = block.Data;
            contract = new ContractInteract(
                new EndstonePlayerView(player),
                action,
                block.Dimension?.getName() ?? string.Empty,
                block.X,
                block.Y,
                block.Z,
                block.Type,
                data?.BlockStates
            );
        }
        else
        {
            var world = player.Interop.AsActor()?.getDimension()?.getName() ?? string.Empty;
            contract = new ContractInteract(new EndstonePlayerView(player), action, world);
        }

        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            interact.Cancel();
        }
    }

    private static ContractInteractAction MapAction(NativeInteractAction action) =>
        action switch
        {
            NativeInteractAction.LeftClickBlock => ContractInteractAction.LeftClickBlock,
            NativeInteractAction.RightClickBlock => ContractInteractAction.RightClickBlock,
            NativeInteractAction.LeftClickAir => ContractInteractAction.LeftClickAir,
            NativeInteractAction.RightClickAir => ContractInteractAction.RightClickAir,
            _ => throw new ArgumentOutOfRangeException(
                nameof(action),
                action,
                "Unknown interaction action."
            ),
        };
}

internal sealed class EndstonePlayerView(Player player) : IPlayerView
{
    public string Name => player.Name;

    public string Xuid => player.Xuid;

    public object NativeView => player;

    public void SendMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        player.SendMessage(message);
    }
}
