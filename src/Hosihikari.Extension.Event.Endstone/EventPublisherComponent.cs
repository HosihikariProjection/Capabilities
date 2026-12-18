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
using ContractDeath = Hosihikari.Extension.Event.EntityDeathEvent;
using ContractDropItem = Hosihikari.Extension.Event.PlayerDropItemEvent;
using ContractInteract = Hosihikari.Extension.Event.PlayerInteractEvent;
using ContractInteractAction = Hosihikari.Extension.Event.PlayerInteractAction;
using ContractJoin = Hosihikari.Extension.Event.PlayerJoinEvent;
using ContractLeave = Hosihikari.Extension.Event.PlayerLeaveEvent;
using ContractPickupItem = Hosihikari.Extension.Event.PlayerPickupItemEvent;
using InteropPlugin = Hosihikari.Binding.Endstone.Interop.endstone.Plugin;
using NativeEvent = Hosihikari.Binding.Endstone.Event;
using NativeInteractAction = Hosihikari.Binding.Endstone.PlayerInteractAction;

namespace Hosihikari.Extension.Event.Endstone;

/// <summary>Feeds the carrier's player, block, death and item events into the framework bus.</summary>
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
/// <para>
/// On Endstone 0.11.16 the native <c>ActorDeathEvent</c> is driven by <c>ActorKilledEvent</c>,
/// which misses non-player kills; fatal <c>ActorDamageEvent</c> and dead-actor
/// <c>ActorRemoveEvent</c> are folded in as fallbacks, deduplicated per actor id.
/// </para>
/// </remarks>
public sealed class EventPublisherComponent : ICarrierComponent
{
    private const int RecentDeathCapacity = 256;

    private readonly List<EventSubscription> _subscriptions = [];
    private readonly HashSet<long> _reportedDeaths = [];
    private readonly Queue<long> _reportedDeathOrder = new();
    private readonly Dictionary<long, string> _lastDamageTypes = [];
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
        _reportedDeaths.Clear();
        _reportedDeathOrder.Clear();
        _lastDamageTypes.Clear();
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
            _subscriptions.Add(
                EventBus.Register(plugin, "ActorDeathEvent", OnActorDeath, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ActorDamageEvent", OnActorDamage, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "ActorRemoveEvent", OnActorRemove, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerDeathEvent", OnPlayerDeath, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerDropItemEvent", OnPlayerDropItem, scope: scope)
            );
            _subscriptions.Add(
                EventBus.Register(plugin, "PlayerPickupItemEvent", OnPlayerPickupItem, scope: scope)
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

    private void OnActorDeath(NativeEvent native)
    {
        if (native.AsActorDeath() is not { Actor: { } actor } death)
        {
            return;
        }

        var source = death.DamageSource;
        PublishMobDeath(actor, source, source?.Type ?? string.Empty);
    }

    private void OnActorDamage(NativeEvent native)
    {
        if (native.AsActorDamage() is not { Actor: { } mob } damage)
        {
            return;
        }

        var actor = mob.AsActor();
        if (actor is null || IsPlayer(actor))
        {
            return;
        }

        var source = damage.DamageSource;
        var damageType = source?.Type ?? string.Empty;
        var id = actor.Id;
        if (_lastDamageTypes.Count >= 1024)
        {
            _lastDamageTypes.Clear();
        }

        _lastDamageTypes[id] = damageType;
        if (mob.Health > 0)
        {
            return;
        }

        // Endstone 0.11.16 raises ActorDeathEvent from ActorKilledEvent, which misses deaths
        // that are not player kills; fatal ActorDamageEvent carries the same actor and source.
        PublishMobDeath(actor, source, damageType);
    }

    private void OnActorRemove(NativeEvent native)
    {
        if (native.AsActorRemove() is not { Actor: { } actor })
        {
            return;
        }

        var id = actor.Id;
        _lastDamageTypes.Remove(id, out var damageType);
        var mob = actor.AsMob();
        if (mob is null || mob.Health > 0 || IsPlayer(actor))
        {
            return;
        }

        PublishMobDeath(actor, null, damageType ?? string.Empty);
    }

    private void PublishMobDeath(Actor actor, DamageSource? source, string damageType)
    {
        var id = actor.Id;
        if (!_reportedDeaths.Add(id))
        {
            return;
        }

        _reportedDeathOrder.Enqueue(id);
        while (_reportedDeathOrder.Count > RecentDeathCapacity)
        {
            _reportedDeaths.Remove(_reportedDeathOrder.Dequeue());
        }

        var killer = KillerView(source);
        var (world, x, y, z) = ReadPosition(actor);
        _bus?.Publish(
            new ContractDeath(actor.Type, null, killer, damageType, world, x, y, z)
        );
    }

    private bool IsPlayer(Actor actor) =>
        actor.Type == "minecraft:player" || actor.AsPlayer(_scope) is not null;

    private void OnPlayerDeath(NativeEvent native)
    {
        if (native.AsPlayerDeath() is not { Player: { } player } death)
        {
            return;
        }

        var source = death.DamageSource;
        var actor = player.AsActor();
        var (world, x, y, z) = ReadPosition(actor);
        _bus?.Publish(
            new ContractDeath(
                actor?.Type ?? "minecraft:player",
                new EndstonePlayerView(player),
                KillerView(source),
                source?.Type ?? string.Empty,
                world,
                x,
                y,
                z
            )
        );
    }

    private void OnPlayerDropItem(NativeEvent native)
    {
        if (native.AsPlayerDropItem() is not { Player: { } player, Item: { } item } drop)
        {
            return;
        }

        var itemType = item.TypeId;
        var amount = item.Amount;
        item.Dispose();
        var (world, x, y, z) = ReadPosition(player.AsActor());
        var contract = new ContractDropItem(
            new EndstonePlayerView(player),
            world,
            x,
            y,
            z,
            itemType,
            amount
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            drop.Cancel();
        }
    }

    private void OnPlayerPickupItem(NativeEvent native)
    {
        if (native.AsPlayerPickupItem() is not { Player: { } player } pickup)
        {
            return;
        }

        using var item = pickup.Item;
        if (item is null)
        {
            return;
        }

        var itemType = item.TypeId;
        var amount = item.Amount;
        var (world, x, y, z) = ReadPosition(player.AsActor());
        var contract = new ContractPickupItem(
            new EndstonePlayerView(player),
            world,
            x,
            y,
            z,
            itemType,
            amount
        );
        _bus?.Publish(contract);
        if (contract.IsCancelled)
        {
            pickup.Cancel();
        }
    }

    private EndstonePlayerView? KillerView(DamageSource? source) =>
        (source?.Actor ?? source?.DamagingActor)?.AsPlayer(_scope) is { } killer
            ? new EndstonePlayerView(killer)
            : null;

    private static (string World, int X, int Y, int Z) ReadPosition(Actor? actor)
    {
        if (actor is null)
        {
            return (string.Empty, 0, 0, 0);
        }

        var world = actor.Dimension?.getName() ?? string.Empty;
        using var location = actor.Location;
        if (location is null)
        {
            return (world, 0, 0, 0);
        }

        return (world, location.getBlockX(), location.getBlockY(), location.getBlockZ());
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
