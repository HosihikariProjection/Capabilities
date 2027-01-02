# Capability matrix

One row per capability, one column per carrier. A cell is either the state of the adapter or
the reason it cannot exist. CI checks that every published adapter has a row entry. The gap
audit, backlog and milestones are in [capability-roadmap.md](capability-roadmap.md).

| Capability | Endstone                                                                                                                                                                                                                                    | LeviLamina                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           | Self-hosted Bedrock                                             |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------- |
| Event      | Available: publisher component over the loader `EventBus`, one native listener per event type; **needs the host handle** the bootstrap injects (HostingShim #31). Registration visibility for plugins follows the shared-layer decision below. Delivery is verified end to end by the delivery smoke — a real client joins, chats and leaves, and the view carries the login name with an empty `xuid` offline; the chat write-back is proven by a native read-back (see the 0.11.16 hook note); it also publishes `BlockBreakEvent` and `BlockPlaceEvent` from the native listeners Endstone raises in `ScriptBlockGameplayHandler` before the vanilla handler (cancellation returns `CoordinatorResult::Cancel`, so the block is not broken or placed; the snapshot carries player, dimension name, x/y/z, block type and sorted state map + JSON; break uses the pre-break `Block`, place the placed `BlockState`, and both report the held main-hand item (`HasItem`/`ItemType`), and place snapshots the replaced and against blocks (`ReplacedBlock`/`AgainstBlock`); first live trigger is Proton's smoke); it also publishes `PlayerInteractEvent` from the native `PlayerInteractEvent` (actions `LeftClickBlock`/`RightClickBlock`/`LeftClickAir`/`RightClickAir`; block clicks carry the block snapshot, the clicked face and the block-local clicked position when the carrier reports one, air clicks carry `HasBlock == false` with the player's dimension, and both shapes carry the held item (`HasItem`/`ItemType`) when reported; cancel writes back to the native event so a cancelled click does not break or use the block); it also publishes `PlayerInteractActorEvent` from the native `PlayerInteractActorEvent` raised before the vanilla entity interaction (`Player`, the clicked actor's `ActorType`/`ActorId`/`ActorRuntimeId`, its `World` and block coordinates `X`/`Y`/`Z`, the main-hand `HasItem`/`ItemType` and the actor's pre-state `IsSheared`/`IsLeashed`; cancel writes back to the native event so the interaction is skipped and schedules no after event), an observation-only `PlayerInteractActorAfterEvent` on the next tick for a non-cancelled interaction (same identity/item snapshot, post-state flags and the `PlayerInteractActorAction` classified from the before/after flags), and `PlayerSignEditEvent` from `PacketReceiveEvent` id 56 (`BlockActorData`) parsed by the shim's sign packet bridge (with `PacketSendEvent` id 303 `OpenSign` remembered for the face fallback; `Player`, dimension name, block coordinates, `SignFace`, four `Lines`); it also publishes `PlayerChatEvent` from the native `PlayerChatEvent` with the writable `Message` and `Format` plus the read-only `Recipients` list (borrowed player views; all online players when no targets are given; `Format` defaults to `<{0}> {1}`), writing changed `Message`/`Format` back through `setMessage`/`setFormat` and `Cancel()` on cancel (a format change makes Endstone 0.11.16 format and send to the recipients itself; the 0.11.16 message-rewrite comparison quirk is noted below); it also publishes `PlayerCommandEvent` from the native `PlayerCommandEvent` for player origins with `Player` and writable `Command`, writing a changed command back through `setCommand` and calling `Cancel()` so a cancelled command returns `MCRESULT_CommandsDisabled` before dispatch; it also publishes `EntityDeathEvent` from the native `ActorDeathEvent` (non-player mobs) and `PlayerDeathEvent` (players), plus fatal `ActorDamageEvent` and dead-actor `ActorRemoveEvent` fallbacks for the Endstone 0.11.16 `ActorKilledEvent` gap, with `EntityType`, nullable `Player` for the dead player, nullable `Killer` player view from `DamageSource.getActor()` (attributed shooter, falling back to `getDamagingActor()`), the attributed-then-direct killer entity (`KillerEntityType`/`KillerEntityId`), `DamageType`, world and block coordinates, and the `PlayerDeathEvent` death message (`DeathMessage`/`DeathMessageParameters`), plus the dead actor's `EntityId`, `CustomName` (name tag), `CustomNameVisible` (always-show name-tag flag) and `Equipment` (occupied CoreProtect armor-stand slots snapshotted at death, with a `minecraft:armor_stand` fallback on `ActorRemoveEvent` regardless of mob health); death events are not cancellable and carry no drops or experience; and it publishes cancellable `PlayerDropItemEvent` and `PlayerPickupItemEvent` with `Player`, world, block coordinates, `ItemType` and `Amount`, writing `Cancel()` back so a cancelled drop or pickup is refused by the native handler; and it publishes read-only `ContainerTransactionEvent` (plus the pre-execution cancellable `ContainerTransactionChangingEvent`) from the Endstone shim's container bridge (`hosihikari_endstone_container_attach`, a detour on `InventoryTransaction::executeFull` reporting each container-side stack change after a successful transaction as `Added`/`Removed` with item type and amount, and its record version 2 (120 bytes) appends the touched container-side slot at offset 112 (passed through as `Slot`, `-1` when unknown); the player view comes from matching the callback's name/xuid against the server's online players, falling back to a string-only view with a null `NativeView`; block coordinates and container type come from the player's open container manager and `Dimension.getBlockAt(x, y, z).getType()`, otherwise zero/empty; the live trigger is verified end-to-end by Proton's smoke — a real chest open and normal transaction publish `Added`/`Removed` with the container coordinates); it also publishes observation-only `EntityContainerTransactionEvent` for entity-owned containers (armor-stand equipment changes diffed across the six CoreProtect slots feet 0 through off hand 5 around `PlayerInteractActorEvent`, and item-frame placement/take/break changes via the frame block entity with zero actor ids, slot 0, amount normalized to 1 and `Facing` from the block-state `facing_direction`); it also publishes `EntityDamageEvent` from the native `ActorDamageEvent` before the death fallback (`EntityType`, nullable `Player` when the damaged actor resolves as a player, `DamageType`, writable `Damage` and `Cancel()` written back to the native event, `Attacker`/`AttackerEntityType`/`AttackerEntityId` from the attributed-then-direct damage source, world and block coordinates; a cancelled damage skips the fatal-damage death fallback), `PlayerRespawnEvent` from the native `PlayerRespawnEvent` (observation-only `Player`) and `PlayerGameModeChangeEvent` from the native `PlayerGameModeChangeEvent` (`Player`, `NewGameMode` mapped to the contract `GameMode`, cancel writes back so Endstone reverts the client with the old mode and skips the change); `PlayerKickEvent`, `PlayerLoginEvent`, `PlayerMoveEvent`, `PlayerTeleportEvent`, `PlayerItemHeldEvent` and `PlayerItemConsumeEvent` have native Endstone entry points and are now wired to their contracts (kick and login carry writable reason/kick message, move and teleport carry writable `PlayerLocation` from/to snapshots, item held carries the previous/new slots, item consume carries `ItemType`/`Amount`/`PlayerHand`; all six are cancellable and cancel writes back to the native event; live-verified by Proton's player-state smoke on Endstone 0.11.16 + BDS 1.26.65.1: 35 PASS / 2 SKIP / 0 FAIL, normal exit, with teleport rewritten-rotation compensation applied through `setRotation` and off-hand consume skipped because BDS 1.26.65.1 lacks the off-hand parity experiment); it also publishes observation-only `InventoryOpenEvent`, `InventoryCloseEvent`, `InventoryClickEvent` and `CraftItemEvent` from the Endstone shim's inventory bridge (BDS gameplay events; record version 1, 152 bytes; close remembers the last opened container, and player-inventory slot changes are `InventoryClickEvent` rather than container transactions), drop/pickup carry `ItemMetaSnapshot` (data, display name, lore) with unknown slot `-1`, and `ContainerTransactionEvent` version 3 (160 bytes) adds the paired player slot and item metadata (v2 shims stay accepted); the four inventory contracts and drop/pickup are live-verified by Proton's M1.2 smoke (chest open/close/click, inventory screen open normalized to `EntityId` 0, container v3 `playerSlot`/display name, drop/pickup slot `-1` and display name; `metaLore` stays empty because BDS 1.26.65 cannot create lore), while `CraftItemEvent` remains contract-tested and is a live gap because BDS 1.26.65 does not raise `PlayerCraftRecipeAfterEvent` on modern 2x2/3x3 `item_stack_request` crafting or legacy `crafting_event`, and Endstone 0.11.16 exposes no heal event; it also publishes cancellable EntitySpawnEvent from the native ActorSpawnEvent (non-player actors; type/id/world/block coordinates; cancel writes back), observation-only EntityRemoveEvent from ActorRemoveEvent (skips players and shares the listener with the death fallback), cancellable EntityExplodeEvent from ActorExplodeEvent (actor type/id and explosion location) and cancellable BlockExplodeEvent from BlockExplodeEvent (block snapshot type/states at the explosion position), with Idiomatic wrappers Event.AsActorSpawn/AsActorExplode/AsBlockExplode; explosion block lists are not exposed in this batch; live-verified by Proton's entity smoke (17 PASS / 0 FAIL: spawn/remove/explode/block-explode fields, cancel write-back and no player remove; a charged respawn anchor reports a `minecraft:air` block snapshot with empty states because the anchor is consumed before the event fires; the shared-BDS delivery smoke passes 74/0); it also publishes cancellable `EntityKnockbackEvent` from the native `ActorKnockbackEvent` (living mobs, nullable source actor and read-only `Vector3` knockback snapshot) and `EntityTeleportEvent` from `ActorTeleportEvent` (non-player actors, writable `From`/`To` locations written back in place with cancel; the native hook applies destination coordinates only), with Idiomatic `ActorKnockbackEvent`/`ActorTeleportEvent` wrappers and `Event.AsActorKnockback/AsActorTeleport`; live-verified by Proton's entity smoke (29 PASS / 0 FAIL: 17 prior + 6 knockback + 6 teleport; bot melee triggers zombie knockback with source/vector fields and cancel keeps the zombie at its spawn cell, `/tp` cow carries from/to fields, cancel keeps it in place, a replaced `To` lands at the exact rewritten coordinates and rotation is not applied; `/damage ... entity_attack` does not fire the knockback event); it also publishes cancellable `BlockCookEvent` from the native `BlockCookEvent` (campfires only; block snapshot plus read-only source/result item type and amount snapshots), `BlockPistonExtendEvent` and `BlockPistonRetractEvent` from the native piston events (block snapshot at the piston plus `Direction` mapped from the Endstone `BlockFace`: extend is the piston facing, retract is the opposite direction), and `LeavesDecayEvent` from the native `LeavesDecayEvent` (block snapshot); all four write cancellation back, Idiomatic adds `BlockCookEvent`/`BlockPistonExtendEvent`/`BlockPistonRetractEvent`/`LeavesDecayEvent` wrappers (borrowed `ItemStack` `Source`/`Result`, raw int `Direction`) and `Event.AsBlockCook/AsBlockPistonExtend/AsBlockPistonRetract/AsLeavesDecay`, and a temporary Endstone probe smoke on the M1.3c payload passed 22/0 (campfire source `minecraft:beef` to result `minecraft:cooked_beef`, cancel retries and keeps the cooking item; extend `direction=East` and retract `direction=West`, cancel keeps blocks in place; non-persistent leaves decay to air normally while cancel keeps the leaves; Endstone-only in this batch; the fourth M1.3 batch adds observation-only `ChunkLoadEvent`/`ChunkUnloadEvent` (dimension name and chunk coordinates from the chunk load/unload connectors), `ServerLoadEvent` (`ServerLoadType.Startup`/`Reload` mapped from `ServerLoadEvent::LoadType`), `WeatherChangeEvent`/`ThunderChangeEvent` (dimension name and target state, with cancellation written back), and `ServerCommandEvent` (console sender `Server`, raw command line including the leading slash and trailing space, writable `Command` written back and `Cancel()` returning before dispatch; console origins only in this batch), with Idiomatic wrappers `Chunk`/`ServerLoadEvent`/`ChunkLoadEvent`/`ChunkUnloadEvent`/`WeatherChangeEvent`/`ThunderChangeEvent`/`ServerCommandEvent` and `Event.AsChunkLoad/AsChunkUnload/AsWeatherChange/AsThunderChange/AsServerLoad/AsServerCommand`; a temporary Endstone probe smoke on the M1.3d payload passed 19/0: Startup `ServerLoadEvent` fired at boot, ticking-area add/remove raised chunk load for chunks 100/100 and 200/200 and chunk unload for 200/200, the first `/weather rain` and `/weather thunder` cancellations wrote back and the repeated commands raised the events again before being allowed while clear reported false transitions, and console `ServerCommandEvent` reported sender `Server` on every command with a rewritten `setblock` placing the replacement `gold_block` and a cancelled `setblock` leaving `air`; Reload was not live-triggered (unit-tested only)); the fifth M1.3 batch adds `ServerListPingEvent` (writable `Motd`/`NumPlayers`/`MaxPlayers`/`LevelName`/`MinecraftVersionNetwork`/`GameMode` written back when changed, read-only `NetworkProtocolVersion`/`ServerGuid`/`LocalPort`/`LocalPortV6`, cancel suppresses the response), observation-only `MapInitializeEvent` (`MapId`, `World`, `Scale`, `CenterX`, `CenterZ`, `Locked`, `UnlimitedTracking`, `IsVirtual`), observation-only `PluginEnableEvent`/`PluginDisableEvent` (`PluginName`) and cancellable `PacketReceiveEvent`/`PacketSendEvent` (`Player` nullable before login, `PacketId`, read-only string `Payload` without header; the existing sign bridge runs only for uncancelled packets), with Idiomatic wrappers `MapView`/`ServerListPingEvent`/`MapInitializeEvent`/`PluginEnableEvent`/`PluginDisableEvent` and `Event.AsServerListPing/AsMapInitialize/AsPluginEnable/AsPluginDisable`; a temporary Endstone probe smoke on the M1.3e payload passed 27/0: both NetherNet metadata requests of the first ping were cancelled so the client timed out and the second ping returned the rewritten fields (motd, counts, level name and game mode), `createMap` raised `MapInitializeEvent` for the created Overworld map with matching fields (plus the surrounding scale chain), helper `m13e_helper` disable/re-enable delivered both plugin events, and inbound/outbound marker chat packets were cancelled or allowed with bot-observed delivery) | Available: publisher component over the loader `EventBus`, one director per event type carrying the carrier mod. Delivery is verified end to end against a real client (join, chat, leave), including a view that carries the player's name and the carrier's xuid. A rewritten message is delivered by suppressing the original and re-sending — the loader's own hook re-issues the captured packet, so a write through `message()` never reaches the broadcast. **Only the sender receives a rewrite**: no level or network handler is projected, so other players see the line disappear rather than change. The native `PlayerChatEvent` exposes only `message()`/`setMessage()`; this carrier reports neither a format string nor a recipient list, so `Format` and `Recipients` stay empty. It also publishes `PlayerCommandEvent` (from `ExecutingCommandEvent`), `BlockBreakEvent` (`PlayerDestroyBlockEvent`), `BlockPlaceEvent` (`PlayerPlacingBlockEvent`), `PlayerInteractEvent` (`PlayerInteractBlockEvent`, `RightClickBlock` only, carrying the native face, the native hit converted to block-local coordinates and the held main-hand item; block snapshots on this carrier keep `BlockStates` empty and `BlockStatesJson` null because the projected `Block` surface has no state enumeration; the left-click/air actions are not published because `PlayerSwingEvent` is an uncancellable `AnimatePacket` swing also sent while breaking or attacking and `PlayerUseItemEvent` is a `PlayerTransactionSubject::$baseUseItem` item-use step with no air/block distinction, so neither maps unambiguously), `EntityDeathEvent` (`MobDieEvent`/`PlayerDieEvent`, with attributed-then-direct `KillerEntityType`/`KillerEntityId`, the death message left empty because the pair return is not projected, and `EntityId`/`CustomName`/`CustomNameVisible` left at their defaults) and `PlayerPickupItemEvent` (`PlayerPickUpItemEvent`, carrying item meta data/custom name/lore and the favored slot hint), plus `PlayerRespawnEvent` (`PlayerRespawnEvent`, non-cancellable) and `EntityDamageEvent` (`ActorHurtEvent`, writable native damage reference and cancel) against Interop 26.60.14-r1; it also publishes cancellable `PlayerDropItemEvent` through the native drop bridge (`hosihikari_levilamina_drop_attach`/`_detach`/`_last_error`, exported from `Hosihikari.Binding.LeviLamina.Shim`): a detour on `Player::$drop` hands the borrowed player and stack to the single owner, reads item metadata from the projected stack, reports `Slot` `-1`, and writes `Cancel()` back so the detour returns false and skips the original drop; a shim without the exports logs a warning and leaves the other events running; block snapshots carry the block type only (no state enumeration on this surface) and the held main-hand item (`HasItem`/`ItemType`; place also derives its block type from that item), place snapshots the replaced block and the against block (`ReplacedBlock`/`AgainstBlock`, type only), and game mode change, `PlayerKickEvent`, `PlayerLoginEvent`, `PlayerMoveEvent`, `PlayerTeleportEvent`, `PlayerItemHeldEvent` and `PlayerItemConsumeEvent` have no loader event on this line; it also publishes EntitySpawnEvent from loader SpawningMobEvent (mob spawn path only, type via the shim identifier helper, id 0, world/position from the event, cancel writes back) and EntityRemoveEvent/EntityExplodeEvent/BlockExplodeEvent through the native entity bridge (hosihikari_levilamina_entity_attach/_detach/_last_error, 112-byte v1 record kinds 10-13): detours on Actor::$remove (allow-only, skips players) and both Level::$explode overloads (source actor non-null -> EntityExplode, null -> BlockExplode reading the block at the position; cancel returns false), with a missing shim export degrading to the loader events; the managed adapter also decodes entity bridge v2 (192 bytes, kinds 14-15, source/knockback/from/to tail) and publishes `EntityKnockbackEvent`/`EntityTeleportEvent` with cancel and destination write-back when the shim provides it; the v2 hooks (`Mob::knockback`, non-player `Actor::teleportTo`) and the entity-bridge v3 hooks (240 bytes, kinds 16-19, cook source/result snapshots and piston direction; block states parsed from the record) landed in LeviLaminaBinding #9 (`3df86b70`) and were live-probed by generator on BDS 1.26.60.6; `BlockCookEvent`, `BlockPistonExtendEvent`, `BlockPistonRetractEvent` and `LeavesDecayEvent` are published by the managed adapter from entity-bridge v3 (the loader exposes only observation-only `BlockChangedEvent`); the fourth M1.3 batch adds `ServerLoadEvent` from loader `ServerStartedEvent` (`Startup` only; the loader has no reload entry; published on the first `ServerLevelTickEvent` after `ServerStartedEvent` because the loader raises it before enabling mods, so plugin subscription gates are open) and `ServerCommandEvent` for dedicated-server `ExecutingCommandEvent` origins (sender `Server`, writable command written back, cancellation forwarded through the cancellable event; player origins keep `PlayerCommandEvent`, command-block origins are not published), live-verified on LeviLamina 26.60.13 / BDS 1.26.60.6 (Startup fired once; a rewritten `setblock` placed `gold_block`, a cancelled one left `air`), while `ChunkLoadEvent`/`ChunkUnloadEvent`/`WeatherChangeEvent`/`ThunderChangeEvent` have no loader event on this line; the managed adapter decodes entity-bridge v4 (248 bytes, kinds 20-23, `state` at +240: chunk load/unload from `world`+`x`/`z`, weather/thunder from `world`+`state` with cancellation written back), landed in LeviLaminaBinding #10 (`a42a6b96`) and live-probed by generator on BDS 1.26.60.6, and publishes those four events; `ServerLoadEvent`/`ServerCommandEvent` stay on the loader events because the v4 record has no server kinds; the M1.3e ping/map/plugin/packet events have no loader event on this line either | Available, and verified end to end by the self-hosted Windows smoke: three hooks on `ServerNetworkHandler` installed through the shim's hook bridge feed join (`handle(SetLocalPlayerAsInitializedPacket)`), leave (`onDisconnect`) and player chat (`handle(TextPacket)`); the view carries the player's name, xuid and borrowed `Player`. Events dispatch synchronously on the server thread inside the vanilla handler. Limits carried openly: join fires after the vanilla handler, once per connection; leave fires before `onDisconnect` only for connections that joined, using the identity cached at join time, and `NativeView` is valid during the callback only; chat covers player `TextPacket(Chat)` only, not commands or server messages, and the hook exposes neither a chat format nor a recipient list, so `Format` and `Recipients` stay empty; a cancel skips the vanilla handler and its broadcast (and any later native hooks on the chain), and a rewrite swaps the message around the synchronous vanilla call, reaching all recipients including the sender (4096-byte UTF-8 cap; an oversized rewrite falls back to the original). Windows is the verified surface; Linux self-hosted still ships no managed payload. Version 2 of the event bridge (record version 2, 280 bytes) extends the same hooks with `BlockBreakEvent` (`Block::playerWillDestroy`), `BlockPlaceEvent` (`BlockSource::checkBlockPermissions` gated by `useItemOn`), `PlayerInteractEvent` (all four actions), `PlayerCommandEvent` (`MinecraftCommands::executeCommand` for player origins), `EntityDeathEvent` (`Player::die`/non-player `Mob::die`, killer from the join registry), `PlayerDropItemEvent` (`Player::drop`) and `PlayerPickupItemEvent` (`Player::take` for item actors); version 3 (record version 3, 304 bytes) appends the interaction's block face and block-local clicked position (right-click-block only), fills `item_type` for all four interaction actions (empty when the main-hand stack is null or empty) and fills the same `item_type` with the main-hand item for block break and place (empty when none); version 4 (record version 4, 392 bytes) appends the block-place replaced and against block snapshots (coordinates, type and states JSON; block break and other kinds leave them empty), reports block-place `x`/`y`/`z` (and `replaced_*`) as the placement position rather than the version 3 clicked position, and fills `face` for block place; version 5 (record version 5, 448 bytes) appends the death event's attributed-then-direct killer entity type/id and the player death message with its JSON parameter array, while `EntityId`/`CustomName`/`CustomNameVisible` stay at their defaults; version 6 (record version 6, 488 bytes) appends the drop/pickup item data value (`item_data`), the pickup favored slot hint (`item_slot`, `-1` for drop and unknown), the custom display name (`item_display_name`) and lore as a JSON string array (`item_lore`); version 2 shims stay accepted with an unknown face, no clicked position and no held item, version 3 shims stay accepted without adjacent place snapshots, version 4 shims stay accepted without the death payload, and version 5 shims stay accepted with no item metadata and slot `-1`. The v2 hooks and v3/v4/v5 payloads are compiled and contract-tested but not yet runtime smoke-verified; the M1.1 combat/player-state events (`EntityDamageEvent`, `PlayerRespawnEvent`, `PlayerGameModeChangeEvent`, and the remaining player-state events) are not projected yet because `event_bridge` version 5 defines no damage/respawn/game-mode/player-state kinds or hooks — see the Bedrock event notes below; separately, the shim's container bridge (`hosihikari_bedrock_container_attach`/`_detach`/`_last_error`) publishes the pre-execution cancellable `ContainerTransactionChangingEvent` (record version 4, 104 bytes; 80-byte change entries) and the post-success `ContainerTransactionEvent` (record version 3, 160 bytes) with cancel and quantity writeback (a shim without the exports logs a warning and leaves the other events running); event_bridge version 7 (496 bytes, entity_id at +488) adds EntitySpawnEvent (kind 10, Spawner::spawnMob, cancel returns null), observation-only EntityRemoveEvent (kind 11, Actor::remove, skips players), EntityExplodeEvent (kind 12) and BlockExplodeEvent (kind 13) from Level::explode (source actor dispatch, block snapshot read at the position, cancel returns false); kinds 0-9 keep the v6 488-byte record while kinds 10-13 report v7, and the adapter requires v7 for the new kinds and still accepts v1-v6 shims; the managed adapter also decodes event_bridge v8 (576 bytes, kinds 14-15, source/knockback/from/to tail) and publishes `EntityKnockbackEvent`/`EntityTeleportEvent` with cancel and destination write-back when the shim provides it; the v8 hooks and the event_bridge v9 hooks (624 bytes, kinds 16-19, cook source/result snapshots and piston direction; block states parsed from the record) landed in BedrockBinding #74 (`a83de129`) and were live-probed by generator on BDS 1.21.3.01 (campfire `_finishCooking`, piston tick, leaves decay; Bedrock Linux skips cook and leaves because their private RVAs are absent); `BlockCookEvent`, `BlockPistonExtendEvent`, `BlockPistonRetractEvent` and `LeavesDecayEvent` are published by the managed adapter from event_bridge v9; the fourth M1.3 batch (`ServerLoadEvent`, `ServerCommandEvent`, `ChunkLoadEvent`, `ChunkUnloadEvent`, `WeatherChangeEvent`, `ThunderChangeEvent`) is published by the managed adapter from event_bridge v10 (632 bytes, kinds 20-25, `state` at +624: the four world kinds, 24 ServerCommand from the command view with console sender `Server` and rewrite/cancel write-back, and 25 ServerLoad once after startup), landed in BedrockBinding #76 (`37d2404c`) and live-probed by generator on BDS 1.21.3.01; the M1.3e batch (`ServerListPingEvent`, `MapInitializeEvent`, `PluginEnableEvent`, `PluginDisableEvent`, `PacketReceiveEvent`, `PacketSendEvent`) has no `event_bridge` v9 kinds or hooks yet and stays Endstone-only |
| Command    | Available: the shim exposes the server's `CommandMap` through the core server, builds a `CommandExecutor` over a managed trampoline and adopts an owned `PluginCommand` as a shared `Command`; the adapter registers through those and answers a disposed name with `<name>: unregistered`. Verified end to end by the Endstone delivery smoke: registration from `OnEnable`, dispatch from the console (`Server`, null `Player`) and from a real player client, typed arguments as declared, permission refusal for a player on a non-`Any` level while the console passes, an `execute as` actor origin running from the console (logged with `Player` null and `IsActor` true; the actor reply itself is a native no-op), one reply call per line and a handler error answered as `<name>: <Type>: <message>`. Limits carried openly: Endstone has only a default/`Operator`/console permission model, so any non-`Any` level becomes one permission node `hosihikari.command.<name>` (console and operators pass, everyone else is refused); the sender itself carries `PermissionLevel`, `IsActor` (true for any entity origin, false for the console) and `HasPermission(name)` straight from the engine's permission model (console = `Host`, an operator = `Admin`; an unknown node answers the unregistered default, console and operators pass, a player is refused); flags are validated but this carrier supports none (`SupportedFlags = CommandFlag.None`), so they have no effect; a disabled owner answers the engine's disabled message instead of the tombstone; re-registering keeps the permission and usage shape of the first registration (only the handler follows the newest definition). Registration is process-lifetime and cannot be unregistered: the executor and its callback state are kept for the process, but dispose/stop clears the handler and registration copies the caller's argument list into an adapter-owned array, so the kept registration does not pin the plugin's load context. `CommandArgumentKind.Message` maps to the usage `message` type (trailing required raw rest-of-line text) while `String` remains BDS `Id`; Bedrock and LeviLamina reject `Message` with `NotSupportedException` | Available: registration and dispatch are verified end to end from both the server console and a real player client — typed arguments arrive as declared, the sender name comes off the origin, a reply reaches the console or the player's client, a handler error prints, and a non-player actor origin projects `Player` to null with `IsActor` true. The sender carries `PermissionLevel`, `IsActor` and `HasPermission(name)`; the level comes off the origin and the name check compares it with the registered definition's level, an unknown name falling back to the `Admin` default that refuses a player. Two limits carried openly: `CommandOutput::success` and `addMessage` link but never resolve at runtime (delay-load `0xC06D07E`), so their bodies are synthesized over `mMessages` and a reply carries no `CommandOutputParameter` values — the synthesis also grows the message vector field-wise, because the append's own MCAPI copy constructor does not resolve either and a second message on one output (a second selector target) otherwise kills the process; a managed exception cannot unwind out of the reverse P/Invoke into the loader's catch, so the adapter catches it at the boundary or it would kill the process. One surface fact: the BDS entity classes carry no RTTI, so `dynamic_cast` yields null on a live `Actor` — player identity resolves through `Actor::TryAsPlayer`, which goes to the exported `Player::tryGetFromEntity(EntityContext&, false)`. `CommandFlag` is semantic: all flags are supported (`SupportedFlags = CommandFlag.All`) and mapped explicitly onto the engine's `CommandFlagValue` bits; the permission level is validated too, and both take effect on the first registration of a name only. `HiddenFromPlayerOrigin` is more than a list filter: a player origin answers the engine's permission error (observed on 26.60.12), so a player-runnable command must not carry it. Registration is process-lifetime and cannot be remapped: `clear()` is a stub, so a disposed registration cannot run again — it answers `<name>: unregistered` instead of dispatching, and the `GCHandle` is deliberately kept for the process (re-registering the same name and argument shape replaces the handler); dispose/stop clears the handler and registration copies the caller's argument list into an adapter-owned array, so the kept handle does not pin the plugin's load context | Available, and verified end to end by the self-hosted Windows smoke: registration, dispatch from the console and from an `execute as` actor origin, the console mapping to the name `Server` with a null `Player`, permission levels one-to-one, one reply call per line (a multi-line reply is several calls), a handler error printed, and `<name>: unregistered` after dispose. The engine exposes no `CommandRegistry`; the shim installs a first-use inline hook on `CommandRegistry::registerCommand` and lands the registry on the server thread, registrations made before it lands queue in order and flush from the capture callback, so component startup never waits on it. No host handle and no `CarrierEnabled` involvement. The sender carries `PermissionLevel`, `IsActor` and `HasPermission(name)` from the origin level against the registered level; an unknown name answers the `Admin` default. Limits carried openly: flags are validated but this carrier supports none (`SupportedFlags = CommandFlag.None`), so they have no effect; an `execute as` actor origin runs with `Player` null and `IsActor` true; a failed flush is logged and leaves the registration a tombstone; dispose/stop clears the handler and registration copies the caller's argument list into an adapter-owned array, so the process-lifetime registration does not pin the plugin's load context |
| Async      | Written: `RunAsync`/`Post` and `SwitchToServerThread` over `Scheduler.runTask`, plus the server-thread context. **Needs the host handle**: `Scheduler.runTask` is bound to the host plugin                                                  | Available: `RunAsync`/`Post` and `SwitchToServerThread` over `ServerThreadExecutor`; the server-thread context comes from the carrier component. **Does not need a host handle**                                                                                                                                                                                                                                                                                                                                     | Available: a single hook on the server tick drains a queue, at most 128 items per tick; the first tick installs the server-thread synchronization context. The tick target is `Level::tick` (`ServerInstance::onTick` is the shared empty `ret` stub, ICF-folded with `Player::sendNetworkPacket`, so it also fires off the server thread). After stop, `Post` throws and pending `RunAsync` tasks fault; the shim and its trampolines stay loaded for the process. Verified locally by the self-hosted async-hook smoke |
| Hook       | Available: over the Endstone shim's detour bridge — the same x86-64 engine exported as fixed shim exports (`hosihikari_endstone_hook_prepare/commit/unhook/last_error`, `hosihikari_endstone_module_base`): prologue decoding with rip/branch rebasing, a 12-byte entry patch, per-target priority chains over atomic slot stubs, prepare-then-commit so a detour always finds its `Original`, restore when the chain empties, and process-lifetime allocations. Targets are raw addresses tied to the carrier build; no symbol/offset resolver is provided. Windows suspends other threads while patching; Linux writes unsuspended and accepts only executable mappings of loaded images. Endstone's own 48 internal funchook detours are not coordinated or validated — do not hook an entry it already patches. Verified on Windows by the delivery smoke (`probe-hook`: ordered High/Low detours, original forwarding, refusal of a data address, full restore; fixture-allocated target, not a game function); the Linux shim is build/export-checked only | Available: wrapped over `ll::memory::hook` / `unhook`; targets are carrier- and version-specific                                                                                                                                                                                                                                                                                                                                                                                                                     | Available: over the shim's detour bridge — prologue decoding with rip/branch rebasing, a 12-byte entry patch, and per-target chains ordered by priority. `Original` calls the next hook or the trampoline; attach is prepare-then-commit so a detour always finds its `Original`; removal rewrites slots, restores the target once the chain empties, and allocations live for the process. Thread suspension is implemented on Windows only; Linux writes unsuspended. Targets are raw addresses, tied to the carrier build |
| UI         | Available: action forms with header/label/divider elements, message forms and modal forms (the latter two over `MessageForm`, which serializes as the same `type:"modal"` wire). The submit reports the wire element ordinal, so the adapter keeps the element-to-button map and drops a landing on decoration; the carrier's per-button callbacks are not used because they miscount once elements precede a button. Message submits map `0/1` to `Button1/2`; modal submits map `0/1` to `Upper/Lower` (inverted against the contract enum). The carrier copies the form on send, so the adapter disposes its instance immediately, the chain is disposed after the send, and the handle tracks liveness only — **no update**. A form nobody answers keeps its callback state until process end. The view's `NativeView` must be an Endstone `Player`. Verified end to end by the delivery smoke (element order, a dead handle in every callback, exactly one refused update, `Button2`, `Upper`, cancel-as-close) | Available: action forms over the loader's `ll::form::SimpleForm` — message forms are a two-button simple form and modals the native `ModalForm`. Elements go in order (header/label/divider/button); the adapter keeps the element-to-button map because the wire reports the element ordinal and a click on decoration is dropped. `Show*` returns an `IFormHandle`: all three kinds support update, `TryUpdate` re-sends the same content under a new id, and the response marks the handle dead before the callback, so a handler sees `IsLive = false`. A close collapses to `onClose` (or the definition's handler) with its reason dropped; an icon is always sent as an `image.type = path`. The view's `NativeView` must be a carrier `Player`/`ServerPlayer`. Verified end to end by the delivery smoke, including an update answered on the update's own form id. A form nobody answers keeps its callback state and handle until process end — the carrier has no player-leave cleanup | Available: action forms over the projected `ModalFormRequestPacket` + `Player.sendNetworkPacket`, message forms as a two-button `type:"modal"` and modals the same shape; the response rides the binding shim's `ServerNetworkHandler::handle(ModalFormResponsePacket)` hook (package `Hosihikari.Extension.UI.Bedrock`, shipped beside the carrier payload). Elements go in order and the adapter keeps the element-to-button map, dropping a landing on decoration. `Show*` returns an `IFormHandle` marked dead and removed before the callback; a close collapses to the action call's `onClose` or the definition's handler (message/modal), message submits map `true/false` to `Button1/2`, modal submits to `Upper/Lower`. The view's `NativeView` must carry the Bedrock player from the command adapter. **No update** (`SupportsUpdate = false`), because the carrier keeps no form-side state; a form nobody answers keeps its callback state until process end. Verified locally by the self-hosted UI smoke (element order, dead handle, `Button2`, `Upper`, cancel-as-close, one `NO-PLAYER` console leg) |

**Player messages**: every adapter's `IPlayerView.SendMessage(string)` sends one plain chat line
through the player's native path. Endstone calls Idiomatic `Player.SendMessage`
(`AsCommandSender().sendMessage` with a string variant, the same call
`CommandSender.SendMessage` uses); LeviLamina calls `Player.sendMessage(string)` on the
`InteropPlayer` the view resolved; self-hosted Bedrock calls the generated
`Player.displayClientMessage(string)` on the borrowed player (the pinned 1.21.3 surface leaves
`sendMessage` as an unimplemented stub). `IPlayerView` carries a default member that
validates the argument and throws `NotSupportedException`, so existing custom views stay source-
and binary-compatible and fail loudly rather than dropping a line; the carrier views override
it. The view is valid for the callback that produced it, and sending is synchronous on the
server thread. Unit tests cover the view validation, the default-member refusal and both
Endstone view classes' invalidation path; Proton's real-client smoke exercises the Endstone
`IPlayerView.SendMessage` path directly (37/37 after migrating off `NativeView`), while a live
send from the LeviLamina and self-hosted views is not yet covered by their smokes.

**Host handle**: the Endstone components need it because the runtime binds listener registration
and scheduler submissions to the owning plugin. On LeviLamina only the event component reads it,
to resolve the carrier mod that every listener must name — the loader refuses a listener whose
mod does not lock. The bootstrap package is what loads the carrier's binding shim from the
carrier directory, so a missing shim fails the whole boot with a legible reason instead of
surfacing at a component's first binding call.

**Self-hosted command startup**: the self-hosted carrier has no host handle and no bootstrap —
the command component loads the binding shim beside itself and self-registers on the contract.
The engine constructs its `CommandRegistry` only inside the server start, so registrations made
during component start queue; the shim captures the registry at the first vanilla registration
(on the server thread) and the queue flushes there in order. A server that never gets that far
leaves the commands queue-only, and startup is not delayed or failed either way.

**Availability is late and not monotonic within a plugin's own startup**: Endstone rejects
listener registration and scheduler submissions until the host plugin is enabled, so a
component that installs on the carrier side becomes available only after that. Endstone enables
child plugins _before_ the carrier plugin, so a plugin's `OnEnable` can read
`EventExtension.IsAvailable == false` and see `true` later; read it at the point of use rather
than caching it. The same holds for `CommandExtension` — it is `false` until the carrier's own
enable (the smoke probes both flags). Subscribing does not need the flag — subscriptions made
before the publisher attaches start receiving events once it does.

**Plugin visibility**: components live on the unloadable carrier side, so what they register is
only visible to plugins if the contract assemblies are in the carrier's shared layer. That is a
packaging decision recorded in the carrier package manifest; until it lands, a written component
is not the same as a reachable capability.

**Listener lifetime on Endstone**: there is no per-subscription unregister call. Disposing a
subscription drops the managed delegate; the native handler is removed by the carrier when it
disables the owning plugin (`EndstonePluginManager::disablePlugin` → `HandlerList::unregister`),
which also runs the release pointer and frees the callback state. So a disable/reload cycle
neither leaves stale handlers nor delivers an event twice, and stopping the component early is
an optimization rather than a leak requirement.

**What has been verified, and what has not**: on LeviLamina the whole path is covered by a
delivery smoke (`HostingShim/carriers/levilamina/smoke-delivery.ps1`): a real offline client
connects, and the assertions read what the *client* sees and what the probe logged — join, chat,
leave all arrive, the view carries the player's name and the carrier's xuid, a rewrite comes back
and a cancelled line does not, and a subscription dropped before the gate opened never fires.

The command path is in the smoke's assertions now, over both origins: the server console runs it with typed arguments (the reply prints, a deliberately throwing handler prints `probe-cmd: InvalidOperationException: boom` and leaves the server running), and the bot issues `/probe-cmd` through a `command_request` packet — the handler reads the sender as the player, and the reply comes back to the client as a `command_output` carrying this run's command uuid. A third case is the negative: `execute as` two armor stands must yield `Player == null` twice, with both replies synthesized onto one output and the server still stopping cleanly. Two mechanics behind that: player identity resolves through `TryAsPlayer` → `tryGetFromEntity`, because the BDS entity classes carry no RTTI and a plain `dynamic_cast` returns null on a live `Actor`; and the summon needs the player spawned (not merely connected) or the spawn chunks are unloaded and the server refuses it, so the driver gates on the client's spawn line rather than on a fixed delay. A flagged command covers the projection: the bot runs `/probe-flagged` (non-cheat, execute-disallowed) and still gets its reply, while the console's `execute as` twin against an armor stand must not reach it — the flag really reached the native signature. A `probe-gone` command disposed right after registration answers `probe-gone: unregistered` on a console run, with its handler never firing and the server still exiting cleanly.

**Command arguments on Endstone**: `CommandArgumentKind.String` renders as the usage type `string`, which Endstone maps to BDS `Id`; the BDS lexer rejects tokens such as `r:5`, `c:1,2,3`, `page:2`, `rows:10` and bare `2` before the handler runs. `CommandArgumentKind.Message` renders as the usage type `message` (BDS `MessageRoot`), must be the last required argument, and delivers the rest of the line as one string read with `CommandContext.GetMessage(name)` for the handler to split. Bedrock and LeviLamina reject `Message` at registration with `NotSupportedException` until their shims expose a greedy-tail parameter.

Three limits worth stating rather than discovering later. A rewrite reaches only its sender, for
the reason in the table. The smoke's client connects offline, so `Xuid` is pinned to the
empty string it yields without an Xbox identity — a future non-empty value shows up as a change
rather than passing silently. And a form the player never answers keeps its callback state and
handle until process end — the carrier has no player-leave cleanup.

The UI path rides the same smoke. The bot runs `/probe-form`, checks the `modal_form_request`
carries this run's mark and the element kinds `[header, label, divider, button, button]`, and
waits for the update: the probe re-sends the form with `TryUpdate` and the bot answers only the
update's own `form_id` with element ordinal `4`. The probe must then see
`FORM-SUBMIT kind=[form] index=[1]` exactly once, on the updated id and never on the initial one,
and the handle must already be dead inside the callback. `probe-message` is answered with `'1'`
and has to surface `FORM-MESSAGE-SUBMIT button=[Button2]`; `probe-modal` is answered with
`'true'` and has to surface `FORM-MODAL-SUBMIT button=[Upper]`. A second command's form is
answered with `has_cancel_reason: closed` and has to surface as `FORM-CLOSE`, with no
`FORM-ERROR`; the client then reports `FORMS_DONE` and the server still exits 0.

The Endstone delivery smoke (`HostingShim/carriers/endstone/smoke-delivery.ps1` plus
`delivery-probe/`) drives a real client on 1.26.65.1 through join, chat write-back and cancel,
leave, and the element/message/modal/cancel form chain. Clients raise plugin input two ways on
this carrier now: console lines from the driver, and `command_request` packets from the bot —
the chat-line fallback is only the events' own input (join/chat/leave). The probe polls
`EventExtension.IsAvailable` and `CommandExtension.IsAvailable` on the scheduler and the script
gates the client on `EVENTS-READY` and `COMMANDS-READY`, not `ENABLED` — the listeners attach in
the carrier's own enable.

The command path rides the same smoke ahead of the form chain. The probe registers
`probe-cmd`/`probe-admin`/`probe-flagged`/`probe-gone` (the last disposed right away) and writes
`COMMANDS-READY` once `CommandExtension.IsAvailable` turns true; the driver waits for it before
sending any command. The console runs `probe-cmd 7 hello` (twice, with a deliberately throwing
run in between), `probe-gone`, `probe-admin console`, and `execute as` twins against an armor
stand for `probe-cmd`/`probe-flagged`; the bot sends `command_request`s for `probe-cmd 9 <mark>`
and `probe-flagged <mark>` and must see its `CMD-OK`/`FLAG-OK` line, while `probe-admin` from the
player must be refused with the engine's permission message. The actor legs are asserted on the
probe log only (logged `name=[probe_stand] player=[False]`) because an actor reply is a native
no-op; the console leg of `probe-admin` must reach the handler. The tombstone must print and its
handler must never fire, and the `boom` run must print `probe-cmd: InvalidOperationException:
boom` with no `CMD-ERROR` and the server still running. The action-form submit reports the wire
element ordinal and the adapter's map lands it on the button, and every callback must see a dead
handle; the message and modal answers are booleans (`false` = `Button2`, `true` = `Upper`)
because both run over `MessageForm`. No update exists here: exactly one `UPDATE-REFUSED` is
expected and no `server_settings_response` may reach the client.

Delivery is observed: join carries the view (`Name` equals the login name, `xuid` empty offline,
`NativeView` is `Player`), chat arrives, cancel silences the broadcast and leave arrives. One
carrier quirk is pinned: the 0.11.16 chat hook overwrites `event.message` with `e.getMessage()`
before comparing the two, so the comparison is always false and a plugin's replacement never
rides the broadcast. The probe proves its write-back with an immediate native read-back instead,
and a check pins the broadcast to the original text, so a future hook fix turns it red.

The Endstone event publisher also registers `PlayerChatEvent` through the Idiomatic
`Event.AsPlayerChat()` wrapper (`Player` / writable `Message` / writable `Format` / read-only
`Recipients` / `IsCancelled` / `Cancel`). `Format` mirrors the native format string (default
`<{0}> {1}`; `{0}` is the player name and `{1}` the message) and `Recipients` rebuilds borrowed
`Player` views from the native recipient pointers (Endstone returns all online players when the
event carries no explicit targets). A changed `Format` is written back through `setFormat()` and a
changed `Message` through `setMessage()` before cancellation is checked: Endstone 0.11.16 formats
the message with the new format and sends it to the recipients when the format changed, so a
format change does reach the broadcast even though a message-only rewrite is lost to the
comparison quirk above. `Recipients` is a native snapshot (the event has no setter) and the
carrier exposes no prefix/suffix or channel fields.

The hook path rides the same Endstone smoke. The probe waits for `HookExtension.IsAvailable`
(`HOOK-READY`) and registers `probe-hook`/`probe-hook-stats`/`probe-hook-stop`; the driver runs
them from the console after the command legs. On Windows `probe-hook` allocates a tiny executable
target in the fixture, installs High and Low detours that both forward through their own
`Original` and transform the return value, and asserts the call order, result, counts, refusal of
a data address and full restore after disposal; `probe-hook-stats` reports the counters and
`probe-hook-stop` removes anything still installed. The fixture target is deliberately not a
game function, so the smoke proves the engine in the real Endstone process without racing
Endstone's own detours; non-Windows logs `HOOK-SKIP` because Linux rejects anonymous executable
mappings as hook targets.

The Endstone event publisher also registers `BlockBreakEvent` and `BlockPlaceEvent`. Both
listeners read their snapshot inside the callback through the Idiomatic wrappers
(`Event.AsBlockBreak()` / `AsBlockPlace()`, `BlockBreakEvent.Player` / `Block`,
`BlockPlaceEvent.Player` / `BlockPlacedState`, `BlockData.BlockStates`, `Block.Type`,
coordinates and `Dimension.getName()`); the breaking block comes from `BlockEvent.getBlock()`,
placement from `getBlockPlacedState()`. Both events also report the breaking/placing player's
main-hand item through the Idiomatic `ItemType` property, which reads `getItemInMainHand()` as an
owned copy and releases it after reading the identifier; `HasItem` is true when the identifier is
non-empty. The place event also snapshots `BlockReplaced` and `BlockAgainst` as
`BlockSnapshot` values (each block's coordinates and type plus its owned `BlockData.BlockStates`,
which is copied and released after reading). The state map is copied from Endstone's
`string -> variant<bool, string, int>` into a sorted read-only dictionary (`bool`/`string`/`int`
values) and a compact JSON object, `null` when empty; the Idiomatic wrappers release the owned
`BlockData` and each native `Variant` when the snapshot is read. Endstone raises the events in
`ScriptBlockGameplayHandler` before the vanilla handler on the server thread and returns
`CoordinatorResult::Cancel` when a handler cancels. Neither native event exposes block drops or
experience, so the contracts carry no drop/experience payload on this carrier. Triggering a
client break/place is left to
the Proton smoke; the delivery smoke only proves the listeners register and the server still
runs.

The Endstone event publisher also registers `PlayerInteractEvent` through the Idiomatic
`Event.AsPlayerInteract()` wrapper (`PlayerInteractEvent.Player` / `Action` / `HasBlock` /
`Block` / `BlockFace` / `HasItem` / `ClickedPosition` / `Item` / `ItemType`, `PlayerInteractAction`
mirroring the native enum one to one). A block click builds the same snapshot as the block events
from the borrowed `Block` and its owned `BlockData`, maps the native `BlockFace` value onto the
contract's `BlockFace` (`0..5`, anything else `Unknown`) and copies `ClickedPosition` (the owned
native `Vector` is released after reading) as the block-local point on the face, which Endstone
reports only for `RightClickBlock`; `LeftClickBlock` has `ClickedPosition == null`. `HasItem`
reads the wrapper's `hasItem()` and `ItemType` reads the Idiomatic `ItemType` (the native
`getItem()` copy is adopted and released after reading the identifier), empty when it carries
none. An air click publishes `HasBlock == false`, zero coordinates, an empty block type, empty
states, `BlockFace.Unknown` and a null `ClickedPosition`, with the world taken from the player's
actor dimension; the held item is read the same way on both shapes. Cancelling the
contract calls `Cancel()` on the native event: Endstone raises this event from
`script_player_gameplay_handler` / `script_item_gameplay_handler` (right-click block/air) and
`Player` block-break/air handling (left-click block/air), so a cancelled left-click block stops
the break and a cancelled right-click block stops the use.

The Endstone event publisher also registers `PlayerInteractActorEvent` through the Idiomatic
`Event.AsPlayerInteractActor()` wrapper (`Player` / `Actor` / `IsCancelled` / `Cancel`). The
contract carries the player, the right-clicked actor's `ActorType` (canonical identifier),
`ActorId` (unique id), `ActorRuntimeId`, the actor's dimension name (`World`) and its block
coordinates (`X`/`Y`/`Z`, read from the owned `getLocation()` copy, released after reading).
Endstone raises the native event from `script_player_gameplay_handler`
(`PlayerInteractWithEntityBeforeEvent`) before the vanilla interaction; cancelling calls `Cancel()`
and returns false from the hook, so the interaction is skipped. The other carriers do not project
an interact-actor event. The Slice 15 additions read the held main-hand item through the
Idiomatic wrapper (`HasItem`/`ItemType`) and the actor's pre-state `IsSheared`/`IsLeashed` through
the shim's `hosihikari_endstone_actor_state` export; a non-cancelled interaction schedules an
observation-only `PlayerInteractActorAfterEvent` on the next tick through the server scheduler
(two posted tasks, because Endstone's heartbeat runs before `Level::tick` and requires the read to
land after the tick that applies the sheared/leashed flags),
re-reads the actor state, classifies `PlayerInteractActorAction` (`Shear`/`Leash`/`Unleash` or
`Generic`), and carries the pre-interaction item snapshot plus post-state flags. A cancelled
interaction schedules no after event; an unreadable post-state or missing actor-state export is
logged and skipped without failing the callback. Sign edits are published as
`PlayerSignEditEvent` by the shim's sign packet bridge: the publisher subscribes to
`PacketSendEvent` (id 303 `OpenSign`, `hosihikari_endstone_sign_open_packet`, remembered for the
edit-face fallback) and `PacketReceiveEvent` (id 56 `BlockActorData`,
`hosihikari_endstone_sign_edit_packet`, four NUL-terminated UTF-8 lines of the edited face and
`HosihikariSignEditInfo`), resolving the player from the receive event and the world from the
player's dimension. The Idiomatic `Signs.TryRead`/`SignText` helper reads both faces through
`hosihikari_endstone_sign_read`, and `Signs.TryWrite` replaces all four lines of both faces in one
call through `hosihikari_endstone_sign_write` (8 NUL-terminated UTF-8 lines, empty rows clear,
non-sign blocks return false); writes update the sign block entity text and notify it through the
vanilla block-actor change path. These additions are compiled and unit-tested (fake bridges and
decode/classification helpers); Proton's slice 15 live smoke passed 97/97 against the deployed
payload carrying the new shim exports, including shear/leash classification and sign read/edit,
and slice 18's live smoke passed 115/115 against the rebuilt payload including `Signs.TryWrite`
double-face rollback/restore and a preserved opposite face. The same helpers carry the sign's
decoration through `hosihikari_endstone_sign_read_decoration` and
`hosihikari_endstone_sign_write_decoration` (a 12-byte `HosihikariSignDecoration` record: front/back
24-bit RGB text colors, front/back glow flags and the waxed flag; the default read is black, no
glow, unwaxed): `SignText` exposes `Decoration` and forwarding `FrontColor`/`BackColor`/
`FrontGlowing`/`BackGlowing`/`Waxed`, the six-argument `Signs.TryWrite` still writes text only and
preserves the existing decoration, and the seven-argument overload writes text and decoration
together. Bedrock's float `mce::Color` channels are converted by clamping and rounding to
`0xRRGGBB` on read and normalized back with alpha 1 on write. Proton's slice 21 live smoke
passed 125/125 against the rebuilt payload: dye/glow-ink/honeycomb edits read their decoration
(`#B02E26`, front glow, waxed), `a:sign` rollback and restore carried text and decoration, and
the slice 18 text-only rollback regression still passed.

The Endstone event publisher also registers `PlayerCommandEvent` through the Idiomatic
`Event.AsPlayerCommand()` wrapper (`Player` / writable `Command` / `IsCancelled` / `Cancel`).
Endstone raises the native event in `MinecraftCommands::executeCommand` for player origins only:
a handler's replacement `Command` is written back with `setCommand` and becomes the line the
server dispatches, while cancelling calls `Cancel()` so the hook returns `MCRESULT_CommandsDisabled`
without running the command. `Command` is the raw line from `CommandContext.getCommand()` (the
carrier's command text including its arguments, passed through unchanged). Console commands
raise the native `ServerCommandEvent` for the dedicated server (console sender; its documented
line starts with `/`), which is not projected, and command-block origins fall through the
original route without an event. Triggering it from a real client command and verifying the
command log is left to Proton's collector smoke; the delivery smoke only proves the listener
registers and the server still runs.

The Endstone event publisher registers `ActorDeathEvent`, `ActorDamageEvent`, `ActorRemoveEvent`
and `PlayerDeathEvent` through the Idiomatic `Event.AsActorDeath()` / `Event.AsActorDamage()` /
`Event.AsActorRemove()` / `Event.AsPlayerDeath()` wrappers, and publishes mob and player deaths
as one `EntityDeathEvent` contract (`EntityType`, nullable `Player` for the dead player,
nullable `Killer` player view, `DamageType`, `World`, `X`/`Y`/`Z`). On Endstone 0.11.16 the
native `ActorDeathEvent` is driven by `ActorKilledEvent` (`script_actor_gameplay_handler`
constructs it from `ActorKilledEvent` for non-player mobs), which misses deaths that are not
player kills: fire, mob attacks and `/kill` raise no `ActorDeathEvent` at all. Upstream fixed this
by switching the handler to `ActorDiedEvent` (commit `833435cf9d46`, released in Endstone
v0.11.17 together with BDS 1.26.70), which is outside the current v0.11.16 pin. The publisher
therefore also folds in two native events that do fire on 0.11.16: a fatal `ActorDamageEvent`
(mob health at or below zero, carrying the damage source) publishes the death immediately, and
an `ActorRemoveEvent` for a mob whose health is zero publishes if no death was reported yet (an
alive actor removed with `remove()` keeps health above zero and is skipped; items have no mob
health and are skipped). Player actors are excluded from those two fallbacks and handled only by
`PlayerDeathEvent`. A bounded per-actor id set collapses the native death, fatal damage and
remove paths into one publication per mob. The entity type, dimension and block coordinates come
from the Idiomatic `Actor` wrapper (`Type`, borrowed `Dimension`, and the owned `Location`
released after reading block coordinates). `Killer` (player view) and the contract's
`KillerEntityType`/`KillerEntityId` share one attributed-then-direct resolution through
`DamageSource.getActor()` (the attributed shooter/thrower) with `getDamagingActor()` as fallback:
`Killer` maps that actor with `Actor.AsPlayer(scope)` and stays null for environmental or
non-player damage, while `KillerEntityType`/`KillerEntityId` carry the actor's `Type` and `Id`
for any entity (a player killer reports `minecraft:player`), empty and 0 when no actor is named.
Player deaths also carry the `PlayerDeathEvent` death message through the Idiomatic
`PlayerDeathEvent.DeathMessage`/`DeathMessageParameters`: the owned variant copy from
`getDeathMessage()` yields a literal string, or the `Translatable` text (translation key) plus
its parameters in order; both stay empty for mob deaths or a missing message. The contract's
`EntityId`/`CustomName`/`CustomNameVisible` come from the dead actor through the Idiomatic
`Actor` wrapper (`Id`, `Name` = `getNameTag()`, and `IsNameTagAlwaysVisible`, the "always show
name tag" flag) for both mob and player deaths; an unreadable id or name tag is logged and falls
back to `0`/empty/false. `Equipment` lists the occupied equipment slots (CoreProtect order, feet
`0` through off hand `5`) snapshotted through the shim's armor-stand equipment read for an armor
stand death; `ActorRemoveEvent` also serves as a `minecraft:armor_stand` fallback regardless of
the mob view or its health (armor stands extend `Mob` in Bedrock, and `/kill` removes one whose
health is not zero), so `/kill` and punch destruction publish a death event with that equipment
snapshot while ordinary mobs still need zero health and items or other non-mob removals stay
skipped. Bedrock clears armor-stand equipment before `ActorRemovedEvent` reaches Endstone, so
the publisher caches the last read of each stand before removal (interactions, equipment-change
diffs, damage, and a live level scan before every player or console command) and falls back to
that cache when the removal-time read is empty. Armor-stand deaths carry
no native damage source, so `DamageType` stays empty and `Killer` null unless a fatal damage event
was seen. Neither native
death event is cancellable and neither exposes drops or experience (the native headers carry
TODOs for them), so the contract has no such payload. The fallback can be removed once
the carrier moves to Endstone >= 0.11.17; until then it carries the non-player triggers.

The Endstone event publisher also registers `PlayerDropItemEvent` and `PlayerPickupItemEvent`
through the Idiomatic `Event.AsPlayerDropItem()` / `Event.AsPlayerPickupItem()` wrappers.
Contracts carry `Player`, the player's world and block coordinates, `ItemType` from
`ItemStack.TypeId` (which reads the item type identifier and releases the owned `Identifier`),
`Amount`, `Meta` and `Slot`. The drop wrapper exposes the event's borrowed `ItemStack`; the pickup
wrapper exposes an owned `OwnedItemStack` snapshot because `Item.getItemStack()` returns a copy,
which the handler disposes after reading. `Meta` is an immutable `ItemMetaSnapshot`: `Data` comes
from `ItemStack.Data`, and `DisplayName`/`Lore` come from the stack's owned `ItemMeta` clone when
set (the clone is disposed after reading). `Slot` is `-1` (unknown) on Endstone because the native
drop and pickup events expose no source slot. Both contracts are cancellable and write `Cancel()`
back to the native event: `Player::drop` raises the drop event only for an alive initialized player
and returns false when cancelled, while `Player::take` raises the pickup event for item actors and
returns false when cancelled. Live-verified by Proton's M1.2 smoke on Endstone 0.11.16 + BDS
1.26.65.1: a server-side NBT apple (renamed through an anvil to `Smoke Gem`), dropped with an
`item_stack_request` `drop` action in survival and picked back up, publishes both events with
`Slot == -1`, `Meta.Data == 0`, `Meta.DisplayName == "Smoke Gem"` and empty `Meta.Lore` (BDS
1.26.65 has no command/anvil path to create lore; the lore reader stays unit-tested).

The Endstone event publisher feeds `ActorDamageEvent` into both `EntityDamageEvent` and the
existing fatal-damage death fallback. `EntityDamageEvent` carries the damaged actor's
`EntityType`, a nullable `Player` view when `Actor.AsPlayer(scope)` resolves one (mobs leave it
null), the snake_case `DamageType`, world and block coordinates, and the attributed-then-direct
`Attacker`/`AttackerEntityType`/`AttackerEntityId` through the same `DamageSource.getActor()` /
`getDamagingActor()` choice as death attribution. A changed `Damage` is written back through
`ActorDamageEvent.Damage`, and `Cancel()` writes back through the native event; a cancelled
damage event skips the fatal-damage death fallback. The native `ActorDamageEvent` carries its
`Mob` actor, and the publisher still skips the death fallback for player actors.
`PlayerRespawnEvent` publishes the native `PlayerRespawnEvent` as an observation-only contract
(the player view is the event's `Player`; no location is exposed). `PlayerGameModeChangeEvent`
publishes the native `PlayerGameModeChangeEvent` with `NewGameMode` mapped from the Endstone
`GameMode` enum; cancelling calls `Cancel()`, so Endstone sends the old-mode update packet back to
the client and skips the native change. The remaining player-state events publish from their
native Endstone events: `PlayerKickEvent` (`Player`, writable `Reason`; a changed reason is
written back before the disconnect, and cancelling skips the native disconnect),
`PlayerLoginEvent` (`Player`, writable `KickMessage`; cancelling makes Endstone mark the login
cancelled and disconnect with the message), `PlayerMoveEvent` and `PlayerTeleportEvent`
(`Player`, writable `From`/`To` `PlayerLocation` snapshots with world name, x/y/z/yaw/pitch;
replacements write the position and rotation back into the event's native location, so a changed
move or teleport destination is applied; the two events register as separate Endstone event
names), `PlayerItemHeldEvent` (`Player`, read-only `PreviousSlot`/`NewSlot`; cancelling asks
Endstone to restore the previous slot), and `PlayerItemConsumeEvent` (`Player`, read-only
`ItemType`/`Amount` snapshot and `PlayerHand` `MainHand`/`OffHand`; cancelling skips the effect
and keeps the item). The world name of a replacement location is informational because Endstone
keeps the player's current dimension; the consumed item stack is read-only in the contract.
Endstone 0.11.16 exposes no heal event. These six contracts are live-verified by Proton's
player-state smoke on Endstone 0.11.16 + BDS 1.26.65.1 (formal payload, 35 PASS / 2 SKIP /
0 FAIL, no probe/snapshot exceptions, clean server exit): Login cancel + rewritten
`KickMessage` rejects the login; Kick cancel keeps the connection and a rewritten `Reason`
reaches the client; Move carries correct `From`/`To` coordinates and yaw/pitch, a cancelled
move stays in place, a rewritten destination position and rotation apply
(`yaw=111.75 pitch=-33.5`), and a 120-packet burst (305 MOVE events) runs without error.
Teleport applies rewritten XYZ through the native hook; because that Endstone 0.11.16 hook
passes only XYZ to `Player::teleportTo` (and `/tp` pre-applies rotation before the event), the
adapter applies a changed destination rotation through the player's `setRotation` before the
native teleport proceeds (verified `yaw=142.25 pitch=-18.5`). Cancelling a teleport keeps the
destination position but leaves the command's pre-applied rotation, and the event's `From`
already carries that rotation (Endstone behavior). ItemHeld fires for the `mob_equipment`
packet (id 31) rather than `player_hotbar`, with an accepted slot landing on the native held
slot on a following `PlayerAuthInput` tick, and cancel restores the previous slot. Consume
main-hand normal and cancel cases pass (a cancelled item remains and its effect does not
apply); off-hand consumption is skipped on BDS 1.26.65.1 because off-hand item use requires
the 26.70+ off-hand parity experiment (`PlayerHand.OffHand` is implemented but not
live-observable on that BDS), and a late client `item_release` after completion can make
Endstone raise a second consume event with `minecraft:air`, amount `0`, on the main hand. The
earlier EntityDamageEvent, PlayerRespawnEvent and PlayerGameModeChangeEvent contracts remain
compiled and unit-tested (their live triggers are not part of this smoke); the delivery smoke
only proves the base listeners register and the server still runs.

The LeviLamina event publisher additionally registers `PlayerCommandEvent` (`ExecutingCommandEvent`),
`BlockBreakEvent` (`PlayerDestroyBlockEvent`), `BlockPlaceEvent` (`PlayerPlacingBlockEvent`),
`PlayerInteractEvent` (`PlayerInteractBlockEvent`), `EntityDeathEvent` (`MobDieEvent` and
`PlayerDieEvent`) and `PlayerPickupItemEvent` (`PlayerPickUpItemEvent`) against the Interop
26.60.14-r1 projections, each with its own native listener carrying the carrier mod. The world
string maps `DimensionType.mValue` (`0`/`1`/`2` -> `Overworld`/`Nether`/`TheEnd`, matching the
Endstone carrier's raw dimension names; an unknown id keeps its numeric string) and the damage
type maps `ActorDamageCause` to the same snake_case identifiers Endstone reports (an unknown
cause is empty). A command event publishes only for `CommandOriginType::Player` origins (the
native `ExecutingCommandEvent` fires for every origin, including console and command blocks, but
other origins are skipped and no console/command-block contract is projected), writes a changed
`Command` (the raw `CommandContext.mCommand` line including arguments) back through
`CommandContext.mCommand`, and cancels through
`Cancellable<ExecuteCommandEvent>` (the hook then returns `MCRESULT_CommandsDisabled`). Block
break reads the pre-break block type from the player's dimension block source at the event
position; block place publishes from the cancellable `PlayerPlacingBlockEvent` (cancelling
returns false from `BlockSource::checkBlockPermissions`) and takes its block type from the
carried item because that event exposes only position and face. Both block events report the
main-hand item through `HasItem`/`ItemType`: the carried stack comes from
`player.getCarriedItem()`, `HasItem` is false when it is null or `isNull()` and `ItemType` is
`getTypeName()` otherwise. Place also snapshots the pre-placement block at the placed position as
`ReplacedBlock` and the block one step along the clicked face as `AgainstBlock` (the contract face
maps to that neighbor position with the placed block as origin; the event's borrowed `BlockPos` is
restored after the lookup), reading only the block type because the surface has no state
enumeration. Neither loader event exposes block drops or experience, so no drop/experience payload
is reported on this line. Interaction publishes
`RightClickBlock` from `PlayerInteractBlockEvent` (the only click event hooked on this line),
maps the native `face()` one-byte `FacingID` onto the contract's `BlockFace` (`-1` or an unknown
value becomes `Unknown`) and converts the borrowed `clickPos()` world-space hit into the
contract's block-local `ClickedPosition` by subtracting the block coordinates; the held item
comes from the borrowed `item()`, with `HasItem` false when it is null or `isNull()` and
`ItemType` from `getTypeName()` otherwise.
Death events publish from `MobDieEvent` (skipping `minecraft:player`, which `PlayerDieEvent`
covers) and `PlayerDieEvent`; `Killer` (player view) is resolved by remembering each online
player's unique id and handle at join/disconnect and matching the damage source's attributed
actor id first and direct damaging actor id second (the surface has no level lookup for an actor
id). `KillerEntityType`/`KillerEntityId` use the same attributed-then-direct damage-source entity
(`_getEntityUniqueID()` / `_getEntityType()` with the damaging pair as fallback; the `ActorType`
value maps through a canonical-identifier table, with category and unknown values empty), so a
non-player killer reports its type and unique id even though `Killer` stays null.
`DeathMessage`/`DeathMessageParameters` stay empty on this line because
`ActorDamageSource.getDeathMessage` is projected as an Obsolete pair-return stub; neither death
event is cancellable and neither exposes drops or experience. Block
coordinates come from `Actor.getPosition()` floored, and the dimension from
`Actor.getDimensionId()`. Pickup cancels through `Cancellable<PlayerEvent>`, takes `ItemType` from
the item actor's `ItemStack` and `Amount` from the event's `orgCount` reference. The projected
stack also supplies `Meta` (`getAuxValue()` as `Data`, `getCustomName()` as `DisplayName` when
non-empty, and `getCustomLore()` as `Lore`), and `Slot` is read through the event's `favoredSlot()`
int reference: it is a destination slot hint rather than the final slot, and a null reference or
negative value normalizes to `-1`. The drop event publishes through a separate hand-written native
bridge in the same shim (`hosihikari_levilamina_drop_attach`/`_detach`/`_last_error`; record
version 1, 32 bytes): an inline detour on `Player::$drop` forwards the borrowed player and stack
pointers and a cancel flag to the single owner; the adapter maps the record with the same
projected-stack `Meta` reader, reports `Slot` `-1` (a drop has no destination slot), and writes
`Cancel()` back into the flag; a non-zero flag makes the detour return false and skip the original
drop. Detach closes the admission gate, restores the prologue and drains in-flight callbacks; a
shim without the exports logs one warning and leaves the other LeviLamina events running. Limits
carried openly: the projected `Block` surface has no block-state enumeration, so `BlockStates` is empty
and `BlockStatesJson` null on every block snapshot (place also reads the held item's type); only
`RightClickBlock` interactions are raised (no left-click or air actions); the other new events
are compiled and mapping-tested but their live triggers are not yet smoke-verified on this line.
The drop bridge probe on LL 26.60.14 / BDS 1.26.60.6 verifies attach ownership, detach draining,
the 32-byte version 1 record, cancel skipping the original (`forward` delta 0) and default
forwarding once (delta 1); a real client `player_action`/`item_stack_request` drop did not reach
`Player::$drop` in that probe, and projections missing from the PreLoader runtime data
(`getCustomName`, `getNameTag`, ...) throw inside the callback, so the adapter falls back field by
field to metadata defaults (`mCount`, `getAuxValue`, `getTypeName` and `getRealName` work).

LeviLamina also publishes `PlayerRespawnEvent` and `EntityDamageEvent` from the loader's
`PlayerRespawnEvent` and `ActorHurtEvent` events. The respawn event is non-cancellable and maps
the loader's player event to `PlayerRespawnEvent`; the loader hook publishes only when the
player's health is at or below zero (normal joins or dimension returns with positive health are
not reported). `ActorHurtEvent` carries the damaged actor's `EntityType`, a nullable `Player`
view when the actor resolves through `Actor.TryAsPlayer()`, the snake_case `DamageType` via
`ActorDamageCause`, world and block coordinates, and the same attributed-then-direct
`Attacker`/`AttackerEntityType`/`AttackerEntityId` helper used by death events. The native
`ActorHurtEvent.damage()` is a `float&` projected as a raw pointer: the publisher reads the
float through it, writes a changed `Damage` back to the same address, and cancels through
`Cancellable<ActorEvent>` (the loader returns `BypassListeners`/`Cancel`). No LL loader event
exists on this line for game mode change, kick, login, move, teleport, item held or item consume
(and `PlayerUseItemEvent` is a use-start event, not item-consume completion); there is no heal
event either. These two contracts are compiled and mapping-tested but their live triggers are
not yet smoke-verified on this line.

The self-hosted Bedrock event publisher's shim (`event_bridge` version 6, a 488-byte
`HosihikariEvent` keeping the 96-byte version 1 prefix, the 280-byte version 2 record, the
304-byte version 3 record, the 392-byte version 4 record and the 448-byte version 5 record) feeds
the remaining events through `BedrockEventBridge`/`BedrockEventService`: `BlockBreakEvent` (block
type and states read from the block's serialization NBT; the held main-hand item comes from
`Player::getCarriedItem` through `item_type`; cancel returns null from the hook), `BlockPlaceEvent` (block type
prefers the placed block from the held item, otherwise the item type; states `{}`; the held
placement stack from `checkBlockPermissions` fills `item_type`; the version 4 tail also carries
the replaced block and the against block with coordinates, type and states JSON: `x`/`y`/`z` and
`replaced_*` use the placement position (the clicked position shifted one step along `face`, or
the clicked position itself when the clicked block is replaceable), `against_*` uses the clicked
block position, and `face` is filled for block place; a version 3 shim reported the clicked
position in `x`/`y`/`z`; cancel returns false from `checkBlockPermissions`; neither block event reports drops
or experience), `PlayerInteractEvent` (all four actions:
`useItemOn`/`startDestroyBlock` for block clicks, `baseUseItem`/missed-swing for air clicks;
block clicks carry the block snapshot, the clicked face and, for right-click-block, the
block-local clicked position, while air clicks `HasBlock == false`, zero coordinates, empty
type, empty states, an unknown face and no clicked position, and all four actions carry the held
item reported by `item_type` (empty view when the main-hand stack is null or empty); a campfire
right-click with raw beef is live-verified on 1.21.3.01 to publish `RightClickBlock` with
`minecraft:campfire` and `minecraft:beef` once the `useItemOn` hooks model the hidden
`InteractionResult` sret slot (BedrockBinding #75 `0ac9ff01a346ea34c9b65b9eaabddba13ee83c25`)), `PlayerCommandEvent` (player
origins only, the raw `CommandContext.mCommand` line including arguments; other origins such as
console or command blocks are forwarded without an event; a rewritten `Command` goes through the shim's rewrite buffer into
`CommandContext.mCommand`, a cancel skips execution with
`MCRESULT_CommandsDisabled`), `EntityDeathEvent` (`Player::die` and non-player `Mob::die`; killer
player view resolved by the shim matching the damage source's attributed unique id first and
direct damaging id second against players joined through the bridge; the version 5 tail adds the
attributed-then-direct killer entity type/id and, for player deaths, the death message from
`ActorDamageSource.getDeathMessage(name, player)` with a JSON string array of its parameters;
`DamageType` snake_case; block coordinates floored; only allow; neither death hook is cancellable
and no drops or experience are reported), `PlayerDropItemEvent` (`Player::drop`) and
`PlayerPickupItemEvent` (`Player::take` for item actors); the version 6 tail adds their item
metadata and slot hint (`item_data` from the stack's aux value, `item_slot` from the pickup
`favoredSlot` hint with `-1` for drop or unknown, `item_display_name` from `getCustomName` when
set, and `item_lore` as a UTF-8 JSON string array parsed into `ItemMetaSnapshot.Lore`; malformed
lore JSON logs and leaves the lore empty). Block states arrive as a JSON object
whose bool/string/int
values are parsed into the sorted state map + JSON; malformed JSON logs and leaves the states
empty. Cancellable contracts write `Cancel` back to the shim; chat and command replacements use
the 4096-byte rewrite buffer and fall back to the original text when oversized or empty. Limits
carried openly: the right-click-block `player_interact` hook and `item_type` population are
live-verified on 1.21.3.01 (campfire click after the hidden `InteractionResult` sret slot was
modeled in the `useItemOn` detours, BedrockBinding #75 `0ac9ff01a346ea34c9b65b9eaabddba13ee83c25`); the other version 2
hooks (left-click/air interactions, block break/place, command, death, drop, pickup) and the
version 3/v4/v5 payloads (including the block break/place `item_type` population, the version 4
place snapshots and the version 5 death payload) are contract-tested and layout-tested but not yet
runtime smoke-verified (the shipped smoke covers join/leave/chat); the version 3 tail fields are
read only when a shim reports version 3 and a record of at least 304 bytes, so a version 2 shim
keeps working with an unknown face, no clicked position and no held item, and a version 3 shim
from before the block hook `item_type` fill reports no held item on block break/place; the
version 4 snapshot fields are read only when a shim reports version 4 and a record of at least
392 bytes, so a version 3 shim keeps working with no `ReplacedBlock`/`AgainstBlock` and reports
the clicked block position for block place; the version 5 death fields are read only when a shim
reports version 5 and a record of at least 448 bytes, so a version 4 shim keeps working with no
`KillerEntityType`/`KillerEntityId` and no death message; malformed death-message parameter JSON
logs and leaves the parameters empty; the version 6 drop/pickup fields are read only when a shim
reports version 6 and a record of at least 488 bytes, so a version 5 shim keeps working with an
empty `Meta` and slot `-1`; a
killer player view is only resolved when the killer joined through the same bridge; Windows
remains the
verified self-hosted surface and Linux still ships no managed payload. `event_bridge` version 6
has no damage, respawn, game-mode-change or remaining player-state hooks/kinds, so the M1.1
combat/player-state contracts are not published on this carrier yet; a later bridge version can
add them without changing the contracts.

The M1.3 entity/block event batch adds `EntitySpawnEvent`, `EntityRemoveEvent`,
`EntityExplodeEvent` and `BlockExplodeEvent`. Endstone wires the native `ActorSpawnEvent`,
`ActorRemoveEvent`, `ActorExplodeEvent` and `BlockExplodeEvent` with cancel write-back on spawn
and both explosions; removal is observation-only, skips players and shares the `ActorRemoveEvent`
listener with the death fallback. Endstone's entity explosion position comes from the event
location (falling back to the actor position) and block explosion carries the block snapshot at
the explosion position; affected block lists are not in the contract yet. LeviLamina publishes
spawn from `SpawningMobEvent` (mob spawn path only; `/summon` bypasses it) and remove/explode/
block-explode from the shim's 112-byte entity bridge record, detouring `Actor::$remove` and both
`Level::$explode` overloads with cancel returning false and a depth guard for nested entry
points. Self-hosted Bedrock publishes the four kinds through `event_bridge` v7 (496 bytes;
`entity_id` at +488; older kinds keep v6/488 bytes), hooking `Spawner::spawnMob` (cancel returns
null), `Actor::remove` (allow-only, skips players) and `Level::explode` (source actor dispatch;
cancel returns false). Native probes on LL 26.60.14 / BDS 1.26.60.6 and BDS 1.21.3.01 verify the
record layouts, hooks, cancel suppression and field population; Bedrock `/summon` does not call
`Spawner::spawnMob` and null-source block explodes were probe-injected because no console-only
vanilla trigger was found. The managed adapters are unit-tested with fake bridges; Endstone's four events are live-verified on
the M1.3 payload by Proton's entity smoke (17 PASS / 0 FAIL: `/summon` zombie/armor_stand/TNT spawn
fields and cancel, `/kill` remove fields without publishing a player remove, normal and cancelled
TNT explode with cancel write-back preserving the target block, and normal and cancelled charged
respawn-anchor block explode with cancel write-back preserving the target dirt; the respawn anchor's
block snapshot is `minecraft:air` with empty states because the anchor is consumed before
`BlockExplodeEvent` fires, and the smoke pins that observed value). The shared BDS delivery smoke
also passes 74/0. The second M1.3 batch adds `EntityKnockbackEvent` (mob, nullable source entity,
read-only `Vector3` knockback snapshot, cancel suppresses/zeroes the knockback) and
`EntityTeleportEvent` (non-player actor, writable `From`/`To`, cancel keeps the position, a
replaced destination writes the destination xyz back; rotation and world-name write-back are not
guaranteed). Endstone wires native `ActorKnockbackEvent` and `ActorTeleportEvent` with cancel and
location write-back, and Idiomatic adds `ActorKnockbackEvent`/`ActorTeleportEvent` plus
`Event.AsActorKnockback/AsActorTeleport`. The LeviLamina managed adapter extends the existing
entity bridge to v2 (192 bytes, kinds 14-15; source id/type at +112/+120, knockback at
+136..144, from at +148..164, to at +168..184; old kinds 10-13 keep v1/112 bytes) and the
self-hosted Bedrock managed adapter extends `event_bridge` to v8 (576 bytes, kinds 14-15; the same
tail fields at +496..568 after the 496-byte v7 record; old kinds keep v6/488 and v7/496 bytes).
Both adapters accept the old records, require the new record version for the new kinds, write the
cancel decision back and copy a replaced teleport destination into `to_*`; the native LL v2/v3
and Bedrock v8/v9 hooks and probes landed in LeviLaminaBinding #9 (`3df86b70`) and BedrockBinding
#74 (`a83de129`) and were live-probed by generator (LL on 26.60.14 / BDS 1.26.60.6; Bedrock on
BDS 1.21.3.01, with cook and leaves skipped on Linux because their private RVAs are absent).
Endstone's two new events are
live-verified on the M1.3b payload by Proton's entity smoke (29 PASS / 0 FAIL: 17 prior
regression checks plus 6 knockback and 6 teleport checks; `/damage ... entity_attack` does not
fire `ActorKnockbackEvent`, while bot melee does with source/vector fields and cancel keeps the
zombie at its spawn cell; `/tp` cow carries full from/to fields, cancel keeps it in place, and a
replaced `To` lands at the exact rewritten xyz while rotation stays the cow's own). The shared
BDS delivery smoke also passes 74/0. The third M1.3 batch adds `BlockCookEvent`
(campfires only; block snapshot plus read-only source/result `SourceItemType`/`SourceAmount`/
`ResultItemType`/`ResultAmount`), `BlockPistonExtendEvent` and `BlockPistonRetractEvent`
(block snapshot at the piston plus `Direction`: extend is the facing direction, retract is the
opposite face), and `LeavesDecayEvent` (block snapshot; natural random-tick decay). All four are
cancellable and write cancellation back; Idiomatic adds the four borrowed wrappers and
`Event.AsBlockCook/AsBlockPistonExtend/AsBlockPistonRetract/AsLeavesDecay`
(`BlockCookEvent.Source`/`Result` are borrowed `ItemStack` views and piston `Direction` stays a
raw int). A temporary Endstone probe smoke on the M1.3c payload passed 22/0: normal campfire
reported `minecraft:campfire` states, source `minecraft:beef` amount 1 and result
`minecraft:cooked_beef` amount 1 once while a cancelled campfire kept retrying (25 events) with
the same fields; normal and cancelled extend reported `direction=East` and retract reported
`direction=West`, with block checks showing normal extension/retraction moved dirt, cancelled
extend left it in place and cancelled retract left the piston extended; non-persistent
`oak_leaves` decayed to air once normally while cancelled leaves remained with 334 retry events.
LeviLamina and self-hosted Bedrock managed adapters decode entity-bridge v3 (240 bytes) and
event_bridge v9 (624 bytes) for kinds 16-19 and publish the four contracts with cancel
write-back; the native emitters and probes landed in LeviLaminaBinding #9 (`3df86b70`) and
BedrockBinding #74 (`a83de129`) (LL exposes only the observation-only loader `BlockChangedEvent`;
Bedrock Linux skips cook and leaves; generator live-probed both bridges), and soul campfires,
other leaf types and persistent leaves are not separately smoke-verified. At the M1.3c checkpoint the remaining M1.3 items were block grow/form (no Endstone
0.11.15 runtime firing site), world/server events, and the LL/Bedrock native probes for the four
block events.

The fourth M1.3 batch adds `ServerLoadEvent` (`ServerLoadType.Startup`/`Reload`),
cancellable `ServerCommandEvent` (console `SenderName` and writable `Command`; console origins
only in this batch), observation-only `ChunkLoadEvent`/`ChunkUnloadEvent` (`World`, `ChunkX`,
`ChunkZ`), and cancellable `WeatherChangeEvent`/`ThunderChangeEvent` (`World`, target state).
Endstone registers all six native events; weather and thunder cancellation write back, chunk
events are raised on the chunk load/unload connectors, and a rewritten server command is
dispatched. LeviLamina wires `ServerStartedEvent` to `ServerLoadEvent(Startup)` and
dedicated-server `ExecutingCommandEvent` origins to `ServerCommandEvent("Server", command)` with
rewrite and cancel write-back; it is live-verified on LeviLamina 26.60.13 / BDS 1.26.60.6:
`ServerLoadEvent(Startup)` fires once on the first `ServerLevelTickEvent` after
`ServerStartedEvent` (the loader enables mods after publishing that event, so the adapter defers
publication until plugin subscription gates open), a rewritten `setblock` placed the replacement
`gold_block`, and a cancelled `setblock` left `air`; the four world events have no loader event
on that line and are published by the managed entity adapter from `entity_bridge` v4 records
(248 bytes, kinds 20-23, `state` at +240; chunk load/unload from `world` and `x`/`z`,
weather/thunder from `world` and `state` with cancellation written back), landed in
LeviLaminaBinding #10 (`a42a6b96371ef3f697eeba7d2f7fd47179af7c88`) and live-probed by generator
on LeviLamina 26.60.13 / BDS 1.26.60.6: chunk load fired for the 35 chunks around spawn,
ticking-area add loaded 35 chunks and remove emitted 35 chunk-unload records, and weather
transitions emitted `state` 1/0 for rain/thunder with cancellations keeping the current state;
the bridge carries no LL server kinds, so `ServerLoadEvent`/`ServerCommandEvent` stay on the
loader events and are not published twice. Self-hosted Bedrock's managed adapter decodes
`event_bridge` v10 (632 bytes, kinds 20-25, `state` at +624: the same four world kinds, 24
ServerCommand from the command view with console sender `Server` and rewrite/cancel write-back,
and 25 ServerLoad once after startup); the native bridge landed in BedrockBinding #76
(`37d2404c47db166aeb38aa3f338efe4913e51827`) and was live-probed by generator on BDS 1.21.3.01:
`ServerCommandEvent` reported sender `Server` with a leading-slash command line and honored
rewrite/cancel, `ServerLoadEvent(Startup)` fired once after startup, spawn emitted 35 chunk
loads (ticking-area additions bypass the loaded connector; remove emitted chunk unload) and
weather/thunder reported state 1/0 with cancellation keeping the original state. A temporary Endstone
probe smoke on the M1.3d payload passed 19/0: Startup `ServerLoadEvent` fired at boot; ticking-area
add/remove raised chunk load for chunks 100/100 and 200/200 and chunk unload for 200/200; the
first `/weather rain` and `/weather thunder` cancellations wrote back and the repeated commands
raised the events again before being allowed while clear reported false transitions; console
`ServerCommandEvent` reported sender `Server` on every command, a rewritten `setblock` placed the
replacement `gold_block`, and a cancelled `setblock` left `air`. Reload was not live-triggered
(unit-tested only). The remaining M1.3 items are `BlockGrow`/`BlockForm` (no Endstone 0.11.15
runtime firing site) and the M1.3e ping/map/plugin/packet events on LL/Bedrock (not bridged
there). The LL/Bedrock M1.3b/c and M1.3d native bridges and the LL M1.3d server events are
live-probed as noted above; the Capabilities pins in `verify.yml` pin LL
`a42a6b96371ef3f697eeba7d2f7fd47179af7c88` (LeviLaminaBinding #10) and Bedrock
`37d2404c47db166aeb38aa3f338efe4913e51827` (BedrockBinding #76).
Proton slice 24's managed smoke on the formal payloads passed 30/0 on LeviLamina (knockback,
teleport, cook, piston extend/retract, leaves decay, plus ServerLoad and ServerCommand). On
self-hosted Bedrock the first run passed 24 checks with the two BlockCook assertions failing
because the old cook-bot's clicks were ignored; the fixed cook-bot exposed a `useItemOn` crash
(`0xC0000409` in `Block::isAir` via `gsl::details::terminate` because the detour omitted the
hidden `InteractionResult` sret pointer in RDX), fixed in BedrockBinding #75
`0ac9ff01a346ea34c9b65b9eaabddba13ee83c25`, after which the managed smoke passed 26/26 (knockback, teleport, cook
normal/cancel with cancel write-back, piston extend/retract, leaves decay; evidence
`Capabilities/artifacts/m13bc-bedrock-managed-*-postfix*` and Proton's `*-recheck*`).

The fifth M1.3 batch adds `ServerListPingEvent` (cancellable; writable `Motd`, `NumPlayers`,
`MaxPlayers`, `LevelName`, `MinecraftVersionNetwork` and `GameMode` written back when changed, with
read-only `NetworkProtocolVersion`, `ServerGuid`, `LocalPort` and `LocalPortV6`),
observation-only `MapInitializeEvent` (`MapId`, `World`, `Scale`, `CenterX`, `CenterZ`, `Locked`,
`UnlimitedTracking`, `IsVirtual`), observation-only `PluginEnableEvent`/`PluginDisableEvent`
(`PluginName`) and cancellable `PacketReceiveEvent`/`PacketSendEvent` (`IPlayerView? Player`,
nullable before login, `PacketId` and a read-only string `Payload`; Endstone's string projection
excluding the header, with no payload write-back in this batch). Endstone registers the four new
native events and extends its existing packet listeners: changed ping fields and cancellation write
back, map and plugin events are observation-only, and the sign packet bridge runs only for packets
the contract did not cancel. Idiomatic adds `MapView`, `ServerListPingEvent`, `MapInitializeEvent`,
`PluginEnableEvent`, `PluginDisableEvent` and
`Event.AsServerListPing/AsMapInitialize/AsPluginEnable/AsPluginDisable` (the existing packet
wrappers are reused and `Player.SendMap` routes through the `MapView` wrapper). LeviLamina and
self-hosted Bedrock have no matching loader or bridge events and stay unpublished. A temporary
Endstone probe smoke on the M1.3e payload passed 27/0: the first NetherNet ping client's two
metadata requests were cancelled so it timed out, while the second ping returned the rewritten motd
(`M13E-PONG`), player counts (11/77), level name (`m13e-level`) and creative game mode; `createMap`
raised `MapInitializeEvent` for the created Overworld map with matching id, world, scale, center and
lock/tracking/virtual fields (the surrounding scale chain also fired); `PluginManager`
disable/re-enable of helper `m13e_helper` delivered `PluginDisableEvent` and `PluginEnableEvent` with
that name (startup enable events were observed for the probe, Proton, helper and delivery probe);
and bot `M13EBot` marker chat packets carried a non-null player, positive packet ids and payload
markers, with cancelled inbound/outbound chat dropped and allowed chat delivered. NetherNet metadata
reported `LocalPort`/`LocalPortV6` as 0; packet payload replacement is not exposed. The remaining
M1.3 items are `BlockGrow`/`BlockForm` (still no Endstone 0.11.15 runtime firing site; 0.11.18 adds
only a liquid_block `BlockFormEvent` hook) and the LL/Bedrock native hooks and probes for the six
M1.3e events.

The event catalog also carries the `ContainerTransactionEvent` contract (`Player`, `World`,
container block `X`/`Y`/`Z`, `ItemType`, `Amount`, `ContainerType`, `Slot` and `PlayerSlot`
defaulting to `-1`, `Meta` defaulting to `ItemMetaSnapshot.Empty`, and
`ContainerTransactionAction.Added`/`Removed` for player-to-container and container-to-player
moves): a read-only observation published once per changed stack after a successful container
block transaction, leaving inventory rearrangements, drops, pickups and crafting out
(player-inventory slot changes are `InventoryClickEvent` instead). The
Endstone adapter publishes it through the shim's container bridge
(`hosihikari_endstone_container_attach`/`_detach`/`_last_error`, exported from
`Hosihikari.Binding.Endstone.Shim`): a detour on `InventoryTransaction::executeFull` reports
each container-side stack change after a successful transaction as one event per net stack
change (Added for a present destination or a positive count delta, Removed for the reverse, and
Removed followed by Added when the item type changes), reads the open block container's
coordinates and legacy container type from the player's `ContainerManagerModel` (both player
back-pointers must agree), and lets the adapter resolve `ContainerType` through
`Dimension.getBlockAt(x, y, z).getType()`. Shim record version 2 (120 bytes) appends the touched
action's container-side slot at offset 112; the adapter copies it into `Slot` (`-1` when the
shim reports an out-of-range slot). Shim record version 3 (160 bytes) appends the paired
player-inventory slot at offset 116, the item data value at offset 120, and the display name and
lore views at offsets 128 and 144; the adapter reads those fields only when the shim reports
version 3 with a record of at least 160 bytes, so version 2 shims keep working with
`PlayerSlot == -1` and an empty `Meta`. When the coordinates are unreadable or the container
is an entity container the event still publishes with zero coordinates and an empty
`ContainerType`; player-inventory-only transactions publish nothing. Strings, coordinates,
the action enum, the slot and the version 3 tail are unit-tested against the shim's 160-byte
record; the live
trigger is verified end-to-end by Proton's Endstone smoke: a real chest open followed by a
normal inventory transaction returning `NoError` publishes `Added`/`Removed` with the open
container's coordinates and writes the expected container rows (59/59, three consecutive runs);
the slot's live value is checked by Proton's slice 16 smoke: a chest transaction records `slot` 0
and an armor-stand equip records `slot` 3 under its `minecraft:armor_stand` container metadata.
The paired player slot and item metadata are live-verified by Proton's M1.2 inventory smoke:
a chest transaction of a server-side NBT apple (renamed through an anvil to `Smoke Gem`)
records `playerSlot` 0 and `metaName=[Smoke Gem]` on both `Added` and `Removed`; `metaLore`
stays empty because BDS 1.26.65 has no command/anvil path for lore (JSON lore decoding stays
unit-tested). The self-hosted Bedrock adapter publishes it through its own container bridge
(`hosihikari_bedrock_container_attach`/`_detach`/`_last_error`, exported from
`Hosihikari.Binding.Bedrock.Shim`) with the same record layouts: a detour on
`InventoryTransaction::executeFull` sends version 3 records (160 bytes) for each net change after
a successful transaction, reading the open block container's coordinates and type id from the
player's container manager model; the adapter resolves `ContainerType` from the player's dimension
block source (`Actor.getDimensionBlockSource().getBlock(x, y, z).getName().getString()`), falling
back to an empty string when there is no block or the lookup throws. A shim without the exports
logs a warning and leaves the event bridge running. The
LeviLamina adapter does not publish it yet; the contract is shipped
ahead so consumers can subscribe and test against it.

The pre-execution companion contract `ContainerTransactionChangingEvent : CancellableExtensionEvent`
(Endstone and self-hosted Bedrock) is raised once per transaction with `Player`, `World`, `X`/`Y`/`Z`,
`ContainerType` and `Changes` — a read-only list of `ContainerTransactionChange` entries (`Slot`,
`PlayerSlot`, `ItemType`, `Action`, `Meta` and a settable `Amount`). `Cancel()` vetoes the whole
transaction and suppresses the post-success `ContainerTransactionEvent` events; replacing `Amount`
asks the shim to apply a different moved quantity. The shim sends a version 4 pre-transaction
record (104 bytes, change entries 80 bytes) through the same `hosihikari_endstone_container_attach`
callback before executing `InventoryTransaction::executeFull`, then reports successful changes as
version 3 records as before. Decisions travel in the record's `cancel` flag and per-change
`write_amount`; cancellation skips the original call and returns `InventoryTransactionError::ApiDenied`,
and a changed amount rewrites the container-side action and its uniquely paired player action
before execution (unpaired or out-of-range writebacks fall back to the original amount). A shim
that only sends version 3 records keeps the post-success events and simply never raises the
changing event. The self-hosted Bedrock container bridge sends the same version 4 pre-transaction
record (104 bytes, change entries 80 bytes) and version 3 post-success record (160 bytes) through
`hosihikari_bedrock_container_attach`, with the 1.21.3 `InventoryTransaction`/`InventoryAction`
layout pinned by static assertions. It detours both the legacy `InventoryTransaction::executeFull`
path and the modern `ItemStackRequestActionHandler::handleRequestAction` path (Win RVA 26498048 /
Linux 110600624, take/place/swap actions, request id must be negative and odd): cancellation skips
the original call and returns `InventoryTransactionError::ApiDenied` (8) on the legacy path or
`ItemStackNetResult::Error` on the request path, and a changed amount rewrites the container-side
action and its uniquely paired player action before execution; unpaired or out-of-range
writebacks are ignored with a trace and the original amount runs. The adapter maps the callback
version/size pair, publishes the changing event in order, writes `cancel`/`write_amount` back,
normalizes missing block coordinates to zero and an empty `ContainerType`, logs and falls back to
the default decision when a handler throws, and fails soft when the shim lacks the exports. The
bridge compiles with the 1.21.3 layout static assertions and its detours attach cleanly in the
local 1.21.3 probe (single owner, idempotent reattach); a live self-hosted 1.21.3 probe against a
chest at 0,100,0 verified the modern request path end to end: deposit and withdraw publish the v4
changing record and v3 post record (slot0/pslot0, amount 5 diamond, `has_block` 1, container id 2,
type 0), cancelling returns `status:error` with no v3 record and a follow-up request for the same
stack deposits 5 with no ghost items, `write_amount=2` moves 2 on both deposit and withdraw (both
the response and the v3 record report 2), and `write_amount=9` is ignored and moves 5. Limits:
multi-action requests, the cursor slot, and actions other than take/place/swap remain gaps; the
legacy `executeFull` path only passed the attach probe and was not separately live-verified. The
adapter stays unit-tested against the 104/80/160 layouts. The
contract, v4 decode/writeback and service decisions are unit-tested and
live-verified by Proton's M1.2-b Endstone smoke on Endstone 0.11.16 + BDS 1.26.65.1 (payload
Shim `4f8c3c3f…`, Extension.Event.Endstone `a9c8b1a1…`, Extension.Event `cd45a97d…`; 24 PASS + 1 SKIP): cancelling a 3-bread
chest store publishes the changing event, suppresses the success event, and leaves the player
with all 3 bread and the chest empty after resync with no ghost items; a two-change transaction
(golden_apple×3→2, diamond×4→1) arrives in order with slots, paired player slots and metadata,
writes both quantities back, and the success events report 2 and 1 while both sides resync to the
expected counts. The existing 16 inventory cases still pass and `CraftItemEvent` remains the
1.26.65 SKIP gap. `ItemType`/`Meta` replacement is not supported in this batch, and
LeviLamina does not publish it yet.

The same catalog carries four observation-only inventory contracts published on Endstone through
the shim's inventory bridge (`hosihikari_endstone_inventory_attach`/`_detach`/`_last_error`;
record version 1, 152 bytes): `InventoryOpenEvent` (`Player`, `World`, block `X`/`Y`/`Z`,
`HasBlock`, resolved `ContainerType`, and `EntityId` for an entity container), `InventoryCloseEvent`
(same shape, carrying the container fields remembered from that player's most recent open, or
empty/zero/false/zero when no open was observed), `InventoryClickEvent` (`Player`, `World`,
non-negative `Slot`, `PreviousItemType`/`PreviousAmount`, `ItemType`/`Amount`,
`IsQuantityChangedOnly` — one player-inventory slot change from the carrier, not a raw click
packet) and `CraftItemEvent` (`Player`, `World`, optional crafting block `X`/`Y`/`Z`/`HasBlock`,
`ItemType`, `Amount`). The bridge reports opened/closed containers, player-inventory slot changes
and completed crafts from the BDS player-gameplay event variant; a negative slot, an unknown kind
and callback failures are logged and swallowed, and a loaded shim without the exports fails soft
so the other events stay available. The player's own inventory screen is reported as an open
with zero coordinates, no block, an empty `ContainerType` and `EntityId` 0 (the adapter
normalizes BDS's `container_type` -1 and its owner id away). Live-verified by Proton's M1.2
inventory smoke on Endstone 0.11.16 + BDS 1.26.65.1: a chest open/close carries
`hasBlock=true`, the chest coordinates and `minecraft:chest`, a close remembers the last open,
`InventoryClickEvent` reports slot changes from give/clear and crafting, and the inventory
screen open/close carries the normalized fields above. `CraftItemEvent` is contract-tested but
BDS 1.26.65 does not raise `PlayerCraftRecipeAfterEvent` on the modern `item_stack_request`
2x2 inventory or 3x3 crafting-table craft path (nor on legacy `crafting_event`), so it is a
live gap on this BDS. LeviLamina and self-hosted Bedrock do not publish these four events yet;
the contracts are unit-tested with the Endstone adapter.

The same catalog carries `EntityContainerTransactionEvent` (`Player`, `World`, block
`X`/`Y`/`Z`, `ActorType`, `ActorId`, `ActorRuntimeId`, normalized `ContainerType`, `Slot`,
`ItemType`, `Amount`, `Action` and nullable `Facing`), a read-only observation published once
per net stack change on an entity-owned container; a swap publishes `Removed` for the old stack
followed by `Added` for the new one. The Endstone adapter reads entity containers through three
additional shim exports (`hosihikari_endstone_item_frame_read`,
`hosihikari_endstone_actor_equipment_read`, `hosihikari_endstone_entity_container_last_error`):
for an armor stand (`ActorType`/`ContainerType` = `minecraft:armor_stand`, real `ActorId` and
`ActorRuntimeId`) a non-cancelled `PlayerInteractActorEvent` snapshots all six equipment slots
through `ActorEquipmentComponent` in CoreProtect order (feet `0`, legs `1`, chest `2`, head `3`,
main hand `4`, off hand `5`) before the interaction, re-reads them on the next tick through the
same double-post scheduler used by the after event, and diffs the two snapshots (a cancelled
interaction publishes no event; pending captures are keyed per player and actor id and released
on scheduling or read failure). An item frame is a block entity rather than an actor: both
`minecraft:frame` and `minecraft:item_frame` normalize to `minecraft:item_frame` (glow variants
to `minecraft:glow_item_frame`), `ActorId`/`ActorRuntimeId` are `0`, `Slot` is `0`, `Amount` is
normalized to `1`, and `Facing` maps the block state `facing_direction` (`0..5`) to
`DOWN`/`UP`/`NORTH`/`SOUTH`/`WEST`/`EAST` (null when absent). Right-click and left-click
(punch/start-break) interactions with the frame snapshot it before the interaction and diff it
after the next tick, so placing an item, taking one with an empty-hand punch, and swapping an
item publish `Added`/`Removed`, while rotating the frame leaves the item unchanged and publishes
nothing; a non-cancelled `BlockBreakEvent` on a non-empty frame publishes the item removal after
the block entity is gone. Interaction and break captures share one per-player, per-block pending
map (so a frame broken during the same tick as a `LeftClickBlock` publishes one removal rather
than two), and native failures are logged and skipped. LL and self-hosted Bedrock do not publish
this event yet. Both new contracts and the Endstone capture paths are compiled and unit-tested
with fake bridges; Proton's slice 16 smoke verified live the armor-stand equip (`Added`, slot 3),
item-frame placement (`Added`, slot 0, `Amount` 1, `Facing` `WEST` from `facing_direction`),
rotation (no event), empty-hand punch take (`Removed`), and frame break removal (`Removed` with
the same slot and facing), while armor-stand destruction and a frame's supporting-block break
are not captured yet.

An unavailable capability throws `CarrierCapabilityUnavailableException` from its entry point
and reports `IsAvailable = false`; it never degrades silently.
