# Capability matrix

One row per capability, one column per carrier. A cell is either the state of the adapter or
the reason it cannot exist. CI checks that every published adapter has a row entry.

| Capability | Endstone                                                                                                                                                                                                                                    | LeviLamina                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           | Self-hosted Bedrock                                             |
| ---------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------- |
| Event      | Available: publisher component over the loader `EventBus`, one native listener per event type; **needs the host handle** the bootstrap injects (HostingShim #31). Registration visibility for plugins follows the shared-layer decision below. Delivery is verified end to end by the delivery smoke — a real client joins, chats and leaves, and the view carries the login name with an empty `xuid` offline; the chat write-back is proven by a native read-back (see the 0.11.16 hook note) | Available: publisher component over the loader `EventBus`, one director per event type carrying the carrier mod. Delivery is verified end to end against a real client (join, chat, leave), including a view that carries the player's name and the carrier's xuid. A rewritten message is delivered by suppressing the original and re-sending — the loader's own hook re-issues the captured packet, so a write through `message()` never reaches the broadcast. **Only the sender receives a rewrite**: no level or network handler is projected, so other players see the line disappear rather than change | Not available: the self-hosted surface has no game event source |
| Command    | Available: the shim exposes the server's `CommandMap` through the core server, builds a `CommandExecutor` over a managed trampoline and adopts an owned `PluginCommand` as a shared `Command`; the adapter registers through those and answers a disposed name with `<name>: unregistered`. Verified end to end by the Endstone delivery smoke: registration from `OnEnable`, dispatch from the console (`Server`, null `Player`) and from a real player client, typed arguments as declared, permission refusal for a player on a non-`Any` level while the console passes, an `execute as` actor origin running from the console (logged with `Player` null and `IsActor` true; the actor reply itself is a native no-op), one reply call per line and a handler error answered as `<name>: <Type>: <message>`. Limits carried openly: Endstone has only a default/`Operator`/console permission model, so any non-`Any` level becomes one permission node `hosihikari.command.<name>` (console and operators pass, everyone else is refused); the sender itself carries `PermissionLevel`, `IsActor` (true for any entity origin, false for the console) and `HasPermission(name)` straight from the engine's permission model (console = `Host`, an operator = `Admin`; an unknown node answers the unregistered default, console and operators pass, a player is refused); flags are validated but have no engine equivalent; a disabled owner answers the engine's disabled message instead of the tombstone; re-registering keeps the permission and usage shape of the first registration (only the handler follows the newest definition). Registration is process-lifetime and cannot be unregistered: the executor and its callback state are kept for the process | Available: registration and dispatch are verified end to end from both the server console and a real player client — typed arguments arrive as declared, the sender name comes off the origin, a reply reaches the console or the player's client, a handler error prints, and a non-player actor origin projects `Player` to null with `IsActor` true. The sender carries `PermissionLevel`, `IsActor` and `HasPermission(name)`; the level comes off the origin and the name check compares it with the registered definition's level, an unknown name falling back to the `Admin` default that refuses a player. Two limits carried openly: `CommandOutput::success` and `addMessage` link but never resolve at runtime (delay-load `0xC06D07E`), so their bodies are synthesized over `mMessages` and a reply carries no `CommandOutputParameter` values — the synthesis also grows the message vector field-wise, because the append's own MCAPI copy constructor does not resolve either and a second message on one output (a second selector target) otherwise kills the process; a managed exception cannot unwind out of the reverse P/Invoke into the loader's catch, so the adapter catches it at the boundary or it would kill the process. One surface fact: the BDS entity classes carry no RTTI, so `dynamic_cast` yields null on a live `Actor` — player identity resolves through `Actor::TryAsPlayer`, which goes to the exported `Player::tryGetFromEntity(EntityContext&, false)`. Flags are projected one-to-one (`CommandFlag` over the engine's `CommandFlagValue` mask, validated against the full mask) and the permission level is validated; both take effect on the first registration of a name only. `HiddenFromPlayerOrigin` is more than a list filter: a player origin answers the engine's permission error (observed on 26.60.12), so a player-runnable command must not carry it. Registration is process-lifetime and cannot be remapped: `clear()` is a stub, so a disposed registration cannot run again — it answers `<name>: unregistered` instead of dispatching, and the `GCHandle` is deliberately kept for the process (re-registering the same name and argument shape replaces the handler) | Available, and verified end to end by the self-hosted Windows smoke: registration, dispatch from the console and from an `execute as` actor origin, the console mapping to the name `Server` with a null `Player`, permission levels one-to-one, one reply call per line (a multi-line reply is several calls), a handler error printed, and `<name>: unregistered` after dispose. The engine exposes no `CommandRegistry`; the shim installs a first-use inline hook on `CommandRegistry::registerCommand` and lands the registry on the server thread, registrations made before it lands queue in order and flush from the capture callback, so component startup never waits on it. No host handle and no `CarrierEnabled` involvement. The sender carries `PermissionLevel`, `IsActor` and `HasPermission(name)` from the origin level against the registered level; an unknown name answers the `Admin` default. Limits carried openly: flags are validated against the engine mask but have no flag-parameter equivalent on this line, so a flagged command is not hidden; an `execute as` actor origin runs with `Player` null and `IsActor` true; a failed flush is logged and leaves the registration a tombstone |
| Async      | Written: `RunAsync`/`Post` and `SwitchToServerThread` over `Scheduler.runTask`, plus the server-thread context. **Needs the host handle**: `Scheduler.runTask` is bound to the host plugin                                                  | Available: `RunAsync`/`Post` and `SwitchToServerThread` over `ServerThreadExecutor`; the server-thread context comes from the carrier component. **Does not need a host handle**                                                                                                                                                                                                                                                                                                                                     | Not available: no general tick hook                             |
| Hook       | Deferred: the runtime's hook is internal, so a detour engine would be needed                                                                                                                                                                | Available: wrapped over `ll::memory::hook` / `unhook`; targets are carrier- and version-specific                                                                                                                                                                                                                                                                                                                                                                                                                     | Deferred: needs a detour engine and a tick target               |
| UI         | Available: action forms with header/label/divider elements, message forms and modal forms (the latter two over `MessageForm`, which serializes as the same `type:"modal"` wire). The submit reports the wire element ordinal, so the adapter keeps the element-to-button map and drops a landing on decoration; the carrier's per-button callbacks are not used because they miscount once elements precede a button. Message submits map `0/1` to `Button1/2`; modal submits map `0/1` to `Upper/Lower` (inverted against the contract enum). The carrier copies the form on send, so the adapter disposes its instance immediately, the chain is disposed after the send, and the handle tracks liveness only — **no update**. A form nobody answers keeps its callback state until process end. The view's `NativeView` must be an Endstone `Player`. Verified end to end by the delivery smoke (element order, a dead handle in every callback, exactly one refused update, `Button2`, `Upper`, cancel-as-close) | Available: action forms over the loader's `ll::form::SimpleForm` — message forms are a two-button simple form and modals the native `ModalForm`. Elements go in order (header/label/divider/button); the adapter keeps the element-to-button map because the wire reports the element ordinal and a click on decoration is dropped. `Show*` returns an `IFormHandle`: all three kinds support update, `TryUpdate` re-sends the same content under a new id, and the response marks the handle dead before the callback, so a handler sees `IsLive = false`. A close collapses to `onClose` (or the definition's handler) with its reason dropped; an icon is always sent as an `image.type = path`. The view's `NativeView` must be a carrier `Player`/`ServerPlayer`. Verified end to end by the delivery smoke, including an update answered on the update's own form id. A form nobody answers keeps its callback state and handle until process end — the carrier has no player-leave cleanup | Available: action forms over the projected `ModalFormRequestPacket` + `Player.sendNetworkPacket`, message forms as a two-button `type:"modal"` and modals the same shape; the response rides the binding shim's `ServerNetworkHandler::handle(ModalFormResponsePacket)` hook (package `Hosihikari.Extension.UI.Bedrock`, shipped beside the carrier payload). Elements go in order and the adapter keeps the element-to-button map, dropping a landing on decoration. `Show*` returns an `IFormHandle` marked dead and removed before the callback; a close collapses to the action call's `onClose` or the definition's handler (message/modal), message submits map `true/false` to `Button1/2`, modal submits to `Upper/Lower`. The view's `NativeView` must carry the Bedrock player from the command adapter. **No update** (`SupportsUpdate = false`), because the carrier keeps no form-side state; a form nobody answers keeps its callback state until process end. Verified locally by the self-hosted UI smoke (element order, dead handle, `Button2`, `Upper`, cancel-as-close, one `NO-PLAYER` console leg) |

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

An unavailable capability throws `CarrierCapabilityUnavailableException` from its entry point
and reports `IsAvailable = false`; it never degrades silently.
