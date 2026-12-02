# Capability matrix

One row per capability, one column per carrier. A cell is either the state of the adapter or
the reason it cannot exist. CI checks that every published adapter has a row entry.

| Capability | Endstone                                                                                                                                                                                                                                    | LeviLamina                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           | Self-hosted Bedrock                                             |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------- |
| Event      | Written: publisher component over the loader `EventBus`, one native listener per event type; **needs the host handle** the bootstrap injects (HostingShim #31). Registration visibility for plugins follows the shared-layer decision below | Available: publisher component over the loader `EventBus`, one director per event type carrying the carrier mod. Delivery is verified end to end against a real client (join, chat, leave), including a view that carries the player's name and the carrier's xuid. A rewritten message is delivered by suppressing the original and re-sending — the loader's own hook re-issues the captured packet, so a write through `message()` never reaches the broadcast. **Only the sender receives a rewrite**: no level or network handler is projected, so other players see the line disappear rather than change | Not available: the self-hosted surface has no game event source |
| Command    | Blocked on the interop: nothing in the surface reaches a `CommandMap`, hands it a `Command`, or implements a `CommandExecutor` | Available on the console path: registration and dispatch are verified end to end against the server console — typed arguments arrive as declared, the sender name comes off the origin, and both a reply and a handler error reach the console. Three limits carried openly: `CommandOutput::success` and `addMessage` link but never resolve at runtime (delay-load `0xC06D07E`), so their bodies are synthesized over `mMessages` and a reply carries no `CommandOutputParameter` values; a managed exception cannot unwind out of the reverse P/Invoke into the loader's catch, so the adapter catches it at the boundary or it would kill the process; `ICommandSender.Player` is null for every sender (the origin exposes an `Actor`; no actor-to-player cast), so player-run commands are uncovered. Registration is process-lifetime and cannot be undone: `clear()` is a stub | Planned |
| Async      | Written: `RunAsync`/`Post` and `SwitchToServerThread` over `Scheduler.runTask`, plus the server-thread context. **Needs the host handle**: `Scheduler.runTask` is bound to the host plugin                                                  | Available: `RunAsync`/`Post` and `SwitchToServerThread` over `ServerThreadExecutor`; the server-thread context comes from the carrier component. **Does not need a host handle**                                                                                                                                                                                                                                                                                                                                     | Not available: no general tick hook                             |
| Hook       | Deferred: the runtime's hook is internal, so a detour engine would be needed                                                                                                                                                                | Available: wrapped over `ll::memory::hook` / `unhook`; targets are carrier- and version-specific                                                                                                                                                                                                                                                                                                                                                                                                                     | Deferred: needs a detour engine and a tick target               |
| UI         | Available: action forms; message/modal forms need factories                                                                                                                                                                                 | Planned: would build form JSON over the Bedrock packet surface                                                                                                                                                                                                                                                                                                                                                                                                                                                       | Planned: same packet path                                       |

**Host handle**: the Endstone components need it because the runtime binds listener registration
and scheduler submissions to the owning plugin. On LeviLamina only the event component reads it,
to resolve the carrier mod that every listener must name — the loader refuses a listener whose
mod does not lock. The bootstrap package is what loads the carrier's binding shim from the
carrier directory, so a missing shim fails the whole boot with a legible reason instead of
surfacing at a component's first binding call.

**Availability is late and not monotonic within a plugin's own startup**: Endstone rejects
listener registration and scheduler submissions until the host plugin is enabled, so a
component that installs on the carrier side becomes available only after that. Endstone enables
child plugins _before_ the carrier plugin, so a plugin's `OnEnable` can read
`EventExtension.IsAvailable == false` and see `true` later; read it at the point of use rather
than caching it. Subscribing does not need the flag — subscriptions made before the publisher
attaches start receiving events once it does.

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

The command path has been checked the same way over the server console: a probe command with a
typed `int` and `string` carried both values to the handler, its reply printed to the console, and
a deliberately throwing handler printed an error and left the server running. It is not yet in
the smoke's assertions, and no player origin has run it.

Two limits worth stating rather than discovering later. A rewrite reaches only its sender, for
the reason in the table. And the smoke's client connects offline, so `Xuid` is pinned to the
empty string it yields without an Xbox identity — a future non-empty value shows up as a change
rather than passing silently.

The Endstone package has been booted on BDS 26.60.6 with the carrier plugin, the bootstrap, the
shared layer and a probe plugin; the "register while not enabled" rejection is gone and the
publisher reports available only after all three listeners register. **Actual delivery on
Endstone is still unobserved** — it needs a logged-in client there too, and the event
constructors cannot synthesize a player without one (`PlayerChatEvent::Create` is a stub for the
`std::vector<Player*>` parameter; join/quit take a real `Player`).

An unavailable capability throws `CarrierCapabilityUnavailableException` from its entry point
and reports `IsAvailable = false`; it never degrades silently.
