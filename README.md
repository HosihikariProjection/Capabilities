# Hosihikari Projection — capability extensions

[English](README.md) | [简体中文](README.zh_hans.md)

Carrier-neutral capabilities for plugin authors. A plugin is written once against a
`Hosihikari.Extension.*` contract and does not name the carrier it runs on; the binding
surfaces stay per-carrier (Design ADR-0002), and this layer flattens the capabilities
above them (Design ADR-0028).

| Package                                 | Kind                                                     | Version                                  |
| --------------------------------------- | -------------------------------------------------------- | ---------------------------------------- |
| `Hosihikari.Extension.Abstractions`     | Shared contracts (`IPlayerView`, …)                      | 0.1.0                                    |
| `Hosihikari.Extension.Event`            | Event catalog and the event extension                    | 0.1.0                                    |
| `Hosihikari.Extension.Event.Endstone`   | Endstone adapter                                         | follows the Endstone Idiomatic version   |
| `Hosihikari.Extension.Event.LeviLamina` | LeviLamina adapter and component                         | 26.60.8-r0                               |
| `Hosihikari.Extension.Event.Bedrock`    | Self-hosted Bedrock event adapter and component          | 1.21.3-r0                                |
| `Hosihikari.Extension.Hook`             | Hook capability (Paper-style runtime hooking)            | 0.1.0                                    |
| `Hosihikari.Extension.Hook.LeviLamina`  | LeviLamina hook adapter                                  | follows the LeviLamina Idiomatic version |
| `Hosihikari.Extension.Hook.Bedrock`     | Self-hosted Bedrock hook adapter and component           | 1.21.3-r0                                |
| `Hosihikari.Extension.Hook.Endstone`    | Endstone hook adapter and carrier component              | follows the Endstone Idiomatic version   |
| `Hosihikari.Extension.UI`               | UI capability (forms)                                    | 0.2.0                                    |
| `Hosihikari.Extension.UI.Endstone`      | Endstone form adapter                                    | follows the Endstone Idiomatic version   |
| `Hosihikari.Extension.UI.LeviLamina`    | LeviLamina form adapter and component                    | 26.60.12-r0                              |
| `Hosihikari.Extension.UI.Bedrock`       | Self-hosted Bedrock form adapter and component           | 1.21.3-r0                                |
| `Hosihikari.Carrier.LeviLamina`         | LeviLamina carrier component (server-thread context)     | 26.60.8-r0                               |
| `Hosihikari.Carrier.Endstone`           | Endstone carrier components and the host-handle contract | 0.11.15-r0                               |
| `Hosihikari.Extension.Async`            | Async capability (server-thread scheduling)              | 0.1.0                                    |
| `Hosihikari.Extension.Async.LeviLamina` | LeviLamina async adapter                                 | 26.60.8-r0                               |
| `Hosihikari.Extension.Async.Endstone`   | Endstone async adapter and component                     | follows the Endstone Idiomatic version   |
| `Hosihikari.Extension.Async.Bedrock`    | Self-hosted Bedrock async adapter and component          | 1.21.3-r0                                |
| `Hosihikari.Extension.Command`          | Command capability (registration and dispatch)           | 0.1.0                                    |
| `Hosihikari.Extension.Command.LeviLamina` | LeviLamina command adapter and component               | 26.60.12-r0                              |
| `Hosihikari.Extension.Command.Bedrock`  | Self-hosted Bedrock command adapter and component        | 1.21.3-r0                                |
| `Hosihikari.Extension.Command.Endstone` | Endstone command adapter and component                   | follows the Endstone Idiomatic version   |

`Abstractions` and `Event` are shared-layer assemblies: the framework bus dispatches by
`typeof(TEvent)`, so every plugin must see the same event type. The carrier declares them and
the publisher runs as a process-wide carrier component (framework ADR-0061); plugins only
subscribe through `IPluginContext.Events`.

Contract packages follow their own SemVer; adapters stay in lock-step with the Idiomatic
package of the carrier they adapt.

## Status

The contracts and the event catalog are the first slice. The Endstone publisher component is
written; it attaches once the carrier package injects the host handle (the v2 deployable
carrier shape, which has no date yet). The hook capability is the native analogue of Paper's
asm-utils: the mechanism is portable, the targets are carrier- and version-specific. The
LeviLamina adapter wraps the loader's hook library; the Endstone and self-hosted Bedrock adapters
use their shims' detour bridges. UI covers
action forms with header/label/divider elements, message forms and modal forms on both deployed
carriers, sent through an `IFormHandle` that updates only on LeviLamina; the self-hosted carrier
would build form JSON over the packet surface. Player views also carry `SendMessage(string)` for
a plain chat line across Endstone, LeviLamina and self-hosted Bedrock; it is a default member on
`IPlayerView`, so existing custom views keep compiling and fail loudly unless overridden. Entity-owned container transactions (armor stands and item frames), block-container slot metadata and dead-actor name metadata are exposed on Endstone; drop and pickup contracts carry item metadata (`ItemMetaSnapshot`) and slot hints, and Endstone publishes observation-only `InventoryOpenEvent`/`InventoryCloseEvent`/`InventoryClickEvent`/`CraftItemEvent` through the shim's inventory bridge (container transactions also carry the paired player slot and item metadata from container-bridge version 3, and container-bridge version 4 adds the pre-execution cancellable `ContainerTransactionChangingEvent` with a transaction-level change list and quantity writeback, live-verified by Proton's inventory smoke); LeviLamina publishes cancellable `PlayerDropItemEvent` through its shim's native drop bridge, and self-hosted Bedrock publishes the container transaction contracts through its shim's container bridge (same record layouts, cancel and quantity writeback); LeviLamina and self-hosted Bedrock keep the contract defaults for fields their carriers cannot report. Entity spawn/remove/explosion and block explosion events (`EntitySpawnEvent`, `EntityRemoveEvent`, `EntityExplodeEvent`, `BlockExplodeEvent`) are published on Endstone (native actor events; spawn and explosions cancellable, removal observation-only), LeviLamina (`SpawningMobEvent` for mob spawn plus the shim entity bridge) and self-hosted Bedrock (`event_bridge` v7); explosion block lists are deferred. Endstone's four events are live-verified by Proton's entity smoke (17 PASS / 0 FAIL, including cancel write-back; a charged respawn-anchor block snapshot is `minecraft:air` because the anchor is consumed before the event fires), and the shared-BDS delivery smoke passes 74/0. Entity knockback and teleport events (`EntityKnockbackEvent`, `EntityTeleportEvent`) are published on Endstone (native `ActorKnockbackEvent`/`ActorTeleportEvent` with Idiomatic wrappers) and decoded by the LL entity-bridge v2/v3 and Bedrock event-bridge v8/v9 managed adapters; the native hooks landed in LeviLaminaBinding #9 (`3df86b70`) and BedrockBinding #74 (`a83de129`) and were live-probed by generator (LL on 26.60.14 / BDS 1.26.60.6; Bedrock on BDS 1.21.3.01, with cook and leaves skipped on Linux because their private RVAs are absent). Endstone's two events are live-verified by Proton's entity smoke (29 PASS / 0 FAIL: 17 prior regression checks plus 6 knockback and 6 teleport checks, including cancel and destination rewrite; `/damage ... entity_attack` does not fire knockback while bot melee does), and the shared-BDS delivery smoke passes 74/0. Block cook, piston extend/retract and leaves decay events (`BlockCookEvent`, `BlockPistonExtendEvent`, `BlockPistonRetractEvent`, `LeavesDecayEvent`) are published on Endstone with block snapshots, read-only cook source/result item snapshots and piston direction, and Idiomatic adds the four wrappers; the LL entity-bridge v3 (240 bytes) and Bedrock event-bridge v9 (624 bytes) managed adapters publish the four contracts with cancel write-back, and the native hooks landed in the same two merged bridges and were live-probed by generator. A temporary Endstone probe smoke on the M1.3c payload passed 22/0 (campfire cook and cancel retries, piston extend/retract directions and cancel block checks, leaves decay and cancel; normal campfire, piston and oak leaves only), and the shared-BDS delivery smoke passes 74/0. World and server events (`ServerLoadEvent` with `ServerLoadType`, cancellable `ServerCommandEvent` for console origins, observation-only `ChunkLoadEvent`/`ChunkUnloadEvent`, and cancellable `WeatherChangeEvent`/`ThunderChangeEvent`) are published on Endstone through native events, with Idiomatic wrappers for `Chunk` and the six events; LeviLamina wires `ServerStartedEvent` to server-load `Startup` (published once on the first `ServerLevelTickEvent` after it, because the loader enables mods after publishing `ServerStartedEvent` and plugin subscription gates open only at enable) and dedicated-server commands to `ServerCommandEvent` with rewrite and cancel write-back; both were live-verified on LeviLamina 26.60.13 / BDS 1.26.60.6 (a rewritten `setblock` placed `gold_block` and a cancelled one left `air`), while the four world events have no loader entry and self-hosted Bedrock's `event_bridge` v9 has no kinds or hooks for them yet (event_bridge v10 pending generator). A temporary Endstone probe smoke on the M1.3d payload passed 19/0 (startup server-load, ticking-area chunk load/unload, weather/thunder cancel-and-retry plus clear transitions, console sender and command rewrite/cancel side effects; reload was not live-triggered), and the shared-BDS delivery smoke passes 74/0. The fifth M1.3 batch adds cancellable `ServerListPingEvent` (writable motd, player counts, level name, version string and game mode with read-only protocol, GUID and ports), observation-only `MapInitializeEvent` (map id, world, scale, center, lock, tracking and virtual flags), observation-only `PluginEnableEvent`/`PluginDisableEvent` and cancellable `PacketReceiveEvent`/`PacketSendEvent` (`Player` nullable before login, `PacketId` and read-only string `Payload`); Endstone wires the four new native events and extends its packet listeners so the sign bridge only sees uncancelled packets, Idiomatic adds `MapView` and the five new event wrappers (reusing the existing packet wrappers), and LeviLamina and self-hosted Bedrock have no matching events yet. A temporary Endstone probe smoke on the M1.3e payload passed 27/0 (cancelled first ping timeout and rewritten second ping, `createMap` map-initialize field match, helper plugin disable/re-enable events, and cancelled/allowed inbound and outbound chat packet checks), and the shared-BDS delivery smoke passes 74/0. On the M1.5 alignment items, LeviLamina's `PlayerInteractEvent` is explicitly right-click-block only with empty `BlockStates` and null `BlockStatesJson` (`PlayerSwingEvent` and `PlayerUseItemEvent` cannot disambiguate left-click/air actions), and Endstone's 0.11.16 chat-rewrite broadcast limit is recorded in the matrix. See
[docs/capability-matrix.md](docs/capability-matrix.md); gaps and milestones are tracked in
[docs/capability-roadmap.md](docs/capability-roadmap.md).

`tests/Hosihikari.Extension.Tests` exercises the plugin-facing surface without an adapter,
which is also the capability-unavailable path; CI builds every project and runs it.
