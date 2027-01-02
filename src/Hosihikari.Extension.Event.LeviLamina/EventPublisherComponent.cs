using System.Numerics;
using System.Runtime.InteropServices;
using Hosihikari.Binding;
using Hosihikari.Binding.Abi;
using Hosihikari.Binding.LeviLamina;
using Hosihikari.Carrier;
using Hosihikari.Carrier.LeviLamina;
using Hosihikari.Extension.Abstractions;
using Microsoft.Extensions.Logging;
using ContractBlockBreak = Hosihikari.Extension.Event.BlockBreakEvent;
using ContractBlockFace = Hosihikari.Extension.Event.BlockFace;
using ContractBlockPlace = Hosihikari.Extension.Event.BlockPlaceEvent;
using ContractBlockSnapshot = Hosihikari.Extension.Event.BlockSnapshot;
using ContractChat = Hosihikari.Extension.Event.PlayerChatEvent;
using ContractCommand = Hosihikari.Extension.Event.PlayerCommandEvent;
using ContractDamage = Hosihikari.Extension.Event.EntityDamageEvent;
using ContractDeath = Hosihikari.Extension.Event.EntityDeathEvent;
using ContractEntitySpawn = Hosihikari.Extension.Event.EntitySpawnEvent;
using ContractInteract = Hosihikari.Extension.Event.PlayerInteractEvent;
using ContractInteractAction = Hosihikari.Extension.Event.PlayerInteractAction;
using ContractJoin = Hosihikari.Extension.Event.PlayerJoinEvent;
using ContractLeave = Hosihikari.Extension.Event.PlayerLeaveEvent;
using ContractPickupItem = Hosihikari.Extension.Event.PlayerPickupItemEvent;
using ContractRespawn = Hosihikari.Extension.Event.PlayerRespawnEvent;
using ContractServerCommand = Hosihikari.Extension.Event.ServerCommandEvent;
using ContractServerLoad = Hosihikari.Extension.Event.ServerLoadEvent;
using ContractServerLoadType = Hosihikari.Extension.Event.ServerLoadType;
using InteropActor = Hosihikari.Binding.LeviLamina.Interop.Actor;
using InteropActorDamageSource = Hosihikari.Binding.LeviLamina.Interop.ActorDamageSource;
using InteropActorHurt = Hosihikari.Binding.LeviLamina.Interop.ll.@event.ActorHurtEvent;
using InteropActorType = Hosihikari.Binding.LeviLamina.Interop.ActorType;
using InteropActorUniqueID = Hosihikari.Binding.LeviLamina.Interop.ActorUniqueID;
using InteropBlockPos = Hosihikari.Binding.LeviLamina.Interop.BlockPos;
using InteropBlockSource = Hosihikari.Binding.LeviLamina.Interop.BlockSource;
using InteropBus = Hosihikari.Binding.LeviLamina.Interop.ll.@event.EventBus;
using InteropChat = Hosihikari.Binding.LeviLamina.Interop.ll.@event.PlayerChatEvent;
using InteropCommandOriginType = Hosihikari.Binding.LeviLamina.Interop.CommandOriginType;
using InteropDestroyBlock = Hosihikari.Binding.LeviLamina.Interop.ll.@event.PlayerDestroyBlockEvent;
using InteropDisconnect = Hosihikari.Binding.LeviLamina.Interop.ll.@event.PlayerDisconnectEvent;
using InteropEvent = Hosihikari.Binding.LeviLamina.Interop.ll.@event.Event;
using InteropEventIdView = Hosihikari.Binding.LeviLamina.Interop.ll.@event.EventIdView;
using InteropExecutingCommand = Hosihikari.Binding.LeviLamina.Interop.ll.@event.ExecutingCommandEvent;
using InteropInteractBlock = Hosihikari.Binding.LeviLamina.Interop.ll.@event.PlayerInteractBlockEvent;
using InteropJoin = Hosihikari.Binding.LeviLamina.Interop.ll.@event.PlayerJoinEvent;
using InteropMobDie = Hosihikari.Binding.LeviLamina.Interop.ll.@event.MobDieEvent;
using InteropNativeMod = Hosihikari.Binding.LeviLamina.Interop.ll.mod.NativeMod;
using InteropPickUpItem = Hosihikari.Binding.LeviLamina.Interop.ll.@event.PlayerPickUpItemEvent;
using InteropPlayer = Hosihikari.Binding.LeviLamina.Interop.Player;
using InteropPlayerDie = Hosihikari.Binding.LeviLamina.Interop.ll.@event.PlayerDieEvent;
using InteropPlacingBlock = Hosihikari.Binding.LeviLamina.Interop.ll.@event.PlayerPlacingBlockEvent;
using InteropPlayerRespawn = Hosihikari.Binding.LeviLamina.Interop.ll.@event.PlayerRespawnEvent;
using InteropServerLevelTick = Hosihikari.Binding.LeviLamina.Interop.ll.@event.ServerLevelTickEvent;
using InteropServerPlayer = Hosihikari.Binding.LeviLamina.Interop.ServerPlayer;
using InteropServerStarted = Hosihikari.Binding.LeviLamina.Interop.ll.@event.ServerStartedEvent;
using InteropSpawningMob = Hosihikari.Binding.LeviLamina.Interop.ll.@event.SpawningMobEvent;

namespace Hosihikari.Extension.Event.LeviLamina;

/// <summary>Feeds the loader's player, block, death and item events into the framework bus.</summary>
/// <remarks>
/// One native listener per event type; the listener is an <c>ll::event::ListenerBase</c> director
/// whose <c>call</c> forwards the raw <c>Event*</c> back here. Every listener carries the carrier
/// mod's handle — the loader locks it before accepting a registration — and the component drops
/// them all on stop. Without a handle the component starts with no listeners rather than
/// failing the boot.
/// <para>
/// The surface maps the loader's events onto the contracts as follows: join/disconnect/chat keep
/// their existing wiring; <c>ExecutingCommandEvent</c> feeds <c>PlayerCommandEvent</c> for player
/// origins and <c>ServerCommandEvent</c> for dedicated-server origins (sender <c>Server</c>, with
/// command rewrites written back and cancellation forwarded);
/// <c>ServerStartedEvent</c> feeds <c>ServerLoadEvent</c> with <c>Startup</c> (the loader has no
/// reload entry), published on the first <c>ServerLevelTickEvent</c> after it arrives: the loader
/// publishes <c>ServerStartedEvent</c> from inside its mod-enable hook before any mod's
/// <c>onEnable</c> runs, so a direct publish would reach no plugin (each plugin's subscription
/// gate opens only when its <c>OnEnable</c> returns). Ticks run on the server thread after mods
/// are enabled, which keeps the event on the server thread and reaches every subscriber;
/// <c>PlayerDestroyBlockEvent</c> feeds <c>BlockBreakEvent</c>;
/// <c>PlayerPlacingBlockEvent</c> feeds <c>BlockPlaceEvent</c>;
/// <c>PlayerInteractBlockEvent</c> feeds <c>PlayerInteractEvent</c> as
/// <c>RightClickBlock</c>; <c>MobDieEvent</c> and <c>PlayerDieEvent</c> feed
/// <c>EntityDeathEvent</c>; <c>PlayerPickUpItemEvent</c> feeds
/// <c>PlayerPickupItemEvent</c> (with the projected stack's data, custom name, lore and the
/// favored slot hint); <c>PlayerRespawnEvent</c> feeds <c>PlayerRespawnEvent</c>;
/// and <c>ActorHurtEvent</c> feeds <c>EntityDamageEvent</c> with the native damage reference
/// written back and cancellation forwarded to the loader's cancellable hook.
/// <c>PlayerDropItemEvent</c> comes from the shim's native <c>Player::$drop</c> hook when the
/// shim exports it; a missing export leaves the loader events working and logs a warning.
/// <c>SpawningMobEvent</c> feeds <c>EntitySpawnEvent</c> for the mob spawn path only and writes
/// cancellation back to the loader's cancellable event; the type comes from the shim's identifier
/// helper when it is exported, and the id stays <c>0</c> because the actor does not exist yet,
/// while the world and position come from the event's block source and spawn position.
/// <c>EntityRemoveEvent</c>, <c>EntityExplodeEvent</c> and <c>BlockExplodeEvent</c> come from the
/// shim's native entity hooks when the shim exports them; a missing export leaves the loader
/// events working and logs a warning. Removal is observation-only; the two explosions write
/// cancellation back through the hook.
/// </para>
/// <para>
/// Block snapshots on this carrier carry the block type only: the projected <c>Block</c> surface
/// exposes no block-state enumeration, so the contracts' <c>BlockStates</c> are empty and
/// <c>BlockStatesJson</c> is null. The block place snapshot's type comes from the item in the
/// placing player's hand because the cancellable placing event carries only the position and
/// face. Only right-click-on-block interactions exist on this carrier, so the air and left-click
/// actions are never published. The killer view and `KillerEntityType`/`KillerEntityId` on a
/// death event come from the damage source's attributed-then-direct entity (the player view
/// through the player registry remembered at join/disconnect, because the projected surface
/// exposes no level lookup to turn a damage source's actor id into an actor); the death message
/// is not projected on this line and stays empty.
/// </para>
/// <para>
/// <c>ChunkLoadEvent</c>, <c>ChunkUnloadEvent</c>, <c>WeatherChangeEvent</c> and
/// <c>ThunderChangeEvent</c> have no loader event on this line; the managed entity adapter
/// publishes them from entity bridge version 4 records emitted by the shim's native hooks.
/// <c>ServerLoadEvent</c> and <c>ServerCommandEvent</c> stay on the loader events above because
/// the version 4 record carries no server kinds.
/// </para>
/// </remarks>
public sealed class EventPublisherComponent : ICarrierComponent
{
    private readonly List<Listener> _listeners = [];
    private readonly Dictionary<long, nint> _playerHandles = [];
    private IEventBus? _bus;
    private EventBus? _nativeBus;
    private SharedHandle? _mod;
    private LeviLaminaDropService? _dropService;
    private LeviLaminaEntityService? _entityService;
    private LeviLaminaEntityIdentifier? _identifier;
    private ILogger? _logger;
    private int _serverLoadPending;

    /// <inheritdoc/>
    public ValueTask StartAsync(ICarrierComponentContext context, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_bus is not null)
        {
            throw new InvalidOperationException("The event publisher is already started.");
        }

        if (
            context.CarrierServices.GetService(typeof(ICarrierHost))
            is not ICarrierHost { Handle: not 0 } host
        )
        {
            return ValueTask.CompletedTask;
        }

        var native = EventBus.Instance;
        var scope = BindingScope.For(typeof(EventPublisherComponent).Assembly);
        Interlocked.Exchange(ref _serverLoadPending, 0);
        // The carrier owns the mod; the resolve adds one shared reference of our own, held for
        // as long as any listener names it.
        var mod = ResolveCarrierMod(host.Handle);
        _mod = mod;
        _bus = context.Events;
        _nativeBus = native;
        _logger = context.Logger;

        try
        {
            _identifier = new LeviLaminaEntityIdentifier(LeviLaminaEntityBridge.DefaultPath);
        }
        catch (Exception exception)
        {
            context.Logger.LogWarning(
                exception,
                "The LeviLamina entity identifier helper could not be loaded; EntitySpawnEvent carries an empty entity type."
            );
        }

        void Listen(string eventName, Action<InteropEvent> handler) =>
            _listeners.Add(Attach(eventName, scope, mod, handler));

        var (joinName, _) = InteropJoin.eventId();
        Listen(joinName, OnJoin);
        var (disconnectName, _) = InteropDisconnect.eventId();
        Listen(disconnectName, OnLeave);
        var (chatName, _) = InteropChat.eventId();
        Listen(chatName, OnChat);
        var (commandName, _) = InteropExecutingCommand.eventId();
        Listen(commandName, OnCommand);
        var (destroyName, _) = InteropDestroyBlock.eventId();
        Listen(destroyName, OnBlockBreak);
        var (placingName, _) = InteropPlacingBlock.eventId();
        Listen(placingName, OnBlockPlace);
        var (interactName, _) = InteropInteractBlock.eventId();
        Listen(interactName, OnPlayerInteract);
        var (mobDeathName, _) = InteropMobDie.eventId();
        Listen(mobDeathName, OnMobDie);
        var (playerDeathName, _) = InteropPlayerDie.eventId();
        Listen(playerDeathName, OnPlayerDie);
        var (pickupName, _) = InteropPickUpItem.eventId();
        Listen(pickupName, OnPlayerPickupItem);
        var (respawnName, _) = InteropPlayerRespawn.eventId();
        Listen(respawnName, OnPlayerRespawn);
        var (hurtName, _) = InteropActorHurt.eventId();
        Listen(hurtName, OnEntityDamage);
        var (spawningName, _) = InteropSpawningMob.eventId();
        Listen(spawningName, OnEntitySpawn);
        var (serverStartedName, _) = InteropServerStarted.eventId();
        Listen(serverStartedName, OnServerStarted);
        var (tickName, _) = InteropServerLevelTick.eventId();
        Listen(tickName, OnServerLevelTick);

        try
        {
            var dropBridge = new LeviLaminaDropBridge(
                LeviLaminaDropBridge.DefaultPath,
                message => context.Logger.LogWarning("{Message}", message)
            );
            var dropService = new LeviLaminaDropService(
                dropBridge,
                context.Events,
                message => context.Logger.LogWarning("{Message}", message)
            );
            dropService.Start();
            _dropService = dropService;
        }
        catch (Exception exception)
        {
            context.Logger.LogWarning(
                exception,
                "The LeviLamina drop bridge could not be attached; PlayerDropItemEvent is unavailable."
            );
        }

        try
        {
            var entityBridge = new LeviLaminaEntityBridge(
                LeviLaminaEntityBridge.DefaultPath,
                message => context.Logger.LogWarning("{Message}", message)
            );
            var entityService = new LeviLaminaEntityService(
                entityBridge,
                context.Events,
                message => context.Logger.LogWarning("{Message}", message)
            );
            entityService.Start();
            _entityService = entityService;
        }
        catch (Exception exception)
        {
            context.Logger.LogWarning(
                exception,
                "The LeviLamina entity bridge could not be attached; EntityRemoveEvent, EntityExplodeEvent and BlockExplodeEvent are unavailable."
            );
        }

        EventExtension.MarkAvailable();
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public ValueTask StopAsync(CancellationToken token)
    {
        _dropService?.Stop();
        _dropService = null;
        _entityService?.Stop();
        _entityService = null;
        _identifier?.Dispose();
        _identifier = null;
        foreach (var listener in _listeners)
        {
            listener.Dispose();
        }

        _listeners.Clear();
        _playerHandles.Clear();
        Interlocked.Exchange(ref _serverLoadPending, 0);
        // After every director is released: the loader only held the mod through them.
        _mod?.Dispose();
        _mod = null;
        _nativeBus = null;
        _bus = null;
        _logger = null;
        return ValueTask.CompletedTask;
    }

    /// <summary>The carrier mod, as a reference the listener base can lock.</summary>
    /// <remarks>
    /// <c>ListenerBase</c> stores a <c>weak_ptr&lt;Mod&gt;</c>. Resolving it by name would be the
    /// obvious route, but the registry cannot answer here: the mod is only added to it after the
    /// loader's load callback returns, and a carrier component starts inside that callback.
    /// </remarks>
    private static SharedHandle ResolveCarrierMod(nint hostPlugin)
    {
        // The host handle is a module handle, not a NativeMod*: `Borrow` would only reinterpret
        // it, the module lookup is what maps it to the object.
        //
        // No registry round-trip: `addMod`/`handleMap` are written in the `onLoad().transform`
        // continuation, which runs after `load` returns, and components start inside `load`.
        return InteropNativeMod.current(hostPlugin)
            ?? throw new InvalidOperationException("The carrier mod could not be resolved.");
    }

    private Listener Attach(
        string eventName,
        BindingScope scope,
        SharedHandle mod,
        Action<InteropEvent> handler
    )
    {
        var id =
            InteropEventIdView.Create(eventName)
            ?? throw new InvalidOperationException(
                $"Could not create the event id for {eventName}."
            );

        var listener = new Listener(id, mod, handler);
        listener.Attach(_nativeBus!);
        scope.Track(listener);
        return listener;
    }

    private void OnJoin(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsPlayerJoinEvent() is not { } join)
        {
            return;
        }

        if (join.AsServerPlayerEvent()?.self() is not { } player)
        {
            return;
        }

        bus.Publish(new ContractJoin(new LeviLaminaPlayerView(player)));
        RememberPlayer(player);
    }

    private void OnLeave(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsPlayerDisconnectEvent() is not { } disconnect)
        {
            return;
        }

        if (disconnect.AsServerPlayerEvent()?.self() is not { } player)
        {
            return;
        }

        bus.Publish(new ContractLeave(new LeviLaminaPlayerView(player)));
        ForgetPlayer(player);
    }

    private void OnChat(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsPlayerChatEvent() is not { } chat)
        {
            return;
        }

        DispatchChat(bus, chat);
    }

    private static void DispatchChat(IEventBus bus, InteropChat chat)
    {
        if (chat.AsServerPlayerEvent()?.self() is not { } player)
        {
            return;
        }

        var sent = chat.message();
        var contract = new ContractChat(new LeviLaminaPlayerView(player), sent);
        bus.Publish(contract);
        if (contract.Message != sent)
        {
            chat.setMessage(contract.Message);
        }

        var cancelled = contract.IsCancelled;
        if (contract.Message != sent && !cancelled)
        {
            // A rewrite cannot ride the carrier's own broadcast: its hook re-issues the
            // captured packet (`origin(identifier, packet)`), so the string the event
            // exposes is never read on the way out. Suppress that packet and send the
            // replacement instead. Only the sender is reachable — the surface projects no
            // level or network handler, so other players do not see the rewrite.
            cancelled = true;
            player.AsPlayer()?.sendMessage(contract.Message);
        }

        if (cancelled)
        {
            chat.AsCancellable_ll__event__ServerPlayerEvent_()?.cancel();
        }
    }

    private void OnCommand(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsExecutingCommandEvent() is not { } executing)
        {
            return;
        }

        var context = executing.commandContext();
        var origin = context?.mOrigin;
        if (context is null || origin is null)
        {
            return;
        }

        var originType = origin.getOriginType();
        if (originType == (byte)InteropCommandOriginType.DedicatedServer)
        {
            var sentServerCommand = context.mCommand;
            var serverContract = new ContractServerCommand("Server", sentServerCommand);
            bus.Publish(serverContract);
            if (!string.Equals(serverContract.Command, sentServerCommand, StringComparison.Ordinal))
            {
                context.mCommand = serverContract.Command;
            }

            if (serverContract.IsCancelled)
            {
                executing.AsCancellable_ll__event__ExecuteCommandEvent_()?.cancel();
            }

            return;
        }

        if (originType != (byte)InteropCommandOriginType.Player)
        {
            return;
        }

        if (origin.getEntity()?.TryAsPlayer() is not { } player)
        {
            return;
        }

        var sent = context.mCommand;
        var contract = new ContractCommand(new LeviLaminaPlayerView(player), sent);
        bus.Publish(contract);
        if (!string.Equals(contract.Command, sent, StringComparison.Ordinal))
        {
            context.mCommand = contract.Command;
        }

        if (contract.IsCancelled)
        {
            executing.AsCancellable_ll__event__ExecuteCommandEvent_()?.cancel();
        }
    }

    private void OnServerStarted(InteropEvent native)
    {
        _ = native;
        // Deferred to the next level tick: the loader enables mods after publishing this event.
        Interlocked.Exchange(ref _serverLoadPending, 1);
    }

    private void OnServerLevelTick(InteropEvent native)
    {
        _ = native;
        if (TryTakePendingServerLoad(ref _serverLoadPending))
        {
            _bus?.Publish(new ContractServerLoad(ContractServerLoadType.Startup));
        }
    }

    internal static bool TryTakePendingServerLoad(ref int pending) =>
        Interlocked.Exchange(ref pending, 0) == 1;

    private void OnBlockBreak(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsPlayerDestroyBlockEvent() is not { } destroy)
        {
            return;
        }

        var player = destroy.AsPlayerEvent()?.self();
        var pos = destroy.pos();
        if (player is null || pos is null)
        {
            return;
        }

        var actor = player.AsActor();
        var blockType =
            actor?.getDimensionBlockSource()?._getBlock(pos)?.getTypeName() ?? string.Empty;
        var item = player.getCarriedItem()?.AsItemStackBase();
        var hasItem = item is not null && !item.isNull();
        var itemType = hasItem ? item!.getTypeName() : string.Empty;
        var contract = new ContractBlockBreak(
            new LeviLaminaPlayerView(player),
            ReadWorld(actor),
            pos.x,
            pos.y,
            pos.z,
            blockType,
            null,
            hasItem,
            itemType
        );
        bus.Publish(contract);
        if (contract.IsCancelled)
        {
            destroy.AsCancellable_ll__event__PlayerLeftClickEvent_()?.cancel();
        }
    }

    private void OnBlockPlace(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsPlayerPlacingBlockEvent() is not { } placing)
        {
            return;
        }

        var player = placing.AsPlayerEvent()?.self();
        var pos = placing.AsPlayerPlaceBlockEvent()?.pos();
        if (player is null || pos is null)
        {
            return;
        }

        var item = player.getCarriedItem()?.AsItemStackBase();
        var hasItem = item is not null && !item.isNull();
        var itemType = hasItem ? item!.getTypeName() : string.Empty;
        // The carrier reports the placed block from the carried item; the held item is the same stack.
        var blockType = itemType;
        var x = pos.x;
        var y = pos.y;
        var z = pos.z;
        var source = player.AsActor()?.getDimensionBlockSource();
        var replacedBlock = ReadBlockSnapshot(source, pos, x, y, z);
        var face = ReadFace(placing.face());
        ContractBlockSnapshot? againstBlock = null;
        if (AgainstPosition(x, y, z, face) is { } against)
        {
            try
            {
                pos.x = against.X;
                pos.y = against.Y;
                pos.z = against.Z;
                againstBlock = ReadBlockSnapshot(source, pos, against.X, against.Y, against.Z);
            }
            finally
            {
                pos.x = x;
                pos.y = y;
                pos.z = z;
            }
        }

        var contract = new ContractBlockPlace(
            new LeviLaminaPlayerView(player),
            ReadWorld(player.AsActor()),
            x,
            y,
            z,
            blockType,
            null,
            hasItem,
            itemType,
            replacedBlock,
            againstBlock
        );
        bus.Publish(contract);
        if (contract.IsCancelled)
        {
            placing.AsCancellable_ll__event__PlayerPlaceBlockEvent_()?.cancel();
        }
    }

    private void OnPlayerInteract(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsPlayerInteractBlockEvent() is not { } interact)
        {
            return;
        }

        var player = interact.AsPlayerEvent()?.self();
        var pos = interact.blockPos();
        if (player is null || pos is null)
        {
            return;
        }

        var actor = player.AsActor();
        var block = interact.block() ?? actor?.getDimensionBlockSource()?._getBlock(pos);
        var clickPos = interact.clickPos();
        // The native hit is in world coordinates; the contract keeps the block-local point.
        Vector3? clickedPosition = clickPos is null
            ? null
            : new Vector3(clickPos.x - pos.x, clickPos.y - pos.y, clickPos.z - pos.z);
        var item = interact.item()?.AsItemStackBase();
        var hasItem = item is not null && !item.isNull();
        var itemType = hasItem ? item!.getTypeName() : string.Empty;
        var contract = new ContractInteract(
            new LeviLaminaPlayerView(player),
            ContractInteractAction.RightClickBlock,
            ReadWorld(actor),
            pos.x,
            pos.y,
            pos.z,
            block?.getTypeName() ?? string.Empty,
            null,
            ReadFace(interact.face()),
            clickedPosition,
            hasItem,
            itemType
        );
        bus.Publish(contract);
        if (contract.IsCancelled)
        {
            interact.AsCancellable_ll__event__PlayerRightClickEvent_()?.cancel();
        }
    }

    private void OnMobDie(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsMobDieEvent() is not { } die)
        {
            return;
        }

        var actor = die.AsMobEvent()?.self()?.AsActor();
        if (actor is null)
        {
            return;
        }

        var entityType = actor.getTypeName();
        if (string.Equals(entityType, "minecraft:player", StringComparison.Ordinal))
        {
            // A player death is published from PlayerDieEvent; skipping it here keeps a
            // Player::$die call that also reaches Mob::$die from publishing twice.
            return;
        }

        var source = die.source();
        var attribution = ReadDeathAttribution(source);
        var (world, x, y, z) = ReadPosition(actor);
        bus.Publish(
            new ContractDeath(
                entityType,
                null,
                attribution.Killer,
                LeviLaminaEventMapping.DamageTypeName(source),
                world,
                x,
                y,
                z,
                attribution.KillerEntityType,
                attribution.KillerEntityId
            )
        );
    }

    private void OnPlayerDie(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsPlayerDieEvent() is not { } die)
        {
            return;
        }

        if (die.AsPlayerEvent()?.self() is not { } player)
        {
            return;
        }

        var actor = player.AsActor();
        var source = die.source();
        var attribution = ReadDeathAttribution(source);
        var (world, x, y, z) = ReadPosition(actor);
        bus.Publish(
            new ContractDeath(
                actor?.getTypeName() ?? "minecraft:player",
                new LeviLaminaPlayerView(player),
                attribution.Killer,
                LeviLaminaEventMapping.DamageTypeName(source),
                world,
                x,
                y,
                z,
                attribution.KillerEntityType,
                attribution.KillerEntityId
            )
        );
    }

    private void OnPlayerPickupItem(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsPlayerPickUpItemEvent() is not { } pickup)
        {
            return;
        }

        if (pickup.AsPlayerEvent()?.self() is not { } player)
        {
            return;
        }

        var item = pickup.itemActor()?.item_38412bc0()?.AsItemStackBase();
        if (item is null)
        {
            return;
        }

        var itemType = item.getTypeName();
        var amount = (int)item.mCount;
        // `orgCount()` returns a reference to the event's int; the shim hands over its address.
        if (pickup.orgCount() is { } countPointer && countPointer != 0)
        {
            amount = Marshal.ReadInt32(countPointer);
        }

        var displayName = item.getCustomName();
        var meta = new ItemMetaSnapshot(
            item.getAuxValue(),
            displayName.Length == 0 ? null : displayName,
            item.getCustomLore()
        );
        // `favoredSlot()` addresses the event's int; it is a destination hint, not the final slot.
        var slot = -1;
        if (pickup.favoredSlot() is { } slotPointer && slotPointer != 0)
        {
            var favored = Marshal.ReadInt32(slotPointer);
            if (favored >= 0)
            {
                slot = favored;
            }
        }

        var (world, x, y, z) = ReadPosition(player.AsActor());
        var contract = new ContractPickupItem(
            new LeviLaminaPlayerView(player),
            world,
            x,
            y,
            z,
            itemType,
            amount,
            meta,
            slot
        );
        bus.Publish(contract);
        if (contract.IsCancelled)
        {
            pickup.AsCancellable_ll__event__PlayerEvent_()?.cancel();
        }
    }

    private void OnPlayerRespawn(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsPlayerRespawnEvent() is not { } respawn)
        {
            return;
        }

        if (respawn.AsPlayerEvent()?.self() is not { } player)
        {
            return;
        }

        bus.Publish(new ContractRespawn(new LeviLaminaPlayerView(player)));
    }

    private void OnEntitySpawn(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsSpawningMobEvent() is not { } spawning)
        {
            return;
        }

        var spawn = spawning.AsSpawnMobEvent();
        if (spawn is null)
        {
            return;
        }

        var pos = spawn.pos();
        var x = pos is null ? 0 : (int)Math.Floor(pos.x);
        var y = pos is null ? 0 : (int)Math.Floor(pos.y);
        var z = pos is null ? 0 : (int)Math.Floor(pos.z);
        var entityType = string.Empty;
        try
        {
            if (_identifier is not null && spawn.identifier() is { } identifier && identifier != 0)
            {
                entityType = _identifier.Read(identifier);
            }
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(
                exception,
                "The LeviLamina spawn entity identifier could not be read."
            );
        }

        var contract = new ContractEntitySpawn(
            entityType,
            0,
            ReadSpawnWorld(spawning),
            x,
            y,
            z
        );
        bus.Publish(contract);
        if (contract.IsCancelled)
        {
            spawning.AsCancellable_ll__event__SpawnMobEvent_()?.cancel();
        }
    }

    private static string ReadSpawnWorld(InteropSpawningMob spawning)
    {
        var source = spawning.AsWorldEvent()?.blockSource();
        if (source?._getDimensionId() is not { } dimension)
        {
            return string.Empty;
        }

        try
        {
            return LeviLaminaEventMapping.WorldName(dimension.mValue);
        }
        finally
        {
            dimension.Dispose();
        }
    }

    private unsafe void OnEntityDamage(InteropEvent native)
    {
        var bus = _bus;
        if (bus is null || native.TryAsActorHurtEvent() is not { } hurt)
        {
            return;
        }

        var actor = hurt.AsActorEvent()?.self();
        if (actor is null)
        {
            return;
        }

        var source = hurt.source();
        var attribution = ReadDeathAttribution(source);
        var entityType = actor.getTypeName();
        IPlayerView? player = null;
        if (
            string.Equals(entityType, "minecraft:player", StringComparison.Ordinal)
            && actor.TryAsPlayer() is { } actorPlayer
        )
        {
            player = new LeviLaminaPlayerView(actorPlayer);
        }

        var pointer = hurt.damage();
        var damage = 0f;
        if (pointer is { } address && address != 0)
        {
            damage = *(float*)address;
        }

        var (world, x, y, z) = ReadPosition(actor);
        var contract = new ContractDamage(
            entityType,
            player,
            attribution.Killer,
            LeviLaminaEventMapping.DamageTypeName(source),
            damage,
            world,
            x,
            y,
            z,
            attribution.KillerEntityType,
            attribution.KillerEntityId
        );
        bus.Publish(contract);
        if (pointer is { } writeAddress && writeAddress != 0 && contract.Damage != damage)
        {
            *(float*)writeAddress = contract.Damage;
        }

        if (contract.IsCancelled)
        {
            hurt.AsCancellable_ll__event__ActorEvent_()?.cancel();
        }
    }

    private void RememberPlayer(InteropServerPlayer serverPlayer)
    {
        var player = serverPlayer.AsPlayer();
        if (player is null || player.Handle == 0)
        {
            return;
        }

        if (TryGetUniqueId(player.AsActor()) is { } uniqueId)
        {
            _playerHandles[uniqueId] = player.Handle;
        }
    }

    private void ForgetPlayer(InteropServerPlayer serverPlayer)
    {
        var player = serverPlayer.AsPlayer();
        if (player is null)
        {
            return;
        }

        if (TryGetUniqueId(player.AsActor()) is { } uniqueId)
        {
            _playerHandles.Remove(uniqueId);
            return;
        }

        long? stale = null;
        foreach (var pair in _playerHandles)
        {
            if (pair.Value == player.Handle)
            {
                stale = pair.Key;
                break;
            }
        }

        if (stale is { } key)
        {
            _playerHandles.Remove(key);
        }
    }

    private static long? TryGetUniqueId(InteropActor? actor)
    {
        if (actor is null)
        {
            return null;
        }

        var uniqueId = actor.getOrCreateUniqueID();
        return uniqueId is null ? null : uniqueId.rawID;
    }

    private DeathAttribution ReadDeathAttribution(InteropActorDamageSource? source)
    {
        if (source is null)
        {
            return new DeathAttribution(null, string.Empty, 0);
        }

        // Prefer the attributed actor (a projectile's shooter) and fall back to the direct
        // damaging actor, matching the Endstone adapter's DamageSource.Actor / DamagingActor
        // preference. Both lookups allocate an ActorUniqueID copy that is released here.
        var attributedId = ReadUniqueId(source._getEntityUniqueID());
        var attributedType = source._getEntityType();
        var directId = ReadUniqueId(source._getDamagingEntityUniqueID());
        var directType = source._getDamagingEntityType();

        IPlayerView? killer = null;
        if (
            attributedId != 0
            && _playerHandles.TryGetValue(attributedId, out var attributedHandle)
            && attributedHandle != 0
        )
        {
            killer = new LeviLaminaPlayerView(InteropPlayer.Borrow(attributedHandle));
        }
        else if (
            directId != 0
            && _playerHandles.TryGetValue(directId, out var directHandle)
            && directHandle != 0
        )
        {
            killer = new LeviLaminaPlayerView(InteropPlayer.Borrow(directHandle));
        }

        // Match the Bedrock shim's presence rule: a source carries an entity when either its
        // unique id is valid or its type is not Undefined, so a type-only source still reports
        // the entity instead of falling back to the direct damaging entity.
        var attributedPresent = attributedId != 0 || attributedType != (int)InteropActorType.Undefined;
        var directPresent = directId != 0 || directType != (int)InteropActorType.Undefined;
        var (killerEntityType, killerEntityId) =
            attributedPresent
                ? (LeviLaminaEventMapping.ActorTypeName(attributedType), attributedId)
                : directPresent
                    ? (LeviLaminaEventMapping.ActorTypeName(directType), directId)
                    : (string.Empty, 0);
        return new DeathAttribution(killer, killerEntityType, killerEntityId);
    }

    private static long ReadUniqueId(InteropActorUniqueID? uniqueId)
    {
        if (uniqueId is null)
        {
            return 0;
        }

        try
        {
            return uniqueId.rawID;
        }
        finally
        {
            uniqueId.Dispose();
        }
    }

    private readonly record struct DeathAttribution(
        IPlayerView? Killer,
        string KillerEntityType,
        long KillerEntityId
    );

    internal static (string World, int X, int Y, int Z) ReadPosition(InteropActor? actor)
    {
        if (actor is null)
        {
            return (string.Empty, 0, 0, 0);
        }

        var world = ReadWorld(actor);
        var pos = actor.getPosition();
        if (pos is null)
        {
            return (world, 0, 0, 0);
        }

        return (world, (int)Math.Floor(pos.x), (int)Math.Floor(pos.y), (int)Math.Floor(pos.z));
    }

    private static string ReadWorld(InteropActor? actor)
    {
        if (actor is null)
        {
            return string.Empty;
        }

        var dimension = actor.getDimensionId();
        if (dimension is null)
        {
            return string.Empty;
        }

        try
        {
            return LeviLaminaEventMapping.WorldName(dimension.mValue);
        }
        finally
        {
            dimension.Dispose();
        }
    }

    internal static unsafe ContractBlockFace ReadFace(nint? pointer)
    {
        if (pointer is not { } address || address == 0)
        {
            return ContractBlockFace.Unknown;
        }

        // face() borrows a FacingID const& (a one-byte enum), not a wrapper object.
        return (*(sbyte*)address) switch
        {
            0 => ContractBlockFace.Down,
            1 => ContractBlockFace.Up,
            2 => ContractBlockFace.North,
            3 => ContractBlockFace.South,
            4 => ContractBlockFace.West,
            5 => ContractBlockFace.East,
            _ => ContractBlockFace.Unknown,
        };
    }

    // The placed block sits one step along the clicked face from the block it was placed against.
    internal static (int X, int Y, int Z)? AgainstPosition(int x, int y, int z, ContractBlockFace face) =>
        face switch
        {
            ContractBlockFace.Down => (x, y + 1, z),
            ContractBlockFace.Up => (x, y - 1, z),
            ContractBlockFace.North => (x, y, z + 1),
            ContractBlockFace.South => (x, y, z - 1),
            ContractBlockFace.West => (x + 1, y, z),
            ContractBlockFace.East => (x - 1, y, z),
            _ => null,
        };

    private static ContractBlockSnapshot? ReadBlockSnapshot(
        InteropBlockSource? source,
        InteropBlockPos pos,
        int x,
        int y,
        int z
    )
    {
        if (source?._getBlock(pos) is not { } block)
        {
            return null;
        }

        return new ContractBlockSnapshot(x, y, z, block.getTypeName());
    }
}
