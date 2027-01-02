using System.Numerics;
using System.Text.Json;
using Hosihikari.Extension.Abstractions;
using ContractBlockCook = Hosihikari.Extension.Event.BlockCookEvent;
using ContractBlockExplode = Hosihikari.Extension.Event.BlockExplodeEvent;
using ContractBlockFace = Hosihikari.Extension.Event.BlockFace;
using ContractBlockPistonExtend = Hosihikari.Extension.Event.BlockPistonExtendEvent;
using ContractBlockPistonRetract = Hosihikari.Extension.Event.BlockPistonRetractEvent;
using ContractChunkLoad = Hosihikari.Extension.Event.ChunkLoadEvent;
using ContractChunkUnload = Hosihikari.Extension.Event.ChunkUnloadEvent;
using ContractEntityExplode = Hosihikari.Extension.Event.EntityExplodeEvent;
using ContractEntityKnockback = Hosihikari.Extension.Event.EntityKnockbackEvent;
using ContractEntityRemove = Hosihikari.Extension.Event.EntityRemoveEvent;
using ContractEntitySpawn = Hosihikari.Extension.Event.EntitySpawnEvent;
using ContractEntityTeleport = Hosihikari.Extension.Event.EntityTeleportEvent;
using ContractLeavesDecay = Hosihikari.Extension.Event.LeavesDecayEvent;
using ContractThunderChange = Hosihikari.Extension.Event.ThunderChangeEvent;
using ContractWeatherChange = Hosihikari.Extension.Event.WeatherChangeEvent;

namespace Hosihikari.Extension.Event.LeviLamina;

/// <summary>Turns the LeviLamina native entity hook records into bus contract events.</summary>
/// <remarks>
/// The shim calls back before the hooked removal or explosion entry point with borrowed actor,
/// string and position data. The service maps each record kind onto its contract, publishes it,
/// and writes a handler's cancel decision back so the shim skips the native action where
/// supported; removal is observation-only and ignores the flag. Knockback records publish
/// <c>EntityKnockbackEvent</c> with their source and vector snapshot; teleport records publish
/// <c>EntityTeleportEvent</c> and a replacement destination is written back for the shim to
/// apply. Cook, piston and leaves-decay records publish their block contracts; the piston
/// direction is already a contract face value. Chunk load/unload records publish their
/// observation-only chunk contracts from the x/z coordinates, and weather/thunder records publish
/// their cancellable world contracts from the state flag and write cancellation back. Unknown
/// kinds are logged and ignored. Every
/// failure is logged and swallowed with the cancel decision reset to allow, so no exception
/// crosses the native boundary.
/// </remarks>
internal sealed class LeviLaminaEntityService
{
    private readonly ILeviLaminaEntityBridge _bridge;
    private readonly IEventBus _bus;
    private readonly Action<string> _log;
    private readonly Lock _gate = new();
    private int _running;
    private int _stopped;

    internal LeviLaminaEntityService(
        ILeviLaminaEntityBridge bridge,
        IEventBus bus,
        Action<string> log
    )
    {
        ArgumentNullException.ThrowIfNull(bridge);
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(log);
        _bridge = bridge;
        _bus = bus;
        _log = log;
    }

    /// <summary>Installs the native entity hooks.</summary>
    /// <exception cref="InvalidOperationException">
    /// The hooks could not be installed, or the service has already stopped.
    /// </exception>
    internal void Start()
    {
        lock (_gate)
        {
            if (Volatile.Read(ref _stopped) != 0)
            {
                throw new InvalidOperationException("The entity event service has been stopped.");
            }

            if (Interlocked.Exchange(ref _running, 1) == 1)
            {
                throw new InvalidOperationException(
                    "The entity event service is already started."
                );
            }
        }

        var result = _bridge.Attach(OnRecord);
        if (result != 0)
        {
            Volatile.Write(ref _running, 0);
            throw new InvalidOperationException(
                $"The LeviLamina entity bridge could not be attached: {_bridge.LastError() ?? result.ToString()}."
            );
        }
    }

    /// <summary>Removes the native entity hooks; idempotent.</summary>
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

    private void OnRecord(LeviLaminaEntityRecord record)
    {
        if (Volatile.Read(ref _running) == 0 || Volatile.Read(ref _stopped) != 0)
        {
            return;
        }

        record.Cancel = false;
        try
        {
            switch ((LeviLaminaEntityKind)record.Kind)
            {
                case LeviLaminaEntityKind.EntitySpawn:
                    PublishSpawn(record);
                    break;
                case LeviLaminaEntityKind.EntityRemove:
                    PublishRemove(record);
                    break;
                case LeviLaminaEntityKind.EntityExplode:
                    PublishExplode(record);
                    break;
                case LeviLaminaEntityKind.BlockExplode:
                    PublishBlockExplode(record);
                    break;
                case LeviLaminaEntityKind.EntityKnockback:
                    PublishKnockback(record);
                    break;
                case LeviLaminaEntityKind.EntityTeleport:
                    PublishTeleport(record);
                    break;
                case LeviLaminaEntityKind.BlockCook:
                    PublishBlockCook(record);
                    break;
                case LeviLaminaEntityKind.BlockPistonExtend:
                    PublishBlockPistonExtend(record);
                    break;
                case LeviLaminaEntityKind.BlockPistonRetract:
                    PublishBlockPistonRetract(record);
                    break;
                case LeviLaminaEntityKind.LeavesDecay:
                    PublishLeavesDecay(record);
                    break;
                case LeviLaminaEntityKind.ChunkLoad:
                    PublishChunkLoad(record);
                    break;
                case LeviLaminaEntityKind.ChunkUnload:
                    PublishChunkUnload(record);
                    break;
                case LeviLaminaEntityKind.WeatherChange:
                    PublishWeatherChange(record);
                    break;
                case LeviLaminaEntityKind.ThunderChange:
                    PublishThunderChange(record);
                    break;
                default:
                    _log($"An unknown LeviLamina entity event kind was received: {record.Kind}.");
                    break;
            }
        }
        catch (Exception exception)
        {
            _log($"A LeviLamina entity callback threw: {exception}");
            record.Cancel = false;
        }
    }

    private void PublishSpawn(LeviLaminaEntityRecord record)
    {
        var contract = new ContractEntitySpawn(
            record.EntityType,
            record.EntityId,
            record.World,
            record.X,
            record.Y,
            record.Z
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private void PublishRemove(LeviLaminaEntityRecord record) =>
        _bus.Publish(
            new ContractEntityRemove(
                record.EntityType,
                record.EntityId,
                record.World,
                record.X,
                record.Y,
                record.Z
            )
        );

    private void PublishExplode(LeviLaminaEntityRecord record)
    {
        var contract = new ContractEntityExplode(
            record.EntityType,
            record.EntityId,
            record.World,
            record.X,
            record.Y,
            record.Z
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private void PublishBlockExplode(LeviLaminaEntityRecord record)
    {
        var contract = new ContractBlockExplode(
            record.World,
            record.X,
            record.Y,
            record.Z,
            record.BlockType,
            ReadBlockStates(record.BlockStates)
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private void PublishKnockback(LeviLaminaEntityRecord record)
    {
        var contract = new ContractEntityKnockback(
            record.EntityType,
            record.EntityId,
            record.World,
            record.X,
            record.Y,
            record.Z,
            record.SourceEntityType,
            record.SourceEntityId,
            new Vector3(record.KnockbackX, record.KnockbackY, record.KnockbackZ)
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private void PublishTeleport(LeviLaminaEntityRecord record)
    {
        var from = new PlayerLocation(
            record.World,
            record.FromX,
            record.FromY,
            record.FromZ,
            record.FromYaw,
            record.FromPitch
        );
        var to = new PlayerLocation(
            record.World,
            record.ToX,
            record.ToY,
            record.ToZ,
            record.ToYaw,
            record.ToPitch
        );
        var contract = new ContractEntityTeleport(
            record.EntityType,
            record.EntityId,
            from,
            to
        );
        _bus.Publish(contract);
        if (!ReferenceEquals(contract.To, to))
        {
            record.ToX = contract.To.X;
            record.ToY = contract.To.Y;
            record.ToZ = contract.To.Z;
            record.ToYaw = contract.To.Yaw;
            record.ToPitch = contract.To.Pitch;
        }

        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private void PublishBlockCook(LeviLaminaEntityRecord record)
    {
        var contract = new ContractBlockCook(
            record.World,
            record.X,
            record.Y,
            record.Z,
            record.BlockType,
            ReadBlockStates(record.BlockStates),
            record.SourceItemType,
            record.SourceAmount,
            record.ResultItemType,
            record.ResultAmount
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private void PublishBlockPistonExtend(LeviLaminaEntityRecord record)
    {
        var contract = new ContractBlockPistonExtend(
            record.World,
            record.X,
            record.Y,
            record.Z,
            record.BlockType,
            MapFace(record.Direction),
            ReadBlockStates(record.BlockStates)
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private void PublishBlockPistonRetract(LeviLaminaEntityRecord record)
    {
        var contract = new ContractBlockPistonRetract(
            record.World,
            record.X,
            record.Y,
            record.Z,
            record.BlockType,
            MapFace(record.Direction),
            ReadBlockStates(record.BlockStates)
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private void PublishLeavesDecay(LeviLaminaEntityRecord record)
    {
        var contract = new ContractLeavesDecay(
            record.World,
            record.X,
            record.Y,
            record.Z,
            record.BlockType,
            ReadBlockStates(record.BlockStates)
        );
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private void PublishChunkLoad(LeviLaminaEntityRecord record) =>
        _bus.Publish(new ContractChunkLoad(record.World, record.X, record.Z));

    private void PublishChunkUnload(LeviLaminaEntityRecord record) =>
        _bus.Publish(new ContractChunkUnload(record.World, record.X, record.Z));

    private void PublishWeatherChange(LeviLaminaEntityRecord record)
    {
        var contract = new ContractWeatherChange(record.World, record.State != 0);
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private void PublishThunderChange(LeviLaminaEntityRecord record)
    {
        var contract = new ContractThunderChange(record.World, record.State != 0);
        _bus.Publish(contract);
        if (contract.IsCancelled)
        {
            record.Cancel = true;
        }
    }

    private static ContractBlockFace MapFace(int face) =>
        face is >= -1 and <= 5 ? (ContractBlockFace)face : ContractBlockFace.Unknown;

    private IReadOnlyDictionary<string, object>? ReadBlockStates(string? json)
    {
        if (string.IsNullOrEmpty(json) || json == "{}")
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                _log("A LeviLamina block state payload was not a JSON object.");
                return null;
            }

            var parsed = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                switch (property.Value.ValueKind)
                {
                    case JsonValueKind.True:
                        parsed[property.Name] = true;
                        break;
                    case JsonValueKind.False:
                        parsed[property.Name] = false;
                        break;
                    case JsonValueKind.String:
                        parsed[property.Name] = property.Value.GetString() ?? string.Empty;
                        break;
                    case JsonValueKind.Number when property.Value.TryGetInt32(out var number):
                        parsed[property.Name] = number;
                        break;
                    default:
                        _log(
                            $"A LeviLamina block state value for {property.Name} could not be parsed."
                        );
                        return null;
                }
            }

            return parsed;
        }
        catch (JsonException exception)
        {
            _log($"A LeviLamina block state payload could not be parsed: {exception.Message}");
            return null;
        }
    }
}
