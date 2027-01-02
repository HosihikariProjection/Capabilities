using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Hosihikari.Binding.Bedrock.Interop;

namespace Hosihikari.Extension.Event.Bedrock;

/// <summary>The shim's event exports over the library loaded for this assembly.</summary>
/// <remarks>
/// The shim carries the binding table too, so <see cref="NativeMethods.Load"/> runs first. The
/// library stays loaded for the process: hooks jump into it and must never outlive it. The
/// reverse entry decodes the native record, hands it to the service sink, and writes the chosen
/// action (and rewrite bytes) back into the native record. Every failure inside the entry is
/// logged and leaves the action at allow; no managed exception crosses into the game.
/// <para>
/// Version 2 appends the block, interaction, command, death and item fields after the 96-byte
/// version 1 prefix. A version 1 shim is still accepted for join/leave/chat; the appended fields
/// stay at their defaults and kinds 3-9 never arrive from it.
/// </para>
/// <para>
/// Version 3 appends the interaction's block face and clicked position after the version 2
/// record. A version 2 shim is still accepted; interaction face stays <c>-1</c> (unknown) and the
/// clicked position stays absent.
/// </para>
/// <para>
/// Version 4 appends the block-place replaced and against block snapshots after the version 3
/// record. A version 3 shim is still accepted; the place event carries no adjacent snapshots.
/// </para>
/// <para>
/// Version 5 appends the death event's killer entity attribution and the player death message
/// with its JSON parameter array after the version 4 record. A version 4 shim is still accepted;
/// the death event carries no killer entity type/id and no death message.
/// </para>
/// <para>
/// Version 6 appends the drop/pickup item metadata and slot hint after the version 5 record. A
/// version 5 shim is still accepted; drop and pickup carry no metadata and the slot stays
/// <c>-1</c>.
/// </para>
/// <para>
/// Version 7 appends the entity unique id after the version 6 record for entity spawn, remove
/// and explosion kinds (10-13). Older shims keep writing version 6 records for the older kinds;
/// the new kinds require version 7 and the 496-byte record.
/// </para>
/// <para>
/// Version 8 appends the knockback source/vector and teleport from/to fields after the version 7
/// record for knockback and teleport kinds (14-15). Older shims keep writing their earlier
/// versions for the older kinds; the new kinds require version 8 and the 576-byte record.
/// </para>
/// <para>
/// Version 9 appends the cook item snapshots and piston direction after the version 8 record for
/// cook, piston and leaves-decay kinds (16-19). Older shims keep writing their earlier versions
/// for the older kinds; the new kinds require version 9 and the 624-byte record.
/// </para>
/// <para>
/// Version 10 appends the world-event state after the version 9 record for chunk, weather,
/// thunder, server-command and server-load kinds (20-25). Older shims keep writing their earlier
/// versions for the older kinds; the new kinds require version 10 and the 632-byte record.
/// </para>
/// </remarks>
internal sealed unsafe class BedrockEventBridge : IBedrockEventBridge
{
    /// <summary>The shim file name, beside the carrier package.</summary>
    internal const string ShimFileName = "Hosihikari.Binding.Bedrock.Shim.dll";

    private const string AttachExport = "hosihikari_bedrock_event_attach";
    private const string DetachExport = "hosihikari_bedrock_event_detach";
    private const string LastErrorExport = "hosihikari_bedrock_event_last_error";

    private const uint EventVersion = 10;
    private const uint Version1Size = 96;
    private const uint Version2Size = 280;
    private const uint Version3Size = 304;
    private const uint Version4Size = 392;
    private const uint Version5Size = 448;
    private const uint Version6Size = 488;
    private const uint Version7Size = 496;
    private const uint Version8Size = 576;
    private const uint Version9Size = 624;
    private const uint Version10Size = 632;

    private readonly nint _library;
    private readonly Action<string> _log;
    private readonly delegate* unmanaged[Cdecl]<nint, nint, int> _attach;
    private readonly delegate* unmanaged[Cdecl]<void> _detach;
    private readonly delegate* unmanaged[Cdecl]<nint> _lastError;

    private Action<BedrockEvent>? _sink;
    private GCHandle _handle;

    internal BedrockEventBridge(string shimPath, Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(log);
        NativeMethods.Load(shimPath);
        _library = NativeLibrary.Load(shimPath);
        try
        {
            _attach = (delegate* unmanaged[Cdecl]<nint, nint, int>)
                NativeLibrary.GetExport(_library, AttachExport);
            _detach = (delegate* unmanaged[Cdecl]<void>)
                NativeLibrary.GetExport(_library, DetachExport);
            _lastError = (delegate* unmanaged[Cdecl]<nint>)
                NativeLibrary.GetExport(_library, LastErrorExport);
        }
        catch
        {
            NativeLibrary.Free(_library);
            throw;
        }

        _log = log;
    }

    public int Attach(Action<BedrockEvent> sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        if (_handle.IsAllocated)
        {
            throw new InvalidOperationException("The event bridge is already attached.");
        }

        _sink = sink;
        _handle = GCHandle.Alloc(this);
        var result = _attach(
            (nint)(delegate* unmanaged[Cdecl]<nint, NativeEvent*, void>)&OnEvent,
            GCHandle.ToIntPtr(_handle)
        );
        if (result != 0)
        {
            _sink = null;
            _handle.Free();
        }

        return result;
    }

    public void Detach()
    {
        if (!_handle.IsAllocated)
        {
            return;
        }

        // The shim drains in-flight callbacks before returning, so the sink and handle stay
        // valid until after this call.
        _detach();
        _sink = null;
        _handle.Free();
    }

    public string? LastError()
    {
        var pointer = _lastError();
        return pointer == 0 ? null : Marshal.PtrToStringUTF8(pointer);
    }

    /// <summary>The shim next to this assembly, where the carrier package places it.</summary>
    internal static string DefaultPath
    {
        get
        {
            var directory = System.IO.Path.GetDirectoryName(
                typeof(BedrockEventBridge).Assembly.Location
            );
            if (string.IsNullOrEmpty(directory))
            {
                throw new InvalidOperationException("The carrier package directory is unknown.");
            }

            return System.IO.Path.Combine(directory, ShimFileName);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnEvent(nint userData, NativeEvent* native)
    {
        BedrockEventBridge? bridge;
        try
        {
            bridge = userData == 0 ? null : GCHandle.FromIntPtr(userData).Target as BedrockEventBridge;
        }
        catch
        {
            return;
        }

        bridge?.Dispatch(native);
    }

    private void Dispatch(NativeEvent* native)
    {
        if (native == null)
        {
            return;
        }

        // The shim initializes the action to allow; the entry owns the write-back from here.
        native->Action = (int)BedrockEventAction.Allow;
        native->RewriteSize = 0;
        try
        {
            if (native->Size < Version1Size || native->Version < 1 || native->Version > EventVersion)
            {
                return;
            }

            var hasAppended = native->Version >= 2;
            if (hasAppended && native->Size < Version2Size)
            {
                return;
            }

            var hasInteractionGeometry = native->Version >= 3;
            if (hasInteractionGeometry && native->Size < Version3Size)
            {
                return;
            }

            var hasPlaceSnapshots = native->Version >= 4;
            if (hasPlaceSnapshots && native->Size < Version4Size)
            {
                return;
            }

            var hasDeathPayload = native->Version >= 5;
            if (hasDeathPayload && native->Size < Version5Size)
            {
                return;
            }

            var hasItemMeta = native->Version >= 6;
            if (hasItemMeta && native->Size < Version6Size)
            {
                return;
            }

            var hasEntityId = native->Version >= 7;
            if (hasEntityId && native->Size < Version7Size)
            {
                return;
            }

            var hasActionTail = native->Version >= 8;
            if (hasActionTail && native->Size < Version8Size)
            {
                return;
            }

            var hasBlockEventTail = native->Version >= 9;
            if (hasBlockEventTail && native->Size < Version9Size)
            {
                return;
            }

            var hasWorldTail = native->Version >= 10;
            if (hasWorldTail && native->Size < Version10Size)
            {
                return;
            }

            var sink = _sink;
            if (sink is null)
            {
                return;
            }

            var kind = (BedrockEventKind)native->Kind;
            var isEntityEvent =
                kind
                is BedrockEventKind.EntitySpawn
                    or BedrockEventKind.EntityRemove
                    or BedrockEventKind.EntityExplode
                    or BedrockEventKind.BlockExplode;
            if (isEntityEvent && !hasEntityId)
            {
                return;
            }

            var isActionEvent =
                kind is BedrockEventKind.EntityKnockback or BedrockEventKind.EntityTeleport;
            if (isActionEvent && !hasActionTail)
            {
                return;
            }

            var isBlockEvent =
                kind
                is BedrockEventKind.BlockCook
                    or BedrockEventKind.BlockPistonExtend
                    or BedrockEventKind.BlockPistonRetract
                    or BedrockEventKind.LeavesDecay;
            if (isBlockEvent && !hasBlockEventTail)
            {
                return;
            }

            var isWorldEvent =
                kind
                is BedrockEventKind.ChunkLoad
                    or BedrockEventKind.ChunkUnload
                    or BedrockEventKind.WeatherChange
                    or BedrockEventKind.ThunderChange
                    or BedrockEventKind.ServerCommand
                    or BedrockEventKind.ServerLoad;
            if (isWorldEvent && !hasWorldTail)
            {
                return;
            }

            var isChat = kind == BedrockEventKind.Chat;
            var isCommand =
                kind is BedrockEventKind.PlayerCommand or BedrockEventKind.ServerCommand;
            var rewriteCapacity =
                (isChat || isCommand) && native->Rewrite != 0
                    ? (
                        native->RewriteCapacity > int.MaxValue
                            ? int.MaxValue
                            : (int)native->RewriteCapacity
                    )
                    : 0;
            var message = isChat ? Decode(native->Message) : string.Empty;

            var killer = (nint)0;
            var killerName = string.Empty;
            var killerXuid = string.Empty;
            var world = string.Empty;
            var x = 0;
            var y = 0;
            var z = 0;
            var blockType = string.Empty;
            var blockStates = string.Empty;
            var itemType = string.Empty;
            var amount = 0;
            var itemData = 0;
            var itemSlot = -1;
            var itemDisplayName = string.Empty;
            var itemLore = string.Empty;
            var hasBlock = false;
            var interactAction = 0;
            var face = -1;
            var hasClickedPosition = false;
            var clickedX = 0f;
            var clickedY = 0f;
            var clickedZ = 0f;
            var isPlayer = false;
            var entityType = string.Empty;
            var entityId = 0L;
            var damageType = string.Empty;
            var command = string.Empty;
            var replacedX = 0;
            var replacedY = 0;
            var replacedZ = 0;
            var replacedBlockType = string.Empty;
            var replacedBlockStates = string.Empty;
            var againstX = 0;
            var againstY = 0;
            var againstZ = 0;
            var againstBlockType = string.Empty;
            var againstBlockStates = string.Empty;
            var killerEntityId = 0L;
            var killerEntityType = string.Empty;
            var deathMessage = string.Empty;
            var deathMessageParameters = string.Empty;
            var sourceEntityId = 0L;
            var sourceEntityType = string.Empty;
            var knockbackX = 0f;
            var knockbackY = 0f;
            var knockbackZ = 0f;
            var fromX = 0f;
            var fromY = 0f;
            var fromZ = 0f;
            var fromYaw = 0f;
            var fromPitch = 0f;
            var toX = 0f;
            var toY = 0f;
            var toZ = 0f;
            var toYaw = 0f;
            var toPitch = 0f;
            var sourceItemType = string.Empty;
            var resultItemType = string.Empty;
            var direction = -1;
            var sourceAmount = 0;
            var resultAmount = 0;
            var state = 0;
            if (hasAppended)
            {
                switch (kind)
                {
                    case BedrockEventKind.BlockBreak:
                    case BedrockEventKind.BlockPlace:
                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        blockType = Decode(native->BlockType);
                        blockStates = Decode(native->BlockStates);
                        // The shim fills item_type for the held item in newer builds; older
                        // shims leave it empty.
                        itemType = Decode(native->ItemType);
                        if (kind == BedrockEventKind.BlockPlace && hasPlaceSnapshots)
                        {
                            replacedX = native->ReplacedX;
                            replacedY = native->ReplacedY;
                            replacedZ = native->ReplacedZ;
                            replacedBlockType = Decode(native->ReplacedBlockType);
                            replacedBlockStates = Decode(native->ReplacedBlockStates);
                            againstX = native->AgainstX;
                            againstY = native->AgainstY;
                            againstZ = native->AgainstZ;
                            againstBlockType = Decode(native->AgainstBlockType);
                            againstBlockStates = Decode(native->AgainstBlockStates);
                        }

                        break;
                    case BedrockEventKind.PlayerInteract:
                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        hasBlock = native->HasBlock != 0;
                        interactAction = native->InteractAction;
                        // The shim fills item_type for the held item (empty when none); older
                        // shims leave it empty.
                        itemType = Decode(native->ItemType);
                        if (hasInteractionGeometry)
                        {
                            face = native->Face;
                            hasClickedPosition = native->HasClickedPosition != 0;
                            clickedX = native->ClickedX;
                            clickedY = native->ClickedY;
                            clickedZ = native->ClickedZ;
                        }

                        if (hasBlock)
                        {
                            blockType = Decode(native->BlockType);
                            blockStates = Decode(native->BlockStates);
                        }

                        break;
                    case BedrockEventKind.PlayerCommand:
                        command = Decode(native->Command);
                        break;
                    case BedrockEventKind.EntityDeath:
                        killer = native->Killer;
                        if (killer != 0)
                        {
                            killerName = Decode(native->KillerName);
                            killerXuid = Decode(native->KillerXuid);
                        }

                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        isPlayer = native->IsPlayer != 0;
                        entityType = Decode(native->EntityType);
                        damageType = Decode(native->DamageType);
                        if (hasDeathPayload)
                        {
                            killerEntityId = native->KillerEntityId;
                            killerEntityType = Decode(native->KillerEntityType);
                            deathMessage = Decode(native->DeathMessage);
                            deathMessageParameters = Decode(native->DeathMessageParameters);
                        }

                        break;
                    case BedrockEventKind.PlayerDropItem:
                    case BedrockEventKind.PlayerPickupItem:
                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        itemType = Decode(native->ItemType);
                        amount = native->Amount;
                        if (hasItemMeta)
                        {
                            itemData = native->ItemData;
                            itemSlot = kind == BedrockEventKind.PlayerPickupItem
                                ? native->ItemSlot
                                : -1;
                            itemDisplayName = Decode(native->ItemDisplayName);
                            itemLore = Decode(native->ItemLore);
                        }

                        break;
                    case BedrockEventKind.EntitySpawn:
                    case BedrockEventKind.EntityRemove:
                    case BedrockEventKind.EntityExplode:
                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        entityType = Decode(native->EntityType);
                        entityId = native->EntityId;
                        break;
                    case BedrockEventKind.BlockExplode:
                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        blockType = Decode(native->BlockType);
                        blockStates = Decode(native->BlockStates);
                        entityId = native->EntityId;
                        break;
                    case BedrockEventKind.EntityKnockback:
                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        entityType = Decode(native->EntityType);
                        entityId = native->EntityId;
                        sourceEntityId = native->SourceEntityId;
                        sourceEntityType = Decode(native->SourceEntityType);
                        knockbackX = native->KnockbackX;
                        knockbackY = native->KnockbackY;
                        knockbackZ = native->KnockbackZ;
                        break;
                    case BedrockEventKind.EntityTeleport:
                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        entityType = Decode(native->EntityType);
                        entityId = native->EntityId;
                        fromX = native->FromX;
                        fromY = native->FromY;
                        fromZ = native->FromZ;
                        fromYaw = native->FromYaw;
                        fromPitch = native->FromPitch;
                        toX = native->ToX;
                        toY = native->ToY;
                        toZ = native->ToZ;
                        toYaw = native->ToYaw;
                        toPitch = native->ToPitch;
                        break;
                    case BedrockEventKind.BlockCook:
                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        blockType = Decode(native->BlockType);
                        blockStates = Decode(native->BlockStates);
                        sourceItemType = Decode(native->SourceItemType);
                        resultItemType = Decode(native->ResultItemType);
                        sourceAmount = native->SourceAmount;
                        resultAmount = native->ResultAmount;
                        break;
                    case BedrockEventKind.BlockPistonExtend:
                    case BedrockEventKind.BlockPistonRetract:
                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        blockType = Decode(native->BlockType);
                        blockStates = Decode(native->BlockStates);
                        direction = native->Direction;
                        break;
                    case BedrockEventKind.LeavesDecay:
                        world = Decode(native->World);
                        x = native->X;
                        y = native->Y;
                        z = native->Z;
                        blockType = Decode(native->BlockType);
                        blockStates = Decode(native->BlockStates);
                        break;
                    case BedrockEventKind.ChunkLoad:
                    case BedrockEventKind.ChunkUnload:
                        world = Decode(native->World);
                        x = native->X;
                        z = native->Z;
                        break;
                    case BedrockEventKind.WeatherChange:
                    case BedrockEventKind.ThunderChange:
                        world = Decode(native->World);
                        state = native->State;
                        break;
                    case BedrockEventKind.ServerCommand:
                        command = Decode(native->Command);
                        break;
                    case BedrockEventKind.ServerLoad:
                        break;
                }
            }

            var decoded = new BedrockEvent
            {
                Kind = kind,
                Player = native->Player,
                Name = Decode(native->Name),
                Xuid = Decode(native->Xuid),
                Message = message,
                RewriteCapacity = rewriteCapacity,
                Killer = killer,
                KillerName = killerName,
                KillerXuid = killerXuid,
                World = world,
                X = x,
                Y = y,
                Z = z,
                BlockType = blockType,
                BlockStates = blockStates,
                SourceItemType = sourceItemType,
                ResultItemType = resultItemType,
                Direction = direction,
                SourceAmount = sourceAmount,
                ResultAmount = resultAmount,
                State = state,
                ItemType = itemType,
                Amount = amount,
                ItemData = itemData,
                ItemSlot = itemSlot,
                ItemDisplayName = itemDisplayName,
                ItemLore = itemLore,
                HasBlock = hasBlock,
                InteractAction = interactAction,
                Face = face,
                HasClickedPosition = hasClickedPosition,
                ClickedX = clickedX,
                ClickedY = clickedY,
                ClickedZ = clickedZ,
                IsPlayer = isPlayer,
                EntityType = entityType,
                EntityId = entityId,
                SourceEntityId = sourceEntityId,
                SourceEntityType = sourceEntityType,
                KnockbackX = knockbackX,
                KnockbackY = knockbackY,
                KnockbackZ = knockbackZ,
                FromX = fromX,
                FromY = fromY,
                FromZ = fromZ,
                FromYaw = fromYaw,
                FromPitch = fromPitch,
                ToX = toX,
                ToY = toY,
                ToZ = toZ,
                ToYaw = toYaw,
                ToPitch = toPitch,
                DamageType = damageType,
                KillerEntityId = killerEntityId,
                KillerEntityType = killerEntityType,
                DeathMessage = deathMessage,
                DeathMessageParameters = deathMessageParameters,
                Command = command,
                ReplacedX = replacedX,
                ReplacedY = replacedY,
                ReplacedZ = replacedZ,
                ReplacedBlockType = replacedBlockType,
                ReplacedBlockStates = replacedBlockStates,
                AgainstX = againstX,
                AgainstY = againstY,
                AgainstZ = againstZ,
                AgainstBlockType = againstBlockType,
                AgainstBlockStates = againstBlockStates,
            };
            sink(decoded);

            var supportsCancel =
                kind
                is BedrockEventKind.Chat
                    or BedrockEventKind.BlockBreak
                    or BedrockEventKind.BlockPlace
                    or BedrockEventKind.PlayerInteract
                    or BedrockEventKind.PlayerCommand
                    or BedrockEventKind.PlayerDropItem
                    or BedrockEventKind.PlayerPickupItem
                    or BedrockEventKind.EntitySpawn
                    or BedrockEventKind.EntityExplode
                    or BedrockEventKind.BlockExplode
                    or BedrockEventKind.EntityKnockback
                    or BedrockEventKind.EntityTeleport
                    or BedrockEventKind.BlockCook
                    or BedrockEventKind.BlockPistonExtend
                    or BedrockEventKind.BlockPistonRetract
                    or BedrockEventKind.LeavesDecay
                    or BedrockEventKind.WeatherChange
                    or BedrockEventKind.ThunderChange
                    or BedrockEventKind.ServerCommand;
            if (kind == BedrockEventKind.EntityTeleport)
            {
                native->ToX = decoded.ToX;
                native->ToY = decoded.ToY;
                native->ToZ = decoded.ToZ;
                native->ToYaw = decoded.ToYaw;
                native->ToPitch = decoded.ToPitch;
            }

            if (supportsCancel && decoded.Cancelled)
            {
                native->Action = (int)BedrockEventAction.Cancel;
                return;
            }

            if (!isChat && !isCommand)
            {
                return;
            }

            var rewritten = isChat ? decoded.RewrittenMessage : decoded.RewrittenCommand;
            if (rewritten is null)
            {
                return;
            }

            if (native->Rewrite == 0 || native->RewriteCapacity == 0)
            {
                _log(
                    $"A {(isChat ? "chat" : "command")} rewrite was refused: the shim supplied no rewrite buffer."
                );
                return;
            }

            var count = Encoding.UTF8.GetByteCount(rewritten);
            if (count == 0 || (nuint)count > native->RewriteCapacity)
            {
                _log(
                    $"A {(isChat ? "chat" : "command")} rewrite of {count} bytes was refused (capacity {native->RewriteCapacity}); the original {(isChat ? "message" : "command")} is kept."
                );
                return;
            }

            var written = Encoding.UTF8.GetBytes(
                rewritten,
                new Span<byte>((void*)native->Rewrite, count)
            );
            native->RewriteSize = (nuint)written;
            native->Action = (int)BedrockEventAction.Rewrite;
        }
        catch (Exception exception)
        {
            native->Action = (int)BedrockEventAction.Allow;
            native->RewriteSize = 0;
            _log($"A player event callback threw: {exception}");
        }
    }

    private static string Decode(NativeStringView view)
    {
        if (view.Data == 0 || view.Size == 0 || view.Size > int.MaxValue)
        {
            return string.Empty;
        }

        return Marshal.PtrToStringUTF8(view.Data, (int)view.Size) ?? string.Empty;
    }
}

/// <summary>One string view in the shim's event record.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeStringView
{
    public nint Data;
    public nuint Size;
}

/// <summary>The shim's event record, mirroring <c>HosihikariEvent</c> in <c>event_bridge.h</c>.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeEvent
{
    // Version 1 prefix (96 bytes). Fields keep their version 1 offsets and meaning.
    public uint Size;
    public uint Version;
    public int Kind;
    public int Action;
    public nint Player;
    public NativeStringView Name;
    public NativeStringView Xuid;
    public NativeStringView Message;
    public nint Rewrite;
    public nuint RewriteCapacity;
    public nuint RewriteSize;

    // Version 2 additions, in declaration order at the tail of the version 1 record.
    public nint Killer;
    public NativeStringView KillerName;
    public NativeStringView KillerXuid;
    public NativeStringView World;
    public int X;
    public int Y;
    public int Z;
    public NativeStringView BlockType;
    public NativeStringView BlockStates;
    public NativeStringView ItemType;
    public int Amount;
    public int HasBlock;
    public int InteractAction;
    public int IsPlayer;
    public NativeStringView EntityType;
    public NativeStringView DamageType;
    public NativeStringView Command;

    // Version 3 additions, in declaration order at the tail of the version 2 record.
    public int Face;
    public int HasClickedPosition;
    public float ClickedX;
    public float ClickedY;
    public float ClickedZ;

    // Version 4 additions, in declaration order at the tail of the version 3 record.
    public int ReplacedX;
    public int ReplacedY;
    public int ReplacedZ;
    public NativeStringView ReplacedBlockType;
    public NativeStringView ReplacedBlockStates;
    public int AgainstX;
    public int AgainstY;
    public int AgainstZ;
    public NativeStringView AgainstBlockType;
    public NativeStringView AgainstBlockStates;

    // Version 5 additions, in declaration order at the tail of the version 4 record.
    public long KillerEntityId;
    public NativeStringView KillerEntityType;
    public NativeStringView DeathMessage;
    public NativeStringView DeathMessageParameters;

    // Version 6 additions, in declaration order at the tail of the version 5 record.
    public int ItemData;
    public int ItemSlot;
    public NativeStringView ItemDisplayName;
    public NativeStringView ItemLore;

    // Version 7 addition, in declaration order at the tail of the version 6 record.
    public long EntityId;

    // Version 8 additions, in declaration order at the tail of the version 7 record.
    public long SourceEntityId;
    public NativeStringView SourceEntityType;
    public float KnockbackX;
    public float KnockbackY;
    public float KnockbackZ;
    public float FromX;
    public float FromY;
    public float FromZ;
    public float FromYaw;
    public float FromPitch;
    public float ToX;
    public float ToY;
    public float ToZ;
    public float ToYaw;
    public float ToPitch;

    // Version 9 additions, in declaration order at the tail of the version 8 record.
    public NativeStringView SourceItemType;
    public NativeStringView ResultItemType;
    public int Direction;
    public int SourceAmount;
    public int ResultAmount;
    public int Padding;

    // Version 10 addition, at offset 624 after the version 9 tail's padding (628-631 is trailing
    // padding for the 8-byte struct alignment).
    public int State;
}
