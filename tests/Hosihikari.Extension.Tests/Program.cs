using System.Collections;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Hosihikari;
using Hosihikari.Binding;
using Hosihikari.Extension.Abstractions;
using Hosihikari.Extension.Async;
using Hosihikari.Extension.Command;
using Hosihikari.Extension.Command.Bedrock;
using Hosihikari.Extension.Command.Endstone;
using Hosihikari.Extension.Command.LeviLamina;
using Hosihikari.Extension.Event;
using Hosihikari.Extension.Event.Bedrock;
using Hosihikari.Extension.Event.Endstone;
using Hosihikari.Extension.Event.LeviLamina;
using Hosihikari.Extension.Hook;
using Hosihikari.Extension.Hook.Endstone;
using Hosihikari.Extension.UI;
using Hosihikari.Extension.UI.Bedrock;
using EndstonePlayer = Hosihikari.Binding.Endstone.Player;
using EndstoneEventPublisher = Hosihikari.Extension.Event.Endstone.EventPublisherComponent;
using InteropCommandFlagValue = Hosihikari.Binding.LeviLamina.Interop.CommandFlagValue;
using InteropEndstonePlayer = Hosihikari.Binding.Endstone.Interop.endstone.Player;
using InteropPlayer = Hosihikari.Binding.Bedrock.Interop.Player;
using LeviLaminaEventPublisher = Hosihikari.Extension.Event.LeviLamina.EventPublisherComponent;

var failures = 0;

void Check(string name, bool condition)
{
    if (condition)
    {
        return;
    }

    failures++;
    Console.Error.WriteLine($"FAIL {name}");
}

bool Throws<T>(Action action)
    where T : Exception
{
    try
    {
        action();
        return false;
    }
    catch (T)
    {
        return true;
    }
    catch
    {
        return false;
    }
}

// Availability starts off in a process that carries no adapter.
Check("event starts unavailable", !EventExtension.IsAvailable);
Check("async starts unavailable", !AsyncExtension.IsAvailable);
Check("hook starts unavailable", !HookExtension.IsAvailable);
Check("ui starts unavailable", !UiExtension.IsAvailable);
Check("command starts unavailable", !CommandExtension.IsAvailable);

// The unavailable path is loud and names the capability.
Check(
    "async service throws",
    Throws<CarrierCapabilityUnavailableException>(() => _ = AsyncExtension.Service)
);
Check(
    "async post throws",
    Throws<CarrierCapabilityUnavailableException>(() => AsyncExtension.Post(() => { }))
);
Check(
    "async run throws",
    Throws<CarrierCapabilityUnavailableException>(() => AsyncExtension.RunAsync(() => { }))
);
Check(
    "hook service throws",
    Throws<CarrierCapabilityUnavailableException>(() => _ = HookExtension.Service)
);
Check(
    "hook attach throws",
    Throws<CarrierCapabilityUnavailableException>(() => HookExtension.Attach(0x1000, 0x2000))
);
Check(
    "ui service throws",
    Throws<CarrierCapabilityUnavailableException>(() => _ = UiExtension.Service)
);
Check(
    "ui show throws",
    Throws<CarrierCapabilityUnavailableException>(() =>
        UiExtension.ShowActionForm(new FakePlayer(), new ActionFormDefinition("t", "c", []))
    )
);
Check(
    "command service throws",
    Throws<CarrierCapabilityUnavailableException>(() => _ = CommandExtension.Service)
);
Check(
    "command register throws",
    Throws<CarrierCapabilityUnavailableException>(() =>
        CommandExtension.Register(new CommandDefinition("probe", "d"), _ => { })
    )
);

// The same exception type is what a carrier that lacks a named capability reports.
var unavailable = new CarrierCapabilityUnavailableException("Command", "Endstone");
Check("exception is a NotSupportedException", unavailable is NotSupportedException);
Check("exception keeps the capability", unavailable.Capability == "Command");
Check("exception keeps the carrier", unavailable.Carrier == "Endstone");
Check(
    "exception names both",
    unavailable.Message.Contains("Command") && unavailable.Message.Contains("Endstone")
);

// Event shapes: cancellation and the writable chat message are the plugin-facing contract.
var chat = new PlayerChatEvent(new FakePlayer(), "hello");
Check("chat keeps its message", chat.Message == "hello");
Check("chat starts uncancelled", !chat.IsCancelled);
chat.Message = "edited";
Check("chat message is writable", chat.Message == "edited");
chat.Cancel();
Check("chat cancels", chat.IsCancelled);
Check("chat rejects a null message", Throws<ArgumentNullException>(() => chat.Message = null!));
Check(
    "chat rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerChatEvent(null!, "m"))
);
Check(
    "chat rejects a null initial message",
    Throws<ArgumentNullException>(() => new PlayerChatEvent(new FakePlayer(), null!))
);
var chatRecipients = new List<IPlayerView> { new FakePlayer(), new MinimalPlayerView() };
var richChat = new PlayerChatEvent(new FakePlayer(), "hello", "<{0}> {1}", chatRecipients);
Check("chat keeps its format", richChat.Format == "<{0}> {1}");
richChat.Format = "[{0}] {1}";
Check("chat format is writable", richChat.Format == "[{0}] {1}");
Check("chat rejects a null format", Throws<ArgumentNullException>(() => richChat.Format = null!));
Check(
    "chat copies recipients",
    richChat.Recipients.Count == 2 && richChat.Recipients[1].Name == "Alex"
);
chatRecipients.Clear();
Check("chat recipient copy is independent", richChat.Recipients.Count == 2);
var bareChat = new PlayerChatEvent(new FakePlayer(), "m");
Check(
    "chat defaults format and recipients empty",
    bareChat.Format == string.Empty && bareChat.Recipients.Count == 0
);
var nullFormatChat = new PlayerChatEvent(new FakePlayer(), "m", null, null);
Check("chat normalizes a null format", nullFormatChat.Format == string.Empty);

var commandEvent = new PlayerCommandEvent(new FakePlayer(), "co lookup Steve");
Check("command keeps its command", commandEvent.Command == "co lookup Steve");
Check("command keeps its player", commandEvent.Player.Name == "Steve");
Check("command starts uncancelled", !commandEvent.IsCancelled);
commandEvent.Command = "co rollback Steve 1d";
Check("command is writable", commandEvent.Command == "co rollback Steve 1d");
commandEvent.Cancel();
Check("command cancels", commandEvent.IsCancelled);
Check(
    "command rejects a null command",
    Throws<ArgumentNullException>(() => commandEvent.Command = null!)
);
Check(
    "command rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerCommandEvent(null!, "co"))
);
Check(
    "command rejects a null initial command",
    Throws<ArgumentNullException>(() => new PlayerCommandEvent(new FakePlayer(), null!))
);

var mobDeath = new EntityDeathEvent(
    "minecraft:zombie",
    null,
    new FakePlayer(),
    "entity_attack",
    "minecraft:overworld",
    1,
    2,
    3
);
Check("mob death keeps its entity type", mobDeath.EntityType == "minecraft:zombie");
Check("mob death has no dead player", mobDeath.Player is null);
Check("mob death keeps its killer", mobDeath.Killer?.Name == "Steve");
Check("mob death keeps its damage type", mobDeath.DamageType == "entity_attack");
Check("mob death keeps its world", mobDeath.World == "minecraft:overworld");
Check(
    "mob death keeps its coordinates",
    mobDeath.X == 1 && mobDeath.Y == 2 && mobDeath.Z == 3
);
Check("death defaults the new payload fields", mobDeath.KillerEntityType == string.Empty
        && mobDeath.KillerEntityId == 0
        && mobDeath.DeathMessage == string.Empty
        && mobDeath.DeathMessageParameters.Count == 0
        && mobDeath.EntityId == 0
        && mobDeath.CustomName == string.Empty
        && !mobDeath.CustomNameVisible
        && mobDeath.Equipment.Count == 0
);
var deathMessageParameters = new List<string> { "Alex", "minecraft:zombie" };
var attributedDeath = new EntityDeathEvent(
    "minecraft:player",
    null,
    new FakePlayer(),
    "entity_attack",
    "Overworld",
    4,
    5,
    6,
    "minecraft:zombie",
    4242,
    "death.attack.mob",
    deathMessageParameters
);
deathMessageParameters[0] = "changed";
Check(
    "death keeps its killer entity attribution",
    attributedDeath.KillerEntityType == "minecraft:zombie"
        && attributedDeath.KillerEntityId == 4242
);
Check(
    "death keeps its death message and copies the parameters",
    attributedDeath.DeathMessage == "death.attack.mob"
        && attributedDeath.DeathMessageParameters is ["Alex", "minecraft:zombie"]
);
var nullPayloadDeath = new EntityDeathEvent(
    "minecraft:zombie",
    null,
    null,
    "fall",
    "Overworld",
    0,
    0,
    0,
    null!,
    -7,
    null!,
    null
);
Check(
    "death normalizes null payload strings",
    nullPayloadDeath.KillerEntityType == string.Empty
        && nullPayloadDeath.KillerEntityId == -7
        && nullPayloadDeath.DeathMessage == string.Empty
        && nullPayloadDeath.DeathMessageParameters.Count == 0
);
var namedDeath = new EntityDeathEvent(
    "minecraft:zombie",
    null,
    null,
    "fall",
    "Overworld",
    0,
    0,
    0,
    entityId: 987654,
    customName: "OldZombie",
    customNameVisible: true
);
Check(
    "death carries the dead actor metadata",
    namedDeath.EntityId == 987654
        && namedDeath.CustomName == "OldZombie"
        && namedDeath.CustomNameVisible
);
var equipment = new List<EntityEquipmentSnapshot>
{
    new(0, "minecraft:diamond_boots", 1),
    new(3, "minecraft:iron_helmet", 1),
};
var armoredStandDeath = new EntityDeathEvent(
    "minecraft:armor_stand",
    null,
    null,
    "",
    "Overworld",
    1,
    2,
    3,
    entityId: 42,
    customName: "Display",
    equipment: equipment
);
equipment.Clear();
Check(
    "death copies the armor-stand equipment snapshot in slot order",
    armoredStandDeath.Equipment is
    [
        { Slot: 0, ItemType: "minecraft:diamond_boots", Amount: 1 },
        { Slot: 3, ItemType: "minecraft:iron_helmet", Amount: 1 },
    ]
);
Check(
    "death normalizes a null custom name",
    new EntityDeathEvent(
        "minecraft:zombie",
        null,
        null,
        "fall",
        "Overworld",
        0,
        0,
        0,
        customName: null
    ).CustomName == string.Empty
);
var deadPlayer = new FakePlayer();
var playerDeath = new EntityDeathEvent(
    "minecraft:player",
    deadPlayer,
    null,
    "fall",
    "minecraft:the_nether",
    4,
    5,
    6
);
Check("player death keeps its player", ReferenceEquals(playerDeath.Player, deadPlayer));
Check("player death with no killer stays null", playerDeath.Killer is null);
Check(
    "player death keeps its entity type",
    playerDeath.EntityType == "minecraft:player"
);
Check(
    "death rejects a null entity type",
    Throws<ArgumentNullException>(() =>
        new EntityDeathEvent(null!, null, null, "fall", "w", 0, 0, 0)
    )
);
Check(
    "death rejects a null damage type",
    Throws<ArgumentNullException>(() =>
        new EntityDeathEvent("minecraft:zombie", null, null, null!, "w", 0, 0, 0)
    )
);
Check(
    "death rejects a null world",
    Throws<ArgumentNullException>(() =>
        new EntityDeathEvent("minecraft:zombie", null, null, "fall", null!, 0, 0, 0)
    )
);

var dropItem = new PlayerDropItemEvent(
    new FakePlayer(),
    "minecraft:overworld",
    10,
    64,
    -3,
    "minecraft:stone",
    12
);
Check("drop item keeps its player", dropItem.Player.Name == "Steve");
Check("drop item keeps its world", dropItem.World == "minecraft:overworld");
Check(
    "drop item keeps its coordinates",
    dropItem.X == 10 && dropItem.Y == 64 && dropItem.Z == -3
);
Check("drop item keeps its type", dropItem.ItemType == "minecraft:stone");
Check("drop item keeps its amount", dropItem.Amount == 12);
Check(
    "drop item defaults meta and slot",
    ReferenceEquals(dropItem.Meta, ItemMetaSnapshot.Empty) && dropItem.Slot == -1
);
Check("drop item starts uncancelled", !dropItem.IsCancelled);
dropItem.Cancel();
Check("drop item cancels", dropItem.IsCancelled);
Check(
    "drop item rejects a null player",
    Throws<ArgumentNullException>(() =>
        new PlayerDropItemEvent(null!, "w", 0, 0, 0, "minecraft:stone", 1)
    )
);
Check(
    "drop item rejects a null world",
    Throws<ArgumentNullException>(() =>
        new PlayerDropItemEvent(new FakePlayer(), null!, 0, 0, 0, "minecraft:stone", 1)
    )
);
Check(
    "drop item rejects a null item type",
    Throws<ArgumentNullException>(() =>
        new PlayerDropItemEvent(new FakePlayer(), "w", 0, 0, 0, null!, 1)
    )
);

var pickupItem = new PlayerPickupItemEvent(
    new FakePlayer(),
    "minecraft:the_end",
    -7,
    90,
    8,
    "minecraft:diamond",
    3
);
Check("pickup item keeps its player", pickupItem.Player.Name == "Steve");
Check("pickup item keeps its world", pickupItem.World == "minecraft:the_end");
Check(
    "pickup item keeps its coordinates",
    pickupItem.X == -7 && pickupItem.Y == 90 && pickupItem.Z == 8
);
Check("pickup item keeps its type", pickupItem.ItemType == "minecraft:diamond");
Check("pickup item keeps its amount", pickupItem.Amount == 3);
Check(
    "pickup item defaults meta and slot",
    ReferenceEquals(pickupItem.Meta, ItemMetaSnapshot.Empty) && pickupItem.Slot == -1
);
Check("pickup item starts uncancelled", !pickupItem.IsCancelled);
pickupItem.Cancel();
Check("pickup item cancels", pickupItem.IsCancelled);
Check(
    "pickup item rejects a null player",
    Throws<ArgumentNullException>(() =>
        new PlayerPickupItemEvent(null!, "w", 0, 0, 0, "minecraft:diamond", 1)
    )
);
Check(
    "pickup item rejects a null world",
    Throws<ArgumentNullException>(() =>
        new PlayerPickupItemEvent(new FakePlayer(), null!, 0, 0, 0, "minecraft:diamond", 1)
    )
);
Check(
    "pickup item rejects a null item type",
    Throws<ArgumentNullException>(() =>
        new PlayerPickupItemEvent(new FakePlayer(), "w", 0, 0, 0, null!, 1)
    )
);

var metaLoreSource = new List<string> { "Line one", "Line two" };
var itemMeta = new ItemMetaSnapshot(7, "Enchanted Sword", metaLoreSource);
metaLoreSource.Add("Mutated later");
Check("item meta keeps its data", itemMeta.Data == 7);
Check("item meta keeps its display name", itemMeta.DisplayName == "Enchanted Sword");
Check(
    "item meta copies its lore",
    itemMeta.Lore is ["Line one", "Line two"]
        && ((ICollection<string>)itemMeta.Lore).IsReadOnly
);
Check("item meta rejects lore mutation", Throws<NotSupportedException>(() => ((IList<string>)itemMeta.Lore)[0] = "x"));
var emptyItemMeta = new ItemMetaSnapshot();
Check(
    "item meta defaults to empty values",
    emptyItemMeta.Data == 0
        && emptyItemMeta.DisplayName == string.Empty
        && emptyItemMeta.Lore.Count == 0
        && ItemMetaSnapshot.Empty.Lore.Count == 0
);
Check(
    "a null display name and lore normalize to empty",
    new ItemMetaSnapshot(2, null, null) is { Data: 2, DisplayName: "", Lore.Count: 0 }
);

var dropItemWithMeta = new PlayerDropItemEvent(
    new FakePlayer(),
    "minecraft:overworld",
    1,
    2,
    3,
    "minecraft:diamond_sword",
    1,
    itemMeta,
    12
);
Check(
    "drop item keeps explicit meta and slot",
    ReferenceEquals(dropItemWithMeta.Meta, itemMeta) && dropItemWithMeta.Slot == 12
);
Check(
    "drop item rejects a negative slot below unknown",
    Throws<ArgumentOutOfRangeException>(() =>
        new PlayerDropItemEvent(new FakePlayer(), "w", 0, 0, 0, "minecraft:stone", 1, null, -2)
    )
);
var pickupItemWithMeta = new PlayerPickupItemEvent(
    new FakePlayer(),
    "minecraft:the_end",
    1,
    2,
    3,
    "minecraft:diamond_sword",
    1,
    itemMeta,
    0
);
Check(
    "pickup item keeps explicit meta and slot",
    ReferenceEquals(pickupItemWithMeta.Meta, itemMeta) && pickupItemWithMeta.Slot == 0
);
Check(
    "pickup item rejects a negative slot below unknown",
    Throws<ArgumentOutOfRangeException>(() =>
        new PlayerPickupItemEvent(new FakePlayer(), "w", 0, 0, 0, "minecraft:stone", 1, null, -2)
    )
);

var inventoryOpenBlock = new InventoryOpenEvent(
    new FakePlayer(),
    "Overworld",
    10,
    64,
    -3,
    true,
    "minecraft:chest"
);
Check(
    "inventory open keeps a block container",
    inventoryOpenBlock.Player.Name == "Steve"
        && inventoryOpenBlock.World == "Overworld"
        && inventoryOpenBlock is { X: 10, Y: 64, Z: -3, HasBlock: true, ContainerType: "minecraft:chest", EntityId: 0 }
);
var inventoryOpenEntity = new InventoryOpenEvent(
    new FakePlayer(),
    "Overworld",
    10,
    64,
    -3,
    false,
    string.Empty,
    4242
);
Check(
    "inventory open zeroes coordinates for an entity container",
    inventoryOpenEntity is { X: 0, Y: 0, Z: 0, HasBlock: false, ContainerType: "", EntityId: 4242 }
);
Check(
    "inventory open validates its inputs",
    Throws<ArgumentNullException>(() => new InventoryOpenEvent(null!, "w", 0, 0, 0, false, ""))
        && Throws<ArgumentNullException>(() => new InventoryOpenEvent(new FakePlayer(), null!, 0, 0, 0, false, ""))
        && Throws<ArgumentNullException>(() => new InventoryOpenEvent(new FakePlayer(), "w", 0, 0, 0, false, null!))
);
Check(
    "inventory open is not cancellable",
    !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(InventoryOpenEvent))
);

var inventoryClose = new InventoryCloseEvent(
    new FakePlayer(),
    "Overworld",
    10,
    64,
    -3,
    true,
    "minecraft:chest"
);
Check(
    "inventory close keeps the container fields",
    inventoryClose.Player.Name == "Steve"
        && inventoryClose is { World: "Overworld", X: 10, Y: 64, Z: -3, HasBlock: true, ContainerType: "minecraft:chest" }
);
Check(
    "inventory close zeroes coordinates without a block",
    new InventoryCloseEvent(new FakePlayer(), "Overworld", 10, 64, -3, false, "", 9)
        is { X: 0, Y: 0, Z: 0, HasBlock: false, EntityId: 9 }
);
Check(
    "inventory close validates its inputs",
    Throws<ArgumentNullException>(() => new InventoryCloseEvent(null!, "w", 0, 0, 0, false, ""))
        && Throws<ArgumentNullException>(() => new InventoryCloseEvent(new FakePlayer(), null!, 0, 0, 0, false, ""))
        && Throws<ArgumentNullException>(() => new InventoryCloseEvent(new FakePlayer(), "w", 0, 0, 0, false, null!))
);
Check(
    "inventory close is not cancellable",
    !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(InventoryCloseEvent))
);

var inventoryClick = new InventoryClickEvent(
    new FakePlayer(),
    "Overworld",
    5,
    "minecraft:stone",
    8,
    "minecraft:diamond",
    1,
    true
);
Check(
    "inventory click keeps its slot change",
    inventoryClick.Player.Name == "Steve"
        && inventoryClick is
        {
            World: "Overworld",
            Slot: 5,
            PreviousItemType: "minecraft:stone",
            PreviousAmount: 8,
            ItemType: "minecraft:diamond",
            Amount: 1,
            IsQuantityChangedOnly: true,
        }
);
Check(
    "inventory click defaults the quantity flag",
    new InventoryClickEvent(new FakePlayer(), "w", 0, "", 0, "minecraft:dirt", 2)
        is { IsQuantityChangedOnly: false, Slot: 0 }
);
Check(
    "inventory click validates its inputs",
    Throws<ArgumentOutOfRangeException>(() => new InventoryClickEvent(new FakePlayer(), "w", -1, "", 0, "", 0))
        && Throws<ArgumentNullException>(() => new InventoryClickEvent(null!, "w", 0, "", 0, "", 0))
        && Throws<ArgumentNullException>(() => new InventoryClickEvent(new FakePlayer(), null!, 0, "", 0, "", 0))
        && Throws<ArgumentNullException>(() => new InventoryClickEvent(new FakePlayer(), "w", 0, null!, 0, "", 0))
        && Throws<ArgumentNullException>(() => new InventoryClickEvent(new FakePlayer(), "w", 0, "", 0, null!, 0))
);
Check(
    "inventory click is not cancellable",
    !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(InventoryClickEvent))
);

var craftItem = new CraftItemEvent(
    new FakePlayer(),
    "Overworld",
    3,
    70,
    4,
    true,
    "minecraft:oak_planks",
    4
);
Check(
    "craft item keeps its block and stack",
    craftItem.Player.Name == "Steve"
        && craftItem is { World: "Overworld", X: 3, Y: 70, Z: 4, HasBlock: true, ItemType: "minecraft:oak_planks", Amount: 4 }
);
Check(
    "craft item zeroes coordinates without a block",
    new CraftItemEvent(new FakePlayer(), "Overworld", 3, 70, 4, false, "minecraft:stick", 4)
        is { X: 0, Y: 0, Z: 0, HasBlock: false }
);
Check(
    "craft item validates its inputs",
    Throws<ArgumentNullException>(() => new CraftItemEvent(null!, "w", 0, 0, 0, false, "", 0))
        && Throws<ArgumentNullException>(() => new CraftItemEvent(new FakePlayer(), null!, 0, 0, 0, false, "", 0))
        && Throws<ArgumentNullException>(() => new CraftItemEvent(new FakePlayer(), "w", 0, 0, 0, false, null!, 0))
);
Check(
    "craft item is not cancellable",
    !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(CraftItemEvent))
);

var interactActor = new PlayerInteractActorEvent(
    new FakePlayer(),
    "minecraft:zombie",
    4242,
    9876543210UL,
    "minecraft:overworld",
    10,
    64,
    -3
);
Check("interact actor keeps its player", interactActor.Player.Name == "Steve");
Check("interact actor keeps its type", interactActor.ActorType == "minecraft:zombie");
Check("interact actor keeps its ids", interactActor.ActorId == 4242 && interactActor.ActorRuntimeId == 9876543210UL);
Check("interact actor keeps its world", interactActor.World == "minecraft:overworld");
Check(
    "interact actor keeps its coordinates",
    interactActor.X == 10 && interactActor.Y == 64 && interactActor.Z == -3
);
Check("interact actor starts uncancelled", !interactActor.IsCancelled);
Check(
    "interact actor defaults the item and state fields",
    !interactActor.HasItem
        && interactActor.ItemType == string.Empty
        && !interactActor.IsSheared
        && !interactActor.IsLeashed
);
interactActor.Cancel();
Check("interact actor cancels", interactActor.IsCancelled);
var fullInteractActor = new PlayerInteractActorEvent(
    new FakePlayer(),
    "minecraft:sheep",
    77,
    88UL,
    "Overworld",
    1,
    2,
    3,
    hasItem: true,
    itemType: "minecraft:shears",
    isSheared: true,
    isLeashed: true
);
Check(
    "interact actor keeps its item and pre-interaction state",
    fullInteractActor.HasItem
        && fullInteractActor.ItemType == "minecraft:shears"
        && fullInteractActor.IsSheared
        && fullInteractActor.IsLeashed
);
var noItemInteractActor = new PlayerInteractActorEvent(
    new FakePlayer(),
    "minecraft:sheep",
    1,
    2,
    "Overworld",
    0,
    0,
    0,
    hasItem: false,
    itemType: "minecraft:shears"
);
Check(
    "interact actor clears the item type when no item is held",
    !noItemInteractActor.HasItem && noItemInteractActor.ItemType == string.Empty
);
var nullItemInteractActor = new PlayerInteractActorEvent(
    new FakePlayer(),
    "minecraft:sheep",
    1,
    2,
    "Overworld",
    0,
    0,
    0,
    hasItem: true,
    itemType: null
);
Check(
    "interact actor normalizes a null item type",
    nullItemInteractActor.HasItem && nullItemInteractActor.ItemType == string.Empty
);
Check(
    "interact actor rejects a null player",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractActorEvent(null!, "t", 1, 2, "w", 0, 0, 0)
    )
);
Check(
    "interact actor rejects a null actor type",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractActorEvent(new FakePlayer(), null!, 1, 2, "w", 0, 0, 0)
    )
);
Check(
    "interact actor rejects a null world",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractActorEvent(new FakePlayer(), "t", 1, 2, null!, 0, 0, 0)
    )
);

// Actor interaction results: observation-only after event and its action classification.
Check(
    "interact actor actions mirror the agreed values",
    (int)PlayerInteractActorAction.Generic == 0
        && (int)PlayerInteractActorAction.Shear == 1
        && (int)PlayerInteractActorAction.Leash == 2
        && (int)PlayerInteractActorAction.Unleash == 3
);
var interactActorAfter = new PlayerInteractActorAfterEvent(
    new FakePlayer(),
    "minecraft:sheep",
    77,
    88UL,
    "Overworld",
    1,
    2,
    3,
    PlayerInteractActorAction.Shear,
    hasItem: true,
    itemType: "minecraft:shears",
    isSheared: true,
    isLeashed: false
);
Check("interact actor after keeps its player", interactActorAfter.Player.Name == "Steve");
Check("interact actor after keeps its actor type", interactActorAfter.ActorType == "minecraft:sheep");
Check(
    "interact actor after keeps its ids",
    interactActorAfter.ActorId == 77 && interactActorAfter.ActorRuntimeId == 88UL
);
Check("interact actor after keeps its world", interactActorAfter.World == "Overworld");
Check(
    "interact actor after keeps its coordinates",
    interactActorAfter is { X: 1, Y: 2, Z: 3 }
);
Check(
    "interact actor after keeps its item snapshot",
    interactActorAfter.HasItem && interactActorAfter.ItemType == "minecraft:shears"
);
Check(
    "interact actor after keeps its action and post-state",
    interactActorAfter.Action == PlayerInteractActorAction.Shear
        && interactActorAfter.IsSheared
        && !interactActorAfter.IsLeashed
);
Check(
    "interact actor after is not cancellable",
    interactActorAfter is ExtensionEvent
        && !typeof(CancellableExtensionEvent).IsAssignableFrom(
            typeof(PlayerInteractActorAfterEvent)
        )
);
var bareInteractActorAfter = new PlayerInteractActorAfterEvent(
    new FakePlayer(),
    "minecraft:zombie",
    1,
    2,
    "Overworld",
    0,
    0,
    0,
    PlayerInteractActorAction.Generic
);
Check(
    "interact actor after defaults item and post-state",
    !bareInteractActorAfter.HasItem
        && bareInteractActorAfter.ItemType == string.Empty
        && !bareInteractActorAfter.IsSheared
        && !bareInteractActorAfter.IsLeashed
        && bareInteractActorAfter.Action == PlayerInteractActorAction.Generic
);
Check(
    "interact actor after clears the item type when no item is held",
    new PlayerInteractActorAfterEvent(
        new FakePlayer(),
        "minecraft:zombie",
        1,
        2,
        "Overworld",
        0,
        0,
        0,
        PlayerInteractActorAction.Generic,
        hasItem: false,
        itemType: "minecraft:stick"
    ).ItemType == string.Empty
);
Check(
    "interact actor after normalizes a null item type",
    new PlayerInteractActorAfterEvent(
        new FakePlayer(),
        "minecraft:zombie",
        1,
        2,
        "Overworld",
        0,
        0,
        0,
        PlayerInteractActorAction.Generic,
        hasItem: true,
        itemType: null
    ).ItemType == string.Empty
);
Check(
    "interact actor after rejects an unknown action",
    Throws<ArgumentOutOfRangeException>(() =>
        new PlayerInteractActorAfterEvent(
            new FakePlayer(),
            "minecraft:zombie",
            1,
            2,
            "Overworld",
            0,
            0,
            0,
            (PlayerInteractActorAction)99
        )
    )
);
Check(
    "interact actor after rejects a null player",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractActorAfterEvent(
            null!,
            "t",
            1,
            2,
            "w",
            0,
            0,
            0,
            PlayerInteractActorAction.Generic
        )
    )
);
Check(
    "interact actor after rejects a null actor type",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractActorAfterEvent(
            new FakePlayer(),
            null!,
            1,
            2,
            "w",
            0,
            0,
            0,
            PlayerInteractActorAction.Generic
        )
    )
);
Check(
    "interact actor after rejects a null world",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractActorAfterEvent(
            new FakePlayer(),
            "t",
            1,
            2,
            null!,
            0,
            0,
            0,
            PlayerInteractActorAction.Generic
        )
    )
);

// Sign edit events: observation-only snapshot of one face's four lines.
Check(
    "sign faces mirror the front and back values",
    (int)SignFace.Front == 0 && (int)SignFace.Back == 1
);
var signLines = new List<string> { "Top", "", "Third", "Bottom" };
var signEdit = new PlayerSignEditEvent(
    new FakePlayer(),
    "Overworld",
    11,
    64,
    -9,
    SignFace.Back,
    signLines
);
signLines[0] = "changed";
Check("sign edit keeps its player", signEdit.Player.Name == "Steve");
Check("sign edit keeps its world", signEdit.World == "Overworld");
Check("sign edit keeps its coordinates", signEdit is { X: 11, Y: 64, Z: -9 });
Check("sign edit keeps its face", signEdit.Face == SignFace.Back);
Check(
    "sign edit copies its lines and preserves blanks",
    signEdit.Lines is ["Top", "", "Third", "Bottom"]
);
Check(
    "sign edit is not cancellable",
    signEdit is ExtensionEvent
        && !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(PlayerSignEditEvent))
);
Check(
    "sign edit rejects a null player",
    Throws<ArgumentNullException>(() =>
        new PlayerSignEditEvent(null!, "w", 0, 0, 0, SignFace.Front, ["a", "b", "c", "d"])
    )
);
Check(
    "sign edit rejects a null world",
    Throws<ArgumentNullException>(() =>
        new PlayerSignEditEvent(new FakePlayer(), null!, 0, 0, 0, SignFace.Front, ["a", "b", "c", "d"])
    )
);
Check(
    "sign edit rejects an unknown face",
    Throws<ArgumentOutOfRangeException>(() =>
        new PlayerSignEditEvent(
            new FakePlayer(),
            "w",
            0,
            0,
            0,
            (SignFace)99,
            ["a", "b", "c", "d"]
        )
    )
);
Check(
    "sign edit rejects null lines",
    Throws<ArgumentNullException>(() =>
        new PlayerSignEditEvent(new FakePlayer(), "w", 0, 0, 0, SignFace.Front, null!)
    )
);
Check(
    "sign edit rejects a wrong line count",
    Throws<ArgumentException>(() =>
        new PlayerSignEditEvent(new FakePlayer(), "w", 0, 0, 0, SignFace.Front, ["a", "b", "c"])
    )
);
Check(
    "sign edit rejects a null line",
    Throws<ArgumentException>(() =>
        new PlayerSignEditEvent(
            new FakePlayer(),
            "w",
            0,
            0,
            0,
            SignFace.Front,
            ["a", null!, "c", "d"]
        )
    )
);

// Combat and player-state contracts: entity damage, respawn and game-mode change.
Check(
    "game mode mirrors the native values",
    (int)GameMode.Survival == 0
        && (int)GameMode.Creative == 1
        && (int)GameMode.Adventure == 2
        && (int)GameMode.Spectator == 3
);
var mobDamage = new EntityDamageEvent(
    "minecraft:zombie",
    null,
    null,
    "fire",
    2.5f,
    "Overworld",
    1,
    2,
    3
);
Check("mob damage keeps its entity type", mobDamage.EntityType == "minecraft:zombie");
Check("mob damage has no damaged player", mobDamage.Player is null);
Check("mob damage has no attacker when none is named", mobDamage.Attacker is null);
Check("mob damage keeps its damage type", mobDamage.DamageType == "fire");
Check("mob damage keeps its amount", mobDamage.Damage == 2.5f);
Check("mob damage keeps its world", mobDamage.World == "Overworld");
Check("mob damage keeps its coordinates", mobDamage is { X: 1, Y: 2, Z: 3 });
Check(
    "damage defaults the attacker entity fields",
    mobDamage.AttackerEntityType == string.Empty && mobDamage.AttackerEntityId == 0
);
Check("damage starts uncancelled", !mobDamage.IsCancelled);
mobDamage.Damage = 4.0f;
Check("damage amount is writable", mobDamage.Damage == 4.0f);
mobDamage.Cancel();
Check("damage cancels", mobDamage.IsCancelled);
var damagedPlayer = new FakePlayer();
var attacker = new FakePlayer();
var playerDamage = new EntityDamageEvent(
    "minecraft:player",
    damagedPlayer,
    attacker,
    "entity_attack",
    6.0f,
    "Nether",
    4,
    5,
    6,
    "minecraft:arrow",
    99
);
Check("player damage keeps its damaged player", ReferenceEquals(playerDamage.Player, damagedPlayer));
Check("player damage keeps its attacker", ReferenceEquals(playerDamage.Attacker, attacker));
Check(
    "player damage keeps its attacker entity attribution",
    playerDamage.AttackerEntityType == "minecraft:arrow"
        && playerDamage.AttackerEntityId == 99
);
var nullAttackerDamage = new EntityDamageEvent(
    "minecraft:zombie",
    null,
    null,
    "fall",
    1.0f,
    "Overworld",
    0,
    0,
    0,
    null!
);
Check(
    "damage normalizes a null attacker entity type",
    nullAttackerDamage.AttackerEntityType == string.Empty
);
Check(
    "damage rejects a null entity type",
    Throws<ArgumentNullException>(() =>
        new EntityDamageEvent(null!, null, null, "fall", 1.0f, "w", 0, 0, 0)
    )
);
Check(
    "damage rejects a null damage type",
    Throws<ArgumentNullException>(() =>
        new EntityDamageEvent("minecraft:zombie", null, null, null!, 1.0f, "w", 0, 0, 0)
    )
);
Check(
    "damage rejects a null world",
    Throws<ArgumentNullException>(() =>
        new EntityDamageEvent("minecraft:zombie", null, null, "fall", 1.0f, null!, 0, 0, 0)
    )
);

var respawn = new PlayerRespawnEvent(new FakePlayer());
Check("respawn keeps its player", respawn.Player.Name == "Steve");
Check(
    "respawn is not cancellable",
    respawn is ExtensionEvent
        && !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(PlayerRespawnEvent))
);
Check(
    "respawn rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerRespawnEvent(null!))
);
var gameModeChange = new PlayerGameModeChangeEvent(new FakePlayer(), GameMode.Creative);
Check("game mode change keeps its player", gameModeChange.Player.Name == "Steve");
Check("game mode change keeps its target mode", gameModeChange.NewGameMode == GameMode.Creative);
Check("game mode change starts uncancelled", !gameModeChange.IsCancelled);
gameModeChange.Cancel();
Check("game mode change cancels", gameModeChange.IsCancelled);
Check(
    "game mode change rejects a null player",
    Throws<ArgumentNullException>(() =>
        new PlayerGameModeChangeEvent(null!, GameMode.Adventure)
    )
);
Check(
    "Endstone game mode maps onto the contract enum",
    EndstoneEventPublisher.MapGameMode(Hosihikari.Binding.Endstone.GameMode.Survival)
        == GameMode.Survival
        && EndstoneEventPublisher.MapGameMode(Hosihikari.Binding.Endstone.GameMode.Creative)
            == GameMode.Creative
        && EndstoneEventPublisher.MapGameMode(Hosihikari.Binding.Endstone.GameMode.Adventure)
            == GameMode.Adventure
        && EndstoneEventPublisher.MapGameMode(Hosihikari.Binding.Endstone.GameMode.Spectator)
            == GameMode.Spectator
);
Check(
    "contract game mode maps back onto the Endstone enum",
    EndstoneEventPublisher.MapEndstoneGameMode(GameMode.Survival)
        == Hosihikari.Binding.Endstone.GameMode.Survival
        && EndstoneEventPublisher.MapEndstoneGameMode(GameMode.Creative)
            == Hosihikari.Binding.Endstone.GameMode.Creative
        && EndstoneEventPublisher.MapEndstoneGameMode(GameMode.Adventure)
            == Hosihikari.Binding.Endstone.GameMode.Adventure
        && EndstoneEventPublisher.MapEndstoneGameMode(GameMode.Spectator)
            == Hosihikari.Binding.Endstone.GameMode.Spectator
);
Check(
    "unknown contract game mode is rejected",
    Throws<ArgumentOutOfRangeException>(() =>
        EndstoneEventPublisher.MapEndstoneGameMode((GameMode)99)
    )
);

var ping = new ServerListPingEvent(
    "Hello",
    3,
    10,
    "world",
    "1.26.60",
    GameMode.Creative,
    924,
    "guid-1",
    19132,
    19133
);
Check(
    "server list ping keeps its fields",
    ping.Motd == "Hello"
        && ping.NumPlayers == 3
        && ping.MaxPlayers == 10
        && ping.LevelName == "world"
        && ping.MinecraftVersionNetwork == "1.26.60"
        && ping.GameMode == GameMode.Creative
        && ping.NetworkProtocolVersion == 924
        && ping.ServerGuid == "guid-1"
        && ping.LocalPort == 19132
        && ping.LocalPortV6 == 19133
);
Check("server list ping starts uncancelled", !ping.IsCancelled);
ping.Motd = "Rewritten";
ping.NumPlayers = 4;
ping.MaxPlayers = 20;
ping.LevelName = "lobby";
ping.MinecraftVersionNetwork = "1.26.70";
ping.GameMode = GameMode.Adventure;
Check(
    "server list ping writable fields accept replacements",
    ping.Motd == "Rewritten"
        && ping.NumPlayers == 4
        && ping.MaxPlayers == 20
        && ping.LevelName == "lobby"
        && ping.MinecraftVersionNetwork == "1.26.70"
        && ping.GameMode == GameMode.Adventure
);
ping.Cancel();
Check("server list ping cancels", ping.IsCancelled);
Check(
    "server list ping rejects null strings",
    Throws<ArgumentNullException>(() =>
        new ServerListPingEvent(
            null!,
            0,
            0,
            "world",
            "1.26.60",
            GameMode.Survival,
            0,
            "guid",
            0,
            0
        )
    )
        && Throws<ArgumentNullException>(() =>
            new ServerListPingEvent(
                "motd",
                0,
                0,
                null!,
                "1.26.60",
                GameMode.Survival,
                0,
                "guid",
                0,
                0
            )
        )
        && Throws<ArgumentNullException>(() =>
            new ServerListPingEvent(
                "motd",
                0,
                0,
                "world",
                null!,
                GameMode.Survival,
                0,
                "guid",
                0,
                0
            )
        )
        && Throws<ArgumentNullException>(() =>
            new ServerListPingEvent(
                "motd",
                0,
                0,
                "world",
                "1.26.60",
                GameMode.Survival,
                0,
                null!,
                0,
                0
            )
        )
);
Check(
    "server list ping rejects null setter values",
    Throws<ArgumentNullException>(() => ping.Motd = null!)
        && Throws<ArgumentNullException>(() => ping.LevelName = null!)
        && Throws<ArgumentNullException>(() => ping.MinecraftVersionNetwork = null!)
);
Check(
    "server list ping rejects an unknown game mode",
    Throws<ArgumentOutOfRangeException>(() =>
        new ServerListPingEvent(
            "motd",
            0,
            0,
            "world",
            "1.26.60",
            (GameMode)99,
            0,
            "guid",
            0,
            0
        )
    ) && Throws<ArgumentOutOfRangeException>(() => ping.GameMode = (GameMode)99)
);

var mapInitialize = new MapInitializeEvent(42, "Overworld", 2, 100, -200, true, false, true);
Check(
    "map initialize keeps its fields",
    mapInitialize.MapId == 42
        && mapInitialize.World == "Overworld"
        && mapInitialize.Scale == 2
        && mapInitialize.CenterX == 100
        && mapInitialize.CenterZ == -200
        && mapInitialize.Locked
        && !mapInitialize.UnlimitedTracking
        && mapInitialize.IsVirtual
);
Check(
    "map initialize is observation-only",
    !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(MapInitializeEvent))
);
Check(
    "map initialize rejects a null world",
    Throws<ArgumentNullException>(() => new MapInitializeEvent(1, null!, 0, 0, 0, false, false, false))
);

var pluginEnable = new PluginEnableEvent("helper");
var pluginDisable = new PluginDisableEvent("helper");
Check(
    "plugin lifecycle events keep the plugin name",
    pluginEnable.PluginName == "helper" && pluginDisable.PluginName == "helper"
);
Check(
    "plugin lifecycle events are observation-only",
    !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(PluginEnableEvent))
        && !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(PluginDisableEvent))
);
Check(
    "plugin lifecycle events reject a null plugin name",
    Throws<ArgumentNullException>(() => new PluginEnableEvent(null!))
        && Throws<ArgumentNullException>(() => new PluginDisableEvent(null!))
);

var packetPlayer = new FakePlayer();
var packetReceive = new PacketReceiveEvent(packetPlayer, 9, "payload-r");
Check(
    "packet receive keeps player, id and payload",
    ReferenceEquals(packetReceive.Player, packetPlayer)
        && packetReceive.PacketId == 9
        && packetReceive.Payload == "payload-r"
);
Check("packet receive starts uncancelled", !packetReceive.IsCancelled);
packetReceive.Cancel();
Check("packet receive cancels", packetReceive.IsCancelled);
var anonymousPacketReceive = new PacketReceiveEvent(null, 1, "pre-login");
Check("packet receive allows a null player", anonymousPacketReceive.Player is null);
Check(
    "packet receive rejects a null payload",
    Throws<ArgumentNullException>(() => new PacketReceiveEvent(null, 1, null!))
);

var packetSend = new PacketSendEvent(packetPlayer, 10, "payload-s");
Check(
    "packet send keeps player, id and payload",
    ReferenceEquals(packetSend.Player, packetPlayer)
        && packetSend.PacketId == 10
        && packetSend.Payload == "payload-s"
);
Check("packet send starts uncancelled", !packetSend.IsCancelled);
packetSend.Cancel();
Check("packet send cancels", packetSend.IsCancelled);
var anonymousPacketSend = new PacketSendEvent(null, 2, "pre-login-s");
Check("packet send allows a null player", anonymousPacketSend.Player is null);
Check(
    "packet send rejects a null payload",
    Throws<ArgumentNullException>(() => new PacketSendEvent(null, 2, null!))
);
Check(
    "server load mirrors the Endstone values",
    (int)ServerLoadType.Startup == 0 && (int)ServerLoadType.Reload == 1
);
Check(
    "Endstone server load maps onto the contract enum",
    EndstoneEventPublisher.MapServerLoadType(Hosihikari.Binding.Endstone.ServerLoadType.Startup)
        == ServerLoadType.Startup
        && EndstoneEventPublisher.MapServerLoadType(
            Hosihikari.Binding.Endstone.ServerLoadType.Reload
        ) == ServerLoadType.Reload
);
Check(
    "Endstone unknown server load type is rejected",
    Throws<ArgumentOutOfRangeException>(() =>
        EndstoneEventPublisher.MapServerLoadType((Hosihikari.Binding.Endstone.ServerLoadType)99)
    )
);
var serverLoadStartup = new ServerLoadEvent(ServerLoadType.Startup);
var serverLoadReload = new ServerLoadEvent(ServerLoadType.Reload);
Check(
    "server load keeps its type",
    serverLoadStartup.LoadType == ServerLoadType.Startup
        && serverLoadReload.LoadType == ServerLoadType.Reload
);
Check(
    "server load is observation-only",
    !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(ServerLoadEvent))
);
Check(
    "server load rejects an unknown type",
    Throws<ArgumentOutOfRangeException>(() => new ServerLoadEvent((ServerLoadType)99))
);
var chunkLoad = new ChunkLoadEvent("Overworld", 12, -34);
Check(
    "chunk load keeps its chunk",
    chunkLoad.World == "Overworld" && chunkLoad.ChunkX == 12 && chunkLoad.ChunkZ == -34
);
Check(
    "chunk load is observation-only",
    !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(ChunkLoadEvent))
);
Check(
    "chunk load rejects a null world",
    Throws<ArgumentNullException>(() => new ChunkLoadEvent(null!, 0, 0))
);
var chunkUnload = new ChunkUnloadEvent("Nether", -5, 6);
Check(
    "chunk unload keeps its chunk",
    chunkUnload.World == "Nether" && chunkUnload.ChunkX == -5 && chunkUnload.ChunkZ == 6
);
Check(
    "chunk unload is observation-only",
    !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(ChunkUnloadEvent))
);
Check(
    "chunk unload rejects a null world",
    Throws<ArgumentNullException>(() => new ChunkUnloadEvent(null!, 0, 0))
);
var weatherChange = new WeatherChangeEvent("Overworld", true);
Check(
    "weather change keeps its world and target state",
    weatherChange.World == "Overworld" && weatherChange.ToWeatherState
);
Check("weather change starts uncancelled", !weatherChange.IsCancelled);
weatherChange.Cancel();
Check("weather change cancels", weatherChange.IsCancelled);
Check(
    "weather change rejects a null world",
    Throws<ArgumentNullException>(() => new WeatherChangeEvent(null!, true))
);
var thunderChange = new ThunderChangeEvent("Overworld", false);
Check(
    "thunder change keeps its world and target state",
    thunderChange.World == "Overworld" && !thunderChange.ToThunderState
);
Check("thunder change starts uncancelled", !thunderChange.IsCancelled);
thunderChange.Cancel();
Check("thunder change cancels", thunderChange.IsCancelled);
Check(
    "thunder change rejects a null world",
    Throws<ArgumentNullException>(() => new ThunderChangeEvent(null!, false))
);
var serverCommand = new ServerCommandEvent("Server", "weather rain");
Check(
    "server command keeps its sender and command",
    serverCommand.SenderName == "Server" && serverCommand.Command == "weather rain"
);
serverCommand.Command = "weather clear";
Check("server command is writable", serverCommand.Command == "weather clear");
Check("server command starts uncancelled", !serverCommand.IsCancelled);
serverCommand.Cancel();
Check("server command cancels", serverCommand.IsCancelled);
Check(
    "server command rejects a null sender",
    Throws<ArgumentNullException>(() => new ServerCommandEvent(null!, "say hi"))
);
Check(
    "server command rejects a null command",
    Throws<ArgumentNullException>(() => new ServerCommandEvent("Server", null!))
);
Check(
    "server command rejects clearing its command",
    Throws<ArgumentNullException>(() => serverCommand.Command = null!)
);
Check(
    "player hand mirrors the Endstone values",
    (int)PlayerHand.MainHand == 0 && (int)PlayerHand.OffHand == 1
);
Check(
    "player location keeps its values",
    new PlayerLocation("Overworld", 1.5f, 64.0f, -2.5f, 90.0f, -15.0f) is
    {
        World: "Overworld",
        X: 1.5f,
        Y: 64.0f,
        Z: -2.5f,
        Yaw: 90.0f,
        Pitch: -15.0f,
    }
);
Check(
    "player location rejects a null world",
    Throws<ArgumentNullException>(() => new PlayerLocation(null!, 0, 0, 0))
);
var kick = new PlayerKickEvent(new FakePlayer(), "Kicked");
Check("kick keeps its player", kick.Player.Name == "Steve");
Check("kick keeps its reason", kick.Reason == "Kicked");
Check("kick starts uncancelled", !kick.IsCancelled);
kick.Reason = "Changed";
kick.Cancel();
Check("kick rewrites its reason and cancels", kick.Reason == "Changed" && kick.IsCancelled);
Check(
    "kick rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerKickEvent(null!, "Kicked"))
);
Check(
    "kick rejects a null reason",
    Throws<ArgumentNullException>(() => new PlayerKickEvent(new FakePlayer(), null!))
);
Check(
    "kick rejects a null reason write",
    Throws<ArgumentNullException>(() => kick.Reason = null!)
);
var login = new PlayerLoginEvent(new FakePlayer());
Check("login keeps its player", login.Player.Name == "Steve");
Check("login starts with an empty kick message", login.KickMessage == string.Empty);
Check("login starts uncancelled", !login.IsCancelled);
login.KickMessage = "Server full";
login.Cancel();
Check(
    "login rewrites its kick message and cancels",
    login.KickMessage == "Server full" && login.IsCancelled
);
Check(
    "login rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerLoginEvent(null!))
);
Check(
    "login rejects a null kick message",
    Throws<ArgumentNullException>(() => new PlayerLoginEvent(new FakePlayer(), null!))
);
Check(
    "login rejects a null kick message write",
    Throws<ArgumentNullException>(() => login.KickMessage = null!)
);
var fromLocation = new PlayerLocation("Overworld", 1.5f, 64.0f, -2.5f, 90.0f, -15.0f);
var toLocation = new PlayerLocation("Overworld", 2.5f, 64.0f, -1.5f, 95.0f, 10.0f);
var move = new PlayerMoveEvent(new FakePlayer(), fromLocation, toLocation);
Check("move keeps its player", move.Player.Name == "Steve");
Check(
    "move keeps its locations",
    ReferenceEquals(move.From, fromLocation) && ReferenceEquals(move.To, toLocation)
);
Check("move starts uncancelled", !move.IsCancelled);
var replacementFrom = new PlayerLocation("Overworld", 0.0f, 63.0f, 0.0f);
var replacementTo = new PlayerLocation("Overworld", 5.0f, 65.0f, 5.0f, 180.0f, 0.0f);
move.From = replacementFrom;
move.To = replacementTo;
move.Cancel();
Check(
    "move rewrites its locations and cancels",
    ReferenceEquals(move.From, replacementFrom)
        && ReferenceEquals(move.To, replacementTo)
        && move.IsCancelled
);
Check(
    "move rejects a null player",
    Throws<ArgumentNullException>(() =>
        new PlayerMoveEvent(null!, fromLocation, toLocation)
    )
);
Check(
    "move rejects null locations",
    Throws<ArgumentNullException>(() => new PlayerMoveEvent(new FakePlayer(), null!, toLocation))
        && Throws<ArgumentNullException>(() =>
            new PlayerMoveEvent(new FakePlayer(), fromLocation, null!)
        )
);
Check(
    "move rejects null location writes",
    Throws<ArgumentNullException>(() => move.From = null!)
        && Throws<ArgumentNullException>(() => move.To = null!)
);
var teleport = new PlayerTeleportEvent(new FakePlayer(), fromLocation, toLocation);
Check("teleport keeps its player", teleport.Player.Name == "Steve");
Check(
    "teleport keeps its locations",
    ReferenceEquals(teleport.From, fromLocation) && ReferenceEquals(teleport.To, toLocation)
);
Check("teleport starts uncancelled", !teleport.IsCancelled);
teleport.From = replacementFrom;
teleport.To = replacementTo;
teleport.Cancel();
Check(
    "teleport rewrites its locations and cancels",
    ReferenceEquals(teleport.From, replacementFrom)
        && ReferenceEquals(teleport.To, replacementTo)
        && teleport.IsCancelled
);
Check(
    "teleport rejects a null player",
    Throws<ArgumentNullException>(() =>
        new PlayerTeleportEvent(null!, fromLocation, toLocation)
    )
);
Check(
    "teleport rejects null locations",
    Throws<ArgumentNullException>(() =>
        new PlayerTeleportEvent(new FakePlayer(), null!, toLocation)
    )
        && Throws<ArgumentNullException>(() =>
            new PlayerTeleportEvent(new FakePlayer(), fromLocation, null!)
        )
);
Check(
    "teleport rejects null location writes",
    Throws<ArgumentNullException>(() => teleport.From = null!)
        && Throws<ArgumentNullException>(() => teleport.To = null!)
);
var held = new PlayerItemHeldEvent(new FakePlayer(), 2, 5);
Check("item held keeps its player", held.Player.Name == "Steve");
Check("item held keeps its slots", held.PreviousSlot == 2 && held.NewSlot == 5);
Check("item held starts uncancelled", !held.IsCancelled);
held.Cancel();
Check("item held cancels", held.IsCancelled);
Check(
    "item held rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerItemHeldEvent(null!, 0, 1))
);
var consume = new PlayerItemConsumeEvent(
    new FakePlayer(),
    "minecraft:apple",
    1,
    PlayerHand.MainHand
);
Check("item consume keeps its player", consume.Player.Name == "Steve");
Check(
    "item consume keeps its item and hand",
    consume.ItemType == "minecraft:apple"
        && consume.Amount == 1
        && consume.Hand == PlayerHand.MainHand
);
Check("item consume starts uncancelled", !consume.IsCancelled);
consume.Cancel();
Check("item consume cancels", consume.IsCancelled);
Check(
    "item consume rejects a null player or item type",
    Throws<ArgumentNullException>(() =>
        new PlayerItemConsumeEvent(null!, "minecraft:apple", 1, PlayerHand.MainHand)
    )
        && Throws<ArgumentNullException>(() =>
            new PlayerItemConsumeEvent(new FakePlayer(), null!, 1, PlayerHand.MainHand)
        )
);
Check(
    "item consume rejects an unknown hand",
    Throws<ArgumentOutOfRangeException>(() =>
        new PlayerItemConsumeEvent(
            new FakePlayer(),
            "minecraft:apple",
            1,
            (PlayerHand)99
        )
    )
);
Check(
    "Endstone player hand maps onto the contract enum",
    EndstoneEventPublisher.MapHand(Hosihikari.Binding.Endstone.PlayerHand.MainHand)
        == PlayerHand.MainHand
        && EndstoneEventPublisher.MapHand(Hosihikari.Binding.Endstone.PlayerHand.OffHand)
            == PlayerHand.OffHand
        && Throws<ArgumentOutOfRangeException>(() =>
            EndstoneEventPublisher.MapHand((Hosihikari.Binding.Endstone.PlayerHand)99)
        )
);
var mappedLocation = EndstoneEventPublisher.MapLocation(
    new Hosihikari.Binding.Endstone.PlayerLocation(
        "Overworld",
        1.5f,
        64.0f,
        -2.5f,
        90.0f,
        -15.0f
    )
);
Check(
    "Endstone location maps onto the contract snapshot",
    mappedLocation is
    {
        World: "Overworld",
        X: 1.5f,
        Y: 64.0f,
        Z: -2.5f,
        Yaw: 90.0f,
        Pitch: -15.0f,
    }
        && Throws<ArgumentNullException>(() => EndstoneEventPublisher.MapLocation(null!))
);
Check(
    "Endstone interact-actor actions classify state changes",
    EndstoneEventPublisher.MapInteractActorAction(false, false, true, false)
        == PlayerInteractActorAction.Shear
        && EndstoneEventPublisher.MapInteractActorAction(false, false, false, true)
            == PlayerInteractActorAction.Leash
        && EndstoneEventPublisher.MapInteractActorAction(false, true, false, false)
            == PlayerInteractActorAction.Unleash
        && EndstoneEventPublisher.MapInteractActorAction(false, false, false, false)
            == PlayerInteractActorAction.Generic
        && EndstoneEventPublisher.MapInteractActorAction(true, false, true, false)
            == PlayerInteractActorAction.Generic
        && EndstoneEventPublisher.MapInteractActorAction(true, true, false, true)
            == PlayerInteractActorAction.Generic
        && EndstoneEventPublisher.MapInteractActorAction(false, false, true, true)
            == PlayerInteractActorAction.Shear
);
var signLinesPayload = Encoding.UTF8.GetBytes("Top\0\0第三行\0Bottom\0");
Check(
    "Endstone sign packet bridge decodes four NUL-terminated edit lines",
    EndstoneSignPacketBridge.TryDecodeLines(
        signLinesPayload,
        signLinesPayload.Length,
        out var decodedSignLines
    )
        && decodedSignLines is ["Top", "", "第三行", "Bottom"]
);
Check(
    "Endstone sign packet bridge rejects a short payload",
    !EndstoneSignPacketBridge.TryDecodeLines(
        Encoding.UTF8.GetBytes("a\0b\0c\0"),
        6,
        out _
    )
);
Check(
    "Endstone sign packet bridge rejects a missing terminator",
    !EndstoneSignPacketBridge.TryDecodeLines(
        Encoding.UTF8.GetBytes("a\0b\0c\0d"),
        7,
        out _
    )
);
Check(
    "Endstone sign packet bridge rejects trailing bytes",
    !EndstoneSignPacketBridge.TryDecodeLines(
        Encoding.UTF8.GetBytes("a\0b\0c\0d\0x"),
        9,
        out _
    )
);

// Container transactions are read-only observations, one event per changed stack.
var containerAdded = new ContainerTransactionEvent(
    new FakePlayer(),
    "Overworld",
    12,
    65,
    -4,
    "minecraft:stone",
    8,
    ContainerTransactionAction.Added,
    "minecraft:chest"
);
Check("container transaction keeps its player", containerAdded.Player.Name == "Steve");
Check("container transaction keeps its world", containerAdded.World == "Overworld");
Check(
    "container transaction keeps its coordinates",
    containerAdded.X == 12 && containerAdded.Y == 65 && containerAdded.Z == -4
);
Check("container transaction keeps its type", containerAdded.ItemType == "minecraft:stone");
Check("container transaction keeps its amount", containerAdded.Amount == 8);
Check("container transaction keeps its action", containerAdded.Action == ContainerTransactionAction.Added);
Check("container transaction keeps its container type", containerAdded.ContainerType == "minecraft:chest");
Check("container transaction slot defaults to unknown", containerAdded.Slot == -1);
Check(
    "container transaction player slot and meta default to unknown and empty",
    containerAdded.PlayerSlot == -1 && ReferenceEquals(containerAdded.Meta, ItemMetaSnapshot.Empty)
);
var containerWithPairing = new ContainerTransactionEvent(
    new FakePlayer(),
    "Overworld",
    1,
    2,
    3,
    "minecraft:stone",
    2,
    ContainerTransactionAction.Added,
    "minecraft:chest",
    4,
    30,
    itemMeta
);
Check(
    "container transaction keeps the paired player slot and meta",
    containerWithPairing.PlayerSlot == 30
        && ReferenceEquals(containerWithPairing.Meta, itemMeta)
);
Check(
    "container transaction rejects a negative player slot below unknown",
    Throws<ArgumentOutOfRangeException>(() =>
        new ContainerTransactionEvent(
            new FakePlayer(),
            "w",
            0,
            0,
            0,
            "minecraft:stone",
            1,
            ContainerTransactionAction.Added,
            "minecraft:chest",
            0,
            -2
        )
    )
);
Check(
    "container transaction keeps an explicit slot",
    new ContainerTransactionEvent(
        new FakePlayer(),
        "Overworld",
        1,
        2,
        3,
        "minecraft:stone",
        1,
        ContainerTransactionAction.Added,
        "minecraft:chest",
        17
    ).Slot == 17
);
Check(
    "container transaction rejects a negative slot below unknown",
    Throws<ArgumentOutOfRangeException>(() =>
        new ContainerTransactionEvent(
            new FakePlayer(),
            "w",
            0,
            0,
            0,
            "minecraft:stone",
            1,
            ContainerTransactionAction.Added,
            "minecraft:chest",
            -2
        )
    )
);
Check(
    "container transaction is not cancellable",
    containerAdded is ExtensionEvent
        && !typeof(CancellableExtensionEvent).IsAssignableFrom(typeof(ContainerTransactionEvent))
);
var containerChange = new ContainerTransactionChange(
    "minecraft:stone",
    3,
    ContainerTransactionAction.Added,
    5,
    21,
    itemMeta
);
Check(
    "a container transaction change keeps its fields",
    containerChange is
    {
        ItemType: "minecraft:stone",
        Amount: 3,
        Action: ContainerTransactionAction.Added,
        Slot: 5,
        PlayerSlot: 21,
    }
        && ReferenceEquals(containerChange.Meta, itemMeta)
);
containerChange.Amount = 6;
Check(
    "a container transaction change accepts an amount writeback",
    containerChange.Amount == 6
);
Check(
    "a container transaction change rejects a non-positive amount",
    Throws<ArgumentOutOfRangeException>(() => containerChange.Amount = 0)
        && Throws<ArgumentOutOfRangeException>(() => containerChange.Amount = -1)
        && Throws<ArgumentOutOfRangeException>(() =>
            new ContainerTransactionChange("minecraft:stone", 0, ContainerTransactionAction.Added)
        )
);
Check(
    "a container transaction change rejects invalid slots and actions",
    Throws<ArgumentOutOfRangeException>(() =>
        new ContainerTransactionChange("minecraft:stone", 1, ContainerTransactionAction.Added, -2)
    )
        && Throws<ArgumentOutOfRangeException>(() =>
            new ContainerTransactionChange(
                "minecraft:stone",
                1,
                ContainerTransactionAction.Added,
                0,
                -2
            )
        )
        && Throws<ArgumentOutOfRangeException>(() =>
            new ContainerTransactionChange(
                "minecraft:stone",
                1,
                (ContainerTransactionAction)99
            )
        )
);
var changingChangeList = new List<ContainerTransactionChange> { containerChange };
var containerChanging = new ContainerTransactionChangingEvent(
    new FakePlayer(),
    "Overworld",
    1,
    2,
    3,
    "minecraft:chest",
    changingChangeList
);
changingChangeList.Add(
    new ContainerTransactionChange("minecraft:dirt", 1, ContainerTransactionAction.Removed)
);
Check(
    "a container transaction changing event keeps its fields and copies its changes",
    containerChanging is
    {
        X: 1,
        Y: 2,
        Z: 3,
        ContainerType: "minecraft:chest",
    }
        && containerChanging.Player.Name == "Steve"
        && containerChanging.World == "Overworld"
        && containerChanging.Changes.Count == 1
        && ReferenceEquals(containerChanging.Changes[0], containerChange)
);
containerChanging.Cancel();
Check(
    "a container transaction changing event is cancellable",
    containerChanging is CancellableExtensionEvent && containerChanging.IsCancelled
);
Check(
    "a container transaction changing event rejects empty changes",
    Throws<ArgumentException>(() =>
        new ContainerTransactionChangingEvent(
            new FakePlayer(),
            "Overworld",
            0,
            0,
            0,
            "minecraft:chest",
            []
        )
    )
);
var frameContainerAdded = new EntityContainerTransactionEvent(
    new FakePlayer(),
    "Overworld",
    12,
    65,
    -4,
    "minecraft:item_frame",
    0,
    0,
    "minecraft:item_frame",
    0,
    "minecraft:stone",
    1,
    ContainerTransactionAction.Added,
    "NORTH"
);
Check("entity container keeps its player", frameContainerAdded.Player.Name == "Steve");
Check("entity container keeps its world", frameContainerAdded.World == "Overworld");
Check(
    "entity container keeps its coordinates",
    frameContainerAdded is { X: 12, Y: 65, Z: -4 }
);
Check(
    "entity container keeps its actor identity",
    frameContainerAdded.ActorType == "minecraft:item_frame"
        && frameContainerAdded.ActorId == 0
        && frameContainerAdded.ActorRuntimeId == 0
);
Check(
    "entity container keeps its container type and slot",
    frameContainerAdded.ContainerType == "minecraft:item_frame"
        && frameContainerAdded.Slot == 0
);
Check(
    "entity container keeps its item and action",
    frameContainerAdded.ItemType == "minecraft:stone"
        && frameContainerAdded.Amount == 1
        && frameContainerAdded.Action == ContainerTransactionAction.Added
);
Check("entity container keeps its facing", frameContainerAdded.Facing == "NORTH");
Check(
    "entity container is not cancellable",
    frameContainerAdded is ExtensionEvent
        && !typeof(CancellableExtensionEvent).IsAssignableFrom(
            typeof(EntityContainerTransactionEvent)
        )
);
var armorStandContainer = new EntityContainerTransactionEvent(
    new FakePlayer(),
    "Overworld",
    1,
    2,
    3,
    "minecraft:armor_stand",
    101,
    202UL,
    "minecraft:armor_stand",
    3,
    "minecraft:diamond_helmet",
    1,
    ContainerTransactionAction.Removed
);
Check(
    "armor stand container keeps its actor identity",
    armorStandContainer.ActorType == "minecraft:armor_stand"
        && armorStandContainer.ActorId == 101
        && armorStandContainer.ActorRuntimeId == 202UL
        && armorStandContainer.ContainerType == "minecraft:armor_stand"
        && armorStandContainer.Slot == 3
);
Check("armor stand container facing defaults to null", armorStandContainer.Facing is null);
Check(
    "entity container normalizes an empty facing to null",
    new EntityContainerTransactionEvent(
        new FakePlayer(),
        "Overworld",
        0,
        0,
        0,
        "minecraft:armor_stand",
        1,
        2UL,
        "minecraft:armor_stand",
        0,
        "minecraft:stone",
        1,
        ContainerTransactionAction.Added,
        ""
    ).Facing is null
);
Check(
    "entity container rejects a negative slot",
    Throws<ArgumentOutOfRangeException>(() =>
        new EntityContainerTransactionEvent(
            new FakePlayer(),
            "Overworld",
            0,
            0,
            0,
            "minecraft:armor_stand",
            1,
            2UL,
            "minecraft:armor_stand",
            -1,
            "minecraft:stone",
            1,
            ContainerTransactionAction.Added
        )
    )
);
Check(
    "entity container rejects an unknown action",
    Throws<ArgumentOutOfRangeException>(() =>
        new EntityContainerTransactionEvent(
            new FakePlayer(),
            "Overworld",
            0,
            0,
            0,
            "minecraft:armor_stand",
            1,
            2UL,
            "minecraft:armor_stand",
            0,
            "minecraft:stone",
            1,
            (ContainerTransactionAction)99
        )
    )
);
Check(
    "entity container rejects a null player",
    Throws<ArgumentNullException>(() =>
        new EntityContainerTransactionEvent(
            null!,
            "Overworld",
            0,
            0,
            0,
            "minecraft:item_frame",
            0,
            0,
            "minecraft:item_frame",
            0,
            "minecraft:stone",
            1,
            ContainerTransactionAction.Added
        )
    )
);
Check(
    "entity container rejects a null item type",
    Throws<ArgumentNullException>(() =>
        new EntityContainerTransactionEvent(
            new FakePlayer(),
            "Overworld",
            0,
            0,
            0,
            "minecraft:item_frame",
            0,
            0,
            "minecraft:item_frame",
            0,
            null!,
            1,
            ContainerTransactionAction.Added
        )
    )
);

var containerRemoved = new ContainerTransactionEvent(
    new FakePlayer(),
    "Nether",
    1,
    2,
    3,
    "minecraft:dirt",
    2,
    ContainerTransactionAction.Removed
);
Check(
    "container transaction directions stay distinct",
    containerRemoved.Action == ContainerTransactionAction.Removed
        && (int)ContainerTransactionAction.Added == 0
        && (int)ContainerTransactionAction.Removed == 1
);
Check("container transaction container type defaults to empty", containerRemoved.ContainerType == string.Empty);
Check(
    "container transaction rejects a null player",
    Throws<ArgumentNullException>(() =>
        new ContainerTransactionEvent(
            null!,
            "w",
            0,
            0,
            0,
            "minecraft:stone",
            1,
            ContainerTransactionAction.Added
        )
    )
);
Check(
    "container transaction rejects a null world",
    Throws<ArgumentNullException>(() =>
        new ContainerTransactionEvent(
            new FakePlayer(),
            null!,
            0,
            0,
            0,
            "minecraft:stone",
            1,
            ContainerTransactionAction.Added
        )
    )
);
Check(
    "container transaction rejects a null item type",
    Throws<ArgumentNullException>(() =>
        new ContainerTransactionEvent(
            new FakePlayer(),
            "w",
            0,
            0,
            0,
            null!,
            1,
            ContainerTransactionAction.Added
        )
    )
);
Check(
    "container transaction rejects a null container type",
    Throws<ArgumentNullException>(() =>
        new ContainerTransactionEvent(
            new FakePlayer(),
            "w",
            0,
            0,
            0,
            "minecraft:stone",
            1,
            ContainerTransactionAction.Added,
            null!
        )
    )
);
Check(
    "container transaction rejects an unknown action",
    Throws<ArgumentOutOfRangeException>(() =>
        new ContainerTransactionEvent(
            new FakePlayer(),
            "w",
            0,
            0,
            0,
            "minecraft:stone",
            1,
            (ContainerTransactionAction)99
        )
    )
);
Check(
    "join rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerJoinEvent(null!))
);
Check(
    "leave rejects a null player",
    Throws<ArgumentNullException>(() => new PlayerLeaveEvent(null!))
);
Check("join keeps its player", new PlayerJoinEvent(new FakePlayer()).Player.Name == "Steve");

// Block events: the snapshot carries identity, coordinates, type and a sorted state copy.
var states = new Dictionary<string, object>
{
    ["stone_type"] = "stone",
    ["slot"] = 1,
    ["lit"] = true,
};
var breakEvent = new BlockBreakEvent(
    new FakePlayer(),
    "minecraft:overworld",
    3,
    64,
    -7,
    "minecraft:stone",
    states
);
Check("break keeps its player", breakEvent.Player.Name == "Steve");
Check("break keeps its world", breakEvent.World == "minecraft:overworld");
Check("break keeps its coordinates", breakEvent.X == 3 && breakEvent.Y == 64 && breakEvent.Z == -7);
Check("break keeps its type", breakEvent.BlockType == "minecraft:stone");
Check("break keeps its states", breakEvent.BlockStates.Count == 3 && (string)breakEvent.BlockStates["stone_type"] == "stone");
Check(
    "break defaults to no held item",
    !breakEvent.HasItem && breakEvent.ItemType == string.Empty
);
Check(
    "break state JSON is sorted",
    breakEvent.BlockStatesJson == """{"lit":true,"slot":1,"stone_type":"stone"}"""
);
states["stone_type"] = "dirt";
Check("break copies the source states", (string)breakEvent.BlockStates["stone_type"] == "stone");
Check("break starts uncancelled", !breakEvent.IsCancelled);
breakEvent.Cancel();
Check("break cancels", breakEvent.IsCancelled);
var placeEvent = new BlockPlaceEvent(
    new FakePlayer(),
    "minecraft:nether",
    -2,
    80,
    9,
    "minecraft:oak_log"
);
Check("place keeps its player", placeEvent.Player.Name == "Steve");
Check("place keeps its world", placeEvent.World == "minecraft:nether");
Check("place keeps its coordinates", placeEvent.X == -2 && placeEvent.Y == 80 && placeEvent.Z == 9);
Check("place keeps its type", placeEvent.BlockType == "minecraft:oak_log");
Check("place defaults to empty states", placeEvent.BlockStates.Count == 0 && placeEvent.BlockStatesJson is null);
Check(
    "place defaults to no held item",
    !placeEvent.HasItem && placeEvent.ItemType == string.Empty
);
var breakWithItem = new BlockBreakEvent(
    new FakePlayer(),
    "minecraft:overworld",
    1,
    2,
    3,
    "minecraft:stone",
    null,
    true,
    "minecraft:iron_pickaxe"
);
Check(
    "break keeps its held item",
    breakWithItem.HasItem && breakWithItem.ItemType == "minecraft:iron_pickaxe"
);
var breakNoItemWithType = new BlockBreakEvent(
    new FakePlayer(),
    "minecraft:overworld",
    1,
    2,
    3,
    "minecraft:stone",
    null,
    false,
    "minecraft:iron_pickaxe"
);
Check(
    "break clears the item type when no item is held",
    !breakNoItemWithType.HasItem && breakNoItemWithType.ItemType == string.Empty
);
var placeWithItem = new BlockPlaceEvent(
    new FakePlayer(),
    "minecraft:overworld",
    1,
    2,
    3,
    "minecraft:oak_log",
    null,
    true,
    "minecraft:oak_log"
);
Check(
    "place keeps its held item",
    placeWithItem.HasItem && placeWithItem.ItemType == "minecraft:oak_log"
);
var placeNoItemWithType = new BlockPlaceEvent(
    new FakePlayer(),
    "minecraft:overworld",
    1,
    2,
    3,
    "minecraft:oak_log",
    null,
    false,
    "minecraft:oak_log"
);
Check(
    "place clears the item type when no item is held",
    !placeNoItemWithType.HasItem && placeNoItemWithType.ItemType == string.Empty
);
Check(
    "place defaults to no adjacent blocks",
    placeEvent.ReplacedBlock is null && placeEvent.AgainstBlock is null
);
var replacedStates = new Dictionary<string, object> { ["stage"] = 1, ["half"] = "bottom" };
var replacedSnapshot = new BlockSnapshot(1, 2, 3, "minecraft:water", replacedStates);
var againstSnapshot = new BlockSnapshot(
    1,
    1,
    3,
    "minecraft:stone",
    new Dictionary<string, object> { ["lit"] = true }
);
var placeWithBlocks = new BlockPlaceEvent(
    new FakePlayer(),
    "minecraft:overworld",
    1,
    2,
    3,
    "minecraft:oak_log",
    null,
    false,
    null,
    replacedSnapshot,
    againstSnapshot
);
Check(
    "place keeps its replaced block",
    placeWithBlocks.ReplacedBlock is { X: 1, Y: 2, Z: 3, BlockType: "minecraft:water" }
        && placeWithBlocks.ReplacedBlock.BlockStates["stage"] is 1
        && placeWithBlocks.ReplacedBlock.BlockStatesJson
            == """{"half":"bottom","stage":1}"""
);
Check(
    "place keeps its against block",
    placeWithBlocks.AgainstBlock is { X: 1, Y: 1, Z: 3, BlockType: "minecraft:stone" }
        && placeWithBlocks.AgainstBlock.BlockStates["lit"] is true
        && placeWithBlocks.AgainstBlock.BlockStatesJson == """{"lit":true}"""
);
replacedStates["stage"] = 9;
Check(
    "block snapshots copy the source states",
    placeWithBlocks.ReplacedBlock?.BlockStates["stage"] is 1
);
Check(
    "block snapshots default to empty states",
    new BlockSnapshot(0, 0, 0, "minecraft:air") is
    {
        BlockStates.Count: 0,
        BlockStatesJson: null
    }
);
Check(
    "block snapshots reject a null type",
    Throws<ArgumentNullException>(() => new BlockSnapshot(0, 0, 0, null!))
);
placeEvent.Cancel();
Check("place cancels", placeEvent.IsCancelled);
Check(
    "break rejects a null player",
    Throws<ArgumentNullException>(() => new BlockBreakEvent(null!, "w", 0, 0, 0, "t"))
);
Check(
    "break rejects a null world",
    Throws<ArgumentNullException>(() => new BlockBreakEvent(new FakePlayer(), null!, 0, 0, 0, "t"))
);
Check(
    "break rejects a null type",
    Throws<ArgumentNullException>(() => new BlockBreakEvent(new FakePlayer(), "w", 0, 0, 0, null!))
);
Check(
    "place rejects a null player",
    Throws<ArgumentNullException>(() => new BlockPlaceEvent(null!, "w", 0, 0, 0, "t"))
);
Check(
    "place rejects a null world",
    Throws<ArgumentNullException>(() => new BlockPlaceEvent(new FakePlayer(), null!, 0, 0, 0, "t"))
);
Check(
    "place rejects a null type",
    Throws<ArgumentNullException>(() => new BlockPlaceEvent(new FakePlayer(), "w", 0, 0, 0, null!))
);
Check(
    "block events reject a null state value",
    Throws<ArgumentException>(() =>
        new BlockBreakEvent(
            new FakePlayer(),
            "w",
            0,
            0,
            0,
            "t",
            new Dictionary<string, object> { ["x"] = null! }
        )
    )
);

// Entity lifecycle and explosion events: layered spawn data, observation-only remove and cancels.
var spawnEvent = new EntitySpawnEvent(
    "minecraft:zombie",
    42,
    "minecraft:overworld",
    10,
    64,
    -5
);
Check(
    "spawn keeps its entity fields",
    spawnEvent is
    {
        EntityType: "minecraft:zombie",
        EntityId: 42,
        World: "minecraft:overworld",
        X: 10,
        Y: 64,
        Z: -5
    }
);
Check("spawn starts uncancelled", !spawnEvent.IsCancelled);
spawnEvent.Cancel();
Check("spawn cancels", spawnEvent.IsCancelled);
var fallbackSpawn = new EntitySpawnEvent(string.Empty, 0, string.Empty, 0, 0, 0);
Check(
    "spawn allows empty carrier fields",
    fallbackSpawn is { EntityType: "", EntityId: 0, World: "" }
);
Check(
    "spawn rejects a null entity type",
    Throws<ArgumentNullException>(() => new EntitySpawnEvent(null!, 0, "w", 0, 0, 0))
);
Check(
    "spawn rejects a null world",
    Throws<ArgumentNullException>(() => new EntitySpawnEvent("t", 0, null!, 0, 0, 0))
);

var removeEvent = new EntityRemoveEvent(
    "minecraft:armor_stand",
    77,
    "minecraft:the_end",
    1,
    2,
    3
);
Check(
    "remove keeps its entity fields",
    removeEvent is
    {
        EntityType: "minecraft:armor_stand",
        EntityId: 77,
        World: "minecraft:the_end",
        X: 1,
        Y: 2,
        Z: 3
    }
);
Check(
    "remove is observation only",
    removeEvent is ExtensionEvent and not CancellableExtensionEvent
);
Check(
    "remove rejects a null entity type",
    Throws<ArgumentNullException>(() => new EntityRemoveEvent(null!, 0, "w", 0, 0, 0))
);
Check(
    "remove rejects a null world",
    Throws<ArgumentNullException>(() => new EntityRemoveEvent("t", 0, null!, 0, 0, 0))
);

var explodeEvent = new EntityExplodeEvent("minecraft:creeper", 9, "minecraft:nether", -1, 70, 4);
Check(
    "entity explode keeps its fields",
    explodeEvent is
    {
        EntityType: "minecraft:creeper",
        EntityId: 9,
        World: "minecraft:nether",
        X: -1,
        Y: 70,
        Z: 4
    }
);
Check("entity explode starts uncancelled", !explodeEvent.IsCancelled);
explodeEvent.Cancel();
Check("entity explode cancels", explodeEvent.IsCancelled);
Check(
    "entity explode rejects a null entity type",
    Throws<ArgumentNullException>(() => new EntityExplodeEvent(null!, 0, "w", 0, 0, 0))
);
Check(
    "entity explode rejects a null world",
    Throws<ArgumentNullException>(() => new EntityExplodeEvent("t", 0, null!, 0, 0, 0))
);

var explodeStates = new Dictionary<string, object>
{
    ["part"] = "foot",
    ["occupied"] = false,
};
var blockExplodeEvent = new BlockExplodeEvent(
    "minecraft:overworld",
    2,
    64,
    8,
    "minecraft:bed",
    explodeStates
);
Check(
    "block explode keeps its snapshot",
    blockExplodeEvent is
    {
        World: "minecraft:overworld",
        X: 2,
        Y: 64,
        Z: 8,
        BlockType: "minecraft:bed"
    }
        && blockExplodeEvent.BlockStates.Count == 2
        && (string)blockExplodeEvent.BlockStates["part"] == "foot"
        && blockExplodeEvent.BlockStates["occupied"] is false
        && blockExplodeEvent.BlockStatesJson
            == """{"occupied":false,"part":"foot"}"""
);
explodeStates["part"] = "head";
Check(
    "block explode copies the source states",
    (string)blockExplodeEvent.BlockStates["part"] == "foot"
);
Check("block explode starts uncancelled", !blockExplodeEvent.IsCancelled);
blockExplodeEvent.Cancel();
Check("block explode cancels", blockExplodeEvent.IsCancelled);
Check(
    "block explode defaults to empty states",
    new BlockExplodeEvent("w", 0, 0, 0, "t") is
    {
        BlockStates.Count: 0,
        BlockStatesJson: null
    }
);
Check(
    "block explode rejects a null world",
    Throws<ArgumentNullException>(() => new BlockExplodeEvent(null!, 0, 0, 0, "t"))
);
Check(
    "block explode rejects a null type",
    Throws<ArgumentNullException>(() => new BlockExplodeEvent("w", 0, 0, 0, null!))
);

var cookStates = new Dictionary<string, object>
{
    ["lit"] = true,
    ["cooking"] = 1,
};
var blockCookEvent = new BlockCookEvent(
    "minecraft:overworld",
    4,
    65,
    9,
    "minecraft:campfire",
    cookStates,
    "minecraft:beef",
    2,
    "minecraft:cooked_beef",
    2
);
Check(
    "block cook keeps its block and item snapshots",
    blockCookEvent is
    {
        World: "minecraft:overworld",
        X: 4,
        Y: 65,
        Z: 9,
        BlockType: "minecraft:campfire",
        SourceItemType: "minecraft:beef",
        SourceAmount: 2,
        ResultItemType: "minecraft:cooked_beef",
        ResultAmount: 2,
    }
        && blockCookEvent.BlockStates.Count == 2
        && (bool)blockCookEvent.BlockStates["lit"]
        && (int)blockCookEvent.BlockStates["cooking"] == 1
        && blockCookEvent.BlockStatesJson == """{"cooking":1,"lit":true}"""
);
cookStates["lit"] = false;
Check(
    "block cook copies the source states",
    (bool)blockCookEvent.BlockStates["lit"]
);
Check("block cook starts uncancelled", !blockCookEvent.IsCancelled);
blockCookEvent.Cancel();
Check("block cook cancels", blockCookEvent.IsCancelled);
Check(
    "block cook defaults to empty states and items",
    new BlockCookEvent("w", 0, 0, 0, "t") is
    {
        BlockStates.Count: 0,
        BlockStatesJson: null,
        SourceItemType: "",
        SourceAmount: 0,
        ResultItemType: "",
        ResultAmount: 0,
    }
);
Check(
    "block cook rejects a null world",
    Throws<ArgumentNullException>(() => new BlockCookEvent(null!, 0, 0, 0, "t"))
);
Check(
    "block cook rejects a null type",
    Throws<ArgumentNullException>(() => new BlockCookEvent("w", 0, 0, 0, null!))
);
Check(
    "block cook rejects a null source type",
    Throws<ArgumentNullException>(() => new BlockCookEvent("w", 0, 0, 0, "t", null, null!))
);
Check(
    "block cook rejects a null result type",
    Throws<ArgumentNullException>(() =>
        new BlockCookEvent("w", 0, 0, 0, "t", null, "", 0, null!)
    )
);

var pistonStates = new Dictionary<string, object> { ["facing_direction"] = 4 };
var pistonExtendEvent = new BlockPistonExtendEvent(
    "minecraft:overworld",
    8,
    64,
    12,
    "minecraft:piston",
    BlockFace.East,
    pistonStates
);
Check(
    "piston extend keeps its block snapshot and direction",
    pistonExtendEvent is
    {
        World: "minecraft:overworld",
        X: 8,
        Y: 64,
        Z: 12,
        BlockType: "minecraft:piston",
        Direction: BlockFace.East,
    }
        && pistonExtendEvent.BlockStates.Count == 1
        && (int)pistonExtendEvent.BlockStates["facing_direction"] == 4
        && pistonExtendEvent.BlockStatesJson == """{"facing_direction":4}"""
);
pistonStates["facing_direction"] = 2;
Check(
    "piston extend copies the source states",
    (int)pistonExtendEvent.BlockStates["facing_direction"] == 4
);
Check("piston extend starts uncancelled", !pistonExtendEvent.IsCancelled);
pistonExtendEvent.Cancel();
Check("piston extend cancels", pistonExtendEvent.IsCancelled);
Check(
    "piston extend defaults to empty states and allows unknown direction",
    new BlockPistonExtendEvent("w", 0, 0, 0, "t", BlockFace.Unknown) is
    {
        Direction: BlockFace.Unknown,
        BlockStates.Count: 0,
        BlockStatesJson: null,
    }
);
Check(
    "piston extend rejects a null world",
    Throws<ArgumentNullException>(() =>
        new BlockPistonExtendEvent(null!, 0, 0, 0, "t", BlockFace.Up)
    )
);
Check(
    "piston extend rejects a null type",
    Throws<ArgumentNullException>(() =>
        new BlockPistonExtendEvent("w", 0, 0, 0, null!, BlockFace.Up)
    )
);
Check(
    "piston extend rejects an unknown face value",
    Throws<ArgumentOutOfRangeException>(() =>
        new BlockPistonExtendEvent("w", 0, 0, 0, "t", (BlockFace)99)
    )
);

var pistonRetractEvent = new BlockPistonRetractEvent(
    "minecraft:overworld",
    8,
    64,
    12,
    "minecraft:sticky_piston",
    BlockFace.West,
    new Dictionary<string, object> { ["facing_direction"] = 5 }
);
Check(
    "piston retract keeps its block snapshot and direction",
    pistonRetractEvent is
    {
        World: "minecraft:overworld",
        X: 8,
        Y: 64,
        Z: 12,
        BlockType: "minecraft:sticky_piston",
        Direction: BlockFace.West,
    }
        && pistonRetractEvent.BlockStates.Count == 1
        && (int)pistonRetractEvent.BlockStates["facing_direction"] == 5
        && pistonRetractEvent.BlockStatesJson == """{"facing_direction":5}"""
);
Check("piston retract starts uncancelled", !pistonRetractEvent.IsCancelled);
pistonRetractEvent.Cancel();
Check("piston retract cancels", pistonRetractEvent.IsCancelled);
Check(
    "piston retract defaults to empty states",
    new BlockPistonRetractEvent("w", 0, 0, 0, "t", BlockFace.Down) is
    {
        Direction: BlockFace.Down,
        BlockStates.Count: 0,
        BlockStatesJson: null,
    }
);
Check(
    "piston retract rejects a null world",
    Throws<ArgumentNullException>(() =>
        new BlockPistonRetractEvent(null!, 0, 0, 0, "t", BlockFace.Down)
    )
);
Check(
    "piston retract rejects a null type",
    Throws<ArgumentNullException>(() =>
        new BlockPistonRetractEvent("w", 0, 0, 0, null!, BlockFace.Down)
    )
);
Check(
    "piston retract rejects an unknown face value",
    Throws<ArgumentOutOfRangeException>(() =>
        new BlockPistonRetractEvent("w", 0, 0, 0, "t", (BlockFace)(-2))
    )
);

var leavesStates = new Dictionary<string, object>
{
    ["persistent_bit"] = false,
    ["update_bit"] = true,
};
var leavesDecayEvent = new LeavesDecayEvent(
    "minecraft:overworld",
    16,
    70,
    20,
    "minecraft:oak_leaves",
    leavesStates
);
Check(
    "leaves decay keeps its block snapshot",
    leavesDecayEvent is
    {
        World: "minecraft:overworld",
        X: 16,
        Y: 70,
        Z: 20,
        BlockType: "minecraft:oak_leaves",
    }
        && leavesDecayEvent.BlockStates.Count == 2
        && !(bool)leavesDecayEvent.BlockStates["persistent_bit"]
        && (bool)leavesDecayEvent.BlockStates["update_bit"]
        && leavesDecayEvent.BlockStatesJson
            == """{"persistent_bit":false,"update_bit":true}"""
);
leavesStates["update_bit"] = false;
Check(
    "leaves decay copies the source states",
    (bool)leavesDecayEvent.BlockStates["update_bit"]
);
Check("leaves decay starts uncancelled", !leavesDecayEvent.IsCancelled);
leavesDecayEvent.Cancel();
Check("leaves decay cancels", leavesDecayEvent.IsCancelled);
Check(
    "leaves decay defaults to empty states",
    new LeavesDecayEvent("w", 0, 0, 0, "t") is
    {
        BlockStates.Count: 0,
        BlockStatesJson: null,
    }
);
Check(
    "leaves decay rejects a null world",
    Throws<ArgumentNullException>(() => new LeavesDecayEvent(null!, 0, 0, 0, "t"))
);
Check(
    "leaves decay rejects a null type",
    Throws<ArgumentNullException>(() => new LeavesDecayEvent("w", 0, 0, 0, null!))
);

var knockbackEvent = new EntityKnockbackEvent(
    "minecraft:zombie",
    12,
    "minecraft:overworld",
    1,
    64,
    2,
    "minecraft:player",
    7,
    new Vector3(0.5f, 0.4f, -0.3f)
);
Check(
    "knockback keeps its entity, source and vector fields",
    knockbackEvent is
    {
        EntityType: "minecraft:zombie",
        EntityId: 12,
        World: "minecraft:overworld",
        X: 1,
        Y: 64,
        Z: 2,
        SourceEntityType: "minecraft:player",
        SourceEntityId: 7
    }
        && knockbackEvent.Knockback == new Vector3(0.5f, 0.4f, -0.3f)
);
Check("knockback starts uncancelled", !knockbackEvent.IsCancelled);
knockbackEvent.Cancel();
Check("knockback cancels", knockbackEvent.IsCancelled);
var fallbackKnockback = new EntityKnockbackEvent("t", 0, "w", 0, 0, 0, null!);
Check(
    "knockback allows empty source fields and defaults the vector",
    fallbackKnockback is { SourceEntityType: "", SourceEntityId: 0 }
        && fallbackKnockback.Knockback == Vector3.Zero
);
Check(
    "knockback rejects a null entity type",
    Throws<ArgumentNullException>(() => new EntityKnockbackEvent(null!, 0, "w", 0, 0, 0))
);
Check(
    "knockback rejects a null world",
    Throws<ArgumentNullException>(() => new EntityKnockbackEvent("t", 0, null!, 0, 0, 0))
);

var actorFrom = new PlayerLocation("minecraft:overworld", 1.5f, 64.0f, 2.5f, 90.0f, 10.0f);
var actorTo = new PlayerLocation("minecraft:overworld", 20.0f, 65.0f, -4.0f, 180.0f, 0.0f);
var actorTeleportEvent = new EntityTeleportEvent("minecraft:cow", 33, actorFrom, actorTo);
Check(
    "actor teleport keeps its entity and locations",
    actorTeleportEvent is { EntityType: "minecraft:cow", EntityId: 33 }
        && ReferenceEquals(actorTeleportEvent.From, actorFrom)
        && ReferenceEquals(actorTeleportEvent.To, actorTo)
);
Check("actor teleport starts uncancelled", !actorTeleportEvent.IsCancelled);
actorTeleportEvent.Cancel();
Check("actor teleport cancels", actorTeleportEvent.IsCancelled);
var actorReplacementTo = new PlayerLocation("minecraft:nether", 7.0f, 70.0f, 8.0f);
actorTeleportEvent.To = actorReplacementTo;
Check(
    "actor teleport accepts a replacement destination",
    ReferenceEquals(actorTeleportEvent.To, actorReplacementTo)
);
Check(
    "actor teleport rejects a null From replacement",
    Throws<ArgumentNullException>(() => actorTeleportEvent.From = null!)
);
Check(
    "actor teleport rejects a null To replacement",
    Throws<ArgumentNullException>(() => actorTeleportEvent.To = null!)
);
Check(
    "actor teleport rejects a null entity type",
    Throws<ArgumentNullException>(() => new EntityTeleportEvent(null!, 0, actorFrom, actorTo))
);
Check(
    "actor teleport rejects a null From",
    Throws<ArgumentNullException>(() => new EntityTeleportEvent("t", 0, null!, actorTo))
);
Check(
    "actor teleport rejects a null To",
    Throws<ArgumentNullException>(() => new EntityTeleportEvent("t", 0, actorFrom, null!))
);

// Player interaction: block clicks carry the block snapshot, air clicks carry no block; both cancel.
var interactStates = new Dictionary<string, object> { ["stone_type"] = "stone" };
var interactEvent = new PlayerInteractEvent(
    new FakePlayer(),
    PlayerInteractAction.LeftClickBlock,
    "minecraft:overworld",
    4,
    65,
    -8,
    "minecraft:stone",
    interactStates
);
Check("interact keeps its player", interactEvent.Player.Name == "Steve");
Check("interact keeps its action", interactEvent.Action == PlayerInteractAction.LeftClickBlock);
Check("interact knows it has a block", interactEvent.HasBlock);
Check("interact keeps its world", interactEvent.World == "minecraft:overworld");
Check(
    "interact keeps its coordinates",
    interactEvent.X == 4 && interactEvent.Y == 65 && interactEvent.Z == -8
);
Check("interact keeps its type", interactEvent.BlockType == "minecraft:stone");
Check(
    "interact keeps its states",
    interactEvent.BlockStates.Count == 1
        && (string)interactEvent.BlockStates["stone_type"] == "stone"
        && interactEvent.BlockStatesJson == """{"stone_type":"stone"}"""
);
interactStates["stone_type"] = "dirt";
Check("interact copies the source states", (string)interactEvent.BlockStates["stone_type"] == "stone");
Check("interact starts uncancelled", !interactEvent.IsCancelled);
Check("interact defaults the face to unknown", interactEvent.Face == BlockFace.Unknown);
Check("interact defaults the clicked position to null", interactEvent.ClickedPosition is null);
Check(
    "interact defaults to no held item",
    !interactEvent.HasItem && interactEvent.ItemType == string.Empty
);
interactEvent.Cancel();
Check("interact cancels", interactEvent.IsCancelled);

var clickedInteract = new PlayerInteractEvent(
    new FakePlayer(),
    PlayerInteractAction.RightClickBlock,
    "minecraft:overworld",
    4,
    65,
    -8,
    "minecraft:stone",
    null,
    BlockFace.Up,
    new Vector3(0.25f, 1f, 0.75f),
    true,
    "minecraft:diamond_pickaxe"
);
Check("interact keeps its face", clickedInteract.Face == BlockFace.Up);
Check(
    "interact keeps its clicked position",
    clickedInteract.ClickedPosition == new Vector3(0.25f, 1f, 0.75f)
);
Check(
    "interact keeps its held item",
    clickedInteract.HasItem && clickedInteract.ItemType == "minecraft:diamond_pickaxe"
);
Check(
    "interact face values match the carrier codes",
    (int)BlockFace.Down == 0
        && (int)BlockFace.Up == 1
        && (int)BlockFace.North == 2
        && (int)BlockFace.South == 3
        && (int)BlockFace.West == 4
        && (int)BlockFace.East == 5
        && (int)BlockFace.Unknown == -1
);

var airInteract = new PlayerInteractEvent(
    new FakePlayer(),
    PlayerInteractAction.RightClickAir,
    "minecraft:the_end"
);
Check("air interact keeps its action", airInteract.Action == PlayerInteractAction.RightClickAir);
Check("air interact has no block", !airInteract.HasBlock);
Check("air interact keeps its world", airInteract.World == "minecraft:the_end");
Check("air interact coordinates are zero", airInteract.X == 0 && airInteract.Y == 0 && airInteract.Z == 0);
Check("air interact block type is empty", airInteract.BlockType == string.Empty);
Check(
    "air interact states are empty",
    airInteract.BlockStates.Count == 0 && airInteract.BlockStatesJson is null
);
Check("air interact face is unknown", airInteract.Face == BlockFace.Unknown);
Check("air interact clicked position is null", airInteract.ClickedPosition is null);
Check(
    "air interact defaults to no held item",
    !airInteract.HasItem && airInteract.ItemType == string.Empty
);
var airWithItem = new PlayerInteractEvent(
    new FakePlayer(),
    PlayerInteractAction.RightClickAir,
    "minecraft:overworld",
    true,
    "minecraft:shield"
);
Check(
    "air interact keeps its held item",
    airWithItem.HasItem
        && airWithItem.ItemType == "minecraft:shield"
        && airWithItem.Face == BlockFace.Unknown
        && airWithItem.ClickedPosition is null
);
var noItemWithType = new PlayerInteractEvent(
    new FakePlayer(),
    PlayerInteractAction.RightClickBlock,
    "w",
    0,
    0,
    0,
    "t",
    null,
    BlockFace.Down,
    null,
    false,
    "minecraft:stone"
);
Check(
    "an absent item clears the item type",
    !noItemWithType.HasItem && noItemWithType.ItemType == string.Empty
);
Check(
    "interact rejects an unknown face",
    Throws<ArgumentOutOfRangeException>(() =>
        new PlayerInteractEvent(
            new FakePlayer(),
            PlayerInteractAction.RightClickBlock,
            "w",
            0,
            0,
            0,
            "t",
            null,
            (BlockFace)99,
            null
        )
    )
);
Check(
    "endstone faces map onto the contract",
    EndstoneEventPublisher.MapFace(0) == BlockFace.Down
        && EndstoneEventPublisher.MapFace(1) == BlockFace.Up
        && EndstoneEventPublisher.MapFace(2) == BlockFace.North
        && EndstoneEventPublisher.MapFace(3) == BlockFace.South
        && EndstoneEventPublisher.MapFace(4) == BlockFace.West
        && EndstoneEventPublisher.MapFace(5) == BlockFace.East
        && EndstoneEventPublisher.MapFace(-1) == BlockFace.Unknown
        && EndstoneEventPublisher.MapFace(99) == BlockFace.Unknown
);
unsafe
{
    sbyte[] llFaces = [-1, 0, 1, 2, 3, 4, 5, 42];
    BlockFace[] expected = [
        BlockFace.Unknown,
        BlockFace.Down,
        BlockFace.Up,
        BlockFace.North,
        BlockFace.South,
        BlockFace.West,
        BlockFace.East,
        BlockFace.Unknown,
    ];
    var mapped = true;
    for (var i = 0; i < llFaces.Length; i++)
    {
        fixed (sbyte* p = &llFaces[i])
        {
            mapped &= LeviLaminaEventPublisher.ReadFace((nint)p) == expected[i];
        }
    }

    Check("levilamina faces map onto the contract", mapped);
    Check("levilamina missing face pointer is unknown", LeviLaminaEventPublisher.ReadFace(null) == BlockFace.Unknown);
    Check("levilamina zero face pointer is unknown", LeviLaminaEventPublisher.ReadFace(0) == BlockFace.Unknown);
    Check(
        "levilamina against position is one step along the clicked face",
        LeviLaminaEventPublisher.AgainstPosition(10, 20, 30, BlockFace.Down) is (10, 21, 30)
            && LeviLaminaEventPublisher.AgainstPosition(10, 20, 30, BlockFace.Up) is (10, 19, 30)
            && LeviLaminaEventPublisher.AgainstPosition(10, 20, 30, BlockFace.North) is (10, 20, 31)
            && LeviLaminaEventPublisher.AgainstPosition(10, 20, 30, BlockFace.South) is (10, 20, 29)
            && LeviLaminaEventPublisher.AgainstPosition(10, 20, 30, BlockFace.West) is (11, 20, 30)
            && LeviLaminaEventPublisher.AgainstPosition(10, 20, 30, BlockFace.East) is (9, 20, 30)
            && LeviLaminaEventPublisher.AgainstPosition(10, 20, 30, BlockFace.Unknown) is null
    );
    var pendingServerLoad = 0;
    Check(
        "levilamina server load waits for a tick after start",
        !LeviLaminaEventPublisher.TryTakePendingServerLoad(ref pendingServerLoad)
            && !LeviLaminaEventPublisher.TryTakePendingServerLoad(ref pendingServerLoad)
    );
    pendingServerLoad = 1;
    Check(
        "levilamina server load is taken by one tick only",
        LeviLaminaEventPublisher.TryTakePendingServerLoad(ref pendingServerLoad)
            && !LeviLaminaEventPublisher.TryTakePendingServerLoad(ref pendingServerLoad)
    );
}
// LeviLamina drop: the shim's record layout, decision write-back and service mapping.
Check(
    "the LeviLamina drop record is 32 bytes",
    Marshal.SizeOf<NativeDropEvent>() == 32
        && Marshal.OffsetOf<NativeDropEvent>(nameof(NativeDropEvent.Size)) == 0
        && Marshal.OffsetOf<NativeDropEvent>(nameof(NativeDropEvent.Version)) == 4
        && Marshal.OffsetOf<NativeDropEvent>(nameof(NativeDropEvent.Player)) == 8
        && Marshal.OffsetOf<NativeDropEvent>(nameof(NativeDropEvent.Item)) == 16
        && Marshal.OffsetOf<NativeDropEvent>(nameof(NativeDropEvent.Cancel)) == 24
        && Marshal.OffsetOf<NativeDropEvent>(nameof(NativeDropEvent.Reserved)) == 28
);
unsafe
{
    var nativeDrop = new NativeDropEvent
    {
        Size = 32,
        Version = 1,
        Player = 0x7000,
        Item = 0x8000,
    };
    var decodedDrop = LeviLaminaDropBridge.Decode(nativeDrop);
    Check(
        "the LeviLamina drop record decodes its borrowed pointers",
        decodedDrop.Player == 0x7000 && decodedDrop.Item == 0x8000 && !decodedDrop.Cancel
    );
    decodedDrop.Cancel = true;
    var dropPointer = stackalloc NativeDropEvent[1];
    dropPointer[0] = nativeDrop;
    LeviLaminaDropBridge.WriteDecision(dropPointer, decodedDrop);
    Check(
        "a LeviLamina drop decision writes cancel back",
        dropPointer[0].Cancel == 1 && dropPointer[0].Player == 0x7000
    );
}

var llDropBus = new FakeEventBus();
var llDropBridge = new FakeLeviLaminaDropBridge();
var llDropLogs = new List<string>();
var llDropService = new LeviLaminaDropService(
    llDropBridge,
    llDropBus,
    llDropLogs.Add,
    record =>
        record.Item == 0x8000
            ? new PlayerDropItemEvent(
                new NamedPlayerView("Alex", "12345"),
                "Overworld",
                1,
                64,
                2,
                "minecraft:diamond_sword",
                1,
                new ItemMetaSnapshot(7, "Excalibur", ["Lore one"]),
                -1
            )
            : null
);
llDropService.Start();
Check("the LeviLamina drop service attaches its bridge", llDropBridge.AttachCount == 1);
var llDropRecord = new LeviLaminaDropRecord { Player = 0x7000, Item = 0x8000 };
llDropBridge.Emit(llDropRecord);
var llDropEvent = llDropBus.Published.OfType<PlayerDropItemEvent>().Last();
Check(
    "a LeviLamina drop publishes the contract with metadata",
    llDropEvent.Player.Name == "Alex"
        && llDropEvent.Player.Xuid == "12345"
        && llDropEvent is
        {
            World: "Overworld",
            X: 1,
            Y: 64,
            Z: 2,
            ItemType: "minecraft:diamond_sword",
            Amount: 1,
            Slot: -1,
        }
        && llDropEvent.Meta is { Data: 7, DisplayName: "Excalibur" }
        && llDropEvent.Meta.Lore is ["Lore one"]
        && !llDropRecord.Cancel
);
var llSkippedRecord = new LeviLaminaDropRecord { Player = 0x7000, Item = 0x8001 };
llDropBridge.Emit(llSkippedRecord);
Check(
    "an unmappable LeviLamina drop is left uncancelled",
    !llSkippedRecord.Cancel
        && llDropBus.Published.OfType<PlayerDropItemEvent>().Count() == 1
);
using (llDropBus.Subscribe<PlayerDropItemEvent>(contract => contract.Cancel()))
{
    var llCancelledRecord = new LeviLaminaDropRecord { Player = 0x7000, Item = 0x8000 };
    llDropBridge.Emit(llCancelledRecord);
    Check("a cancelled LeviLamina drop writes cancel back", llCancelledRecord.Cancel);
}
llDropService.Stop();
llDropService.Stop();
Check("stopping the LeviLamina drop service detaches once", llDropBridge.DetachCount == 1);

var throwingDropBridge = new FakeLeviLaminaDropBridge();
var throwingDropService = new LeviLaminaDropService(
    throwingDropBridge,
    llDropBus,
    llDropLogs.Add,
    _ => throw new InvalidOperationException("boom")
);
throwingDropService.Start();
var throwingDropRecord = new LeviLaminaDropRecord { Player = 0x7000, Item = 0x8000, Cancel = true };
throwingDropBridge.Emit(throwingDropRecord);
Check(
    "a throwing LeviLamina drop mapper leaves the drop allowed",
    !throwingDropRecord.Cancel && llDropLogs.Count > 0
);
throwingDropService.Stop();

var refusingDropBridge = new FakeLeviLaminaDropBridge
{
    AttachResult = -1,
    LastErrorText = "busy",
};
var refusingDropService = new LeviLaminaDropService(
    refusingDropBridge,
    llDropBus,
    llDropLogs.Add
);
var refusedDropStart = Throws<InvalidOperationException>(() => refusingDropService.Start());
refusingDropService.Stop();
Check(
    "a refused LeviLamina drop attach throws with the shim error",
    refusedDropStart && refusingDropBridge.AttachCount == 1
);

// LeviLamina entity hooks: record layout, decision write-back and service mapping.
Check(
    "the LeviLamina entity record is 248 bytes",
    Marshal.SizeOf<NativeEntityEvent>() == 248
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.Size)) == 0
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.Version)) == 4
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.Kind)) == 8
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.Cancel)) == 12
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.Actor)) == 16
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.X)) == 24
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.Y)) == 28
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.Z)) == 32
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.Reserved)) == 36
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.EntityId)) == 40
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.World)) == 48
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.EntityType)) == 64
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.BlockType)) == 80
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.BlockStates)) == 96
);
Check(
    "the LeviLamina entity v2 fields start at offset 112",
    Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.SourceEntityId)) == 112
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.SourceEntityType)) == 120
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.KnockbackX)) == 136
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.KnockbackY)) == 140
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.KnockbackZ)) == 144
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.FromX)) == 148
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.FromY)) == 152
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.FromZ)) == 156
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.FromYaw)) == 160
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.FromPitch)) == 164
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.ToX)) == 168
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.ToY)) == 172
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.ToZ)) == 176
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.ToYaw)) == 180
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.ToPitch)) == 184
);
Check(
    "the LeviLamina entity v3 fields start at offset 192",
    Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.SourceItemType)) == 192
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.ResultItemType)) == 208
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.Direction)) == 224
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.SourceAmount)) == 228
        && Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.ResultAmount)) == 232
);
Check(
    "the LeviLamina entity v4 state sits at offset 240",
    Marshal.OffsetOf<NativeEntityEvent>(nameof(NativeEntityEvent.State)) == 240
);
unsafe
{
    var worldText = Encoding.UTF8.GetBytes("Overworld");
    var entityText = Encoding.UTF8.GetBytes("minecraft:creeper");
    var blockText = Encoding.UTF8.GetBytes("minecraft:bed");
    var statesText = Encoding.UTF8.GetBytes("{\"occupied\":false}");
    fixed (byte* worldPointer = worldText)
    fixed (byte* entityPointer = entityText)
    fixed (byte* blockPointer = blockText)
    fixed (byte* statesPointer = statesText)
    {
        var nativeEntity = new NativeEntityEvent
        {
            Size = 112,
            Version = 1,
            Kind = (int)LeviLaminaEntityKind.BlockExplode,
            Actor = 0x7100,
            X = -3,
            Y = 64,
            Z = 9,
            EntityId = 55,
            World = new NativeEntityStringView
            {
                Data = (nint)worldPointer,
                Size = (nuint)worldText.Length,
            },
            EntityType = new NativeEntityStringView
            {
                Data = (nint)entityPointer,
                Size = (nuint)entityText.Length,
            },
            BlockType = new NativeEntityStringView
            {
                Data = (nint)blockPointer,
                Size = (nuint)blockText.Length,
            },
            BlockStates = new NativeEntityStringView
            {
                Data = (nint)statesPointer,
                Size = (nuint)statesText.Length,
            },
        };
        var decodedEntity = LeviLaminaEntityBridge.Decode(nativeEntity);
        Check(
            "the LeviLamina entity record decodes its fields and strings",
            decodedEntity is
            {
                Kind: (int)LeviLaminaEntityKind.BlockExplode,
                Actor: 0x7100,
                X: -3,
                Y: 64,
                Z: 9,
                EntityId: 55,
                World: "Overworld",
                EntityType: "minecraft:creeper",
                BlockType: "minecraft:bed",
                BlockStates: "{\"occupied\":false}",
                Cancel: false,
            }
        );
        decodedEntity.Cancel = true;
        var entityPointerOut = stackalloc NativeEntityEvent[1];
        entityPointerOut[0] = nativeEntity;
        LeviLaminaEntityBridge.WriteDecision(entityPointerOut, decodedEntity);
        Check(
            "a LeviLamina entity decision writes cancel back",
            entityPointerOut[0].Cancel == 1 && entityPointerOut[0].Actor == 0x7100
        );
    }

    var sourceText = Encoding.UTF8.GetBytes("minecraft:player");
    fixed (byte* sourcePointer = sourceText)
    {
        var nativeAction = new NativeEntityEvent
        {
            Size = 192,
            Version = 2,
            Kind = (int)LeviLaminaEntityKind.EntityTeleport,
            Actor = 0x7200,
            X = 1,
            Y = 64,
            Z = 2,
            EntityId = 91,
            World = new NativeEntityStringView(),
            EntityType = new NativeEntityStringView(),
            SourceEntityId = 17,
            SourceEntityType = new NativeEntityStringView
            {
                Data = (nint)sourcePointer,
                Size = (nuint)sourceText.Length,
            },
            KnockbackX = 0.5f,
            KnockbackY = 0.25f,
            KnockbackZ = -0.75f,
            FromX = 1.5f,
            FromY = 64.0f,
            FromZ = 2.5f,
            FromYaw = 90.0f,
            FromPitch = 10.0f,
            ToX = 20.0f,
            ToY = 65.0f,
            ToZ = -4.0f,
            ToYaw = 180.0f,
            ToPitch = 5.0f,
        };
        var decodedAction = LeviLaminaEntityBridge.Decode(nativeAction);
        Check(
            "the LeviLamina entity v2 record decodes source, knockback and locations",
            decodedAction is
            {
                Kind: (int)LeviLaminaEntityKind.EntityTeleport,
                EntityId: 91,
                SourceEntityId: 17,
                SourceEntityType: "minecraft:player",
                KnockbackX: 0.5f,
                KnockbackY: 0.25f,
                KnockbackZ: -0.75f,
                FromX: 1.5f,
                FromY: 64.0f,
                FromZ: 2.5f,
                FromYaw: 90.0f,
                FromPitch: 10.0f,
                ToX: 20.0f,
                ToY: 65.0f,
                ToZ: -4.0f,
                ToYaw: 180.0f,
                ToPitch: 5.0f,
            }
        );
        decodedAction.ToX = 7.0f;
        decodedAction.ToY = 70.0f;
        decodedAction.ToZ = 8.0f;
        decodedAction.ToYaw = 45.0f;
        decodedAction.ToPitch = 15.0f;
        decodedAction.Cancel = true;
        var actionOut = stackalloc NativeEntityEvent[1];
        actionOut[0] = nativeAction;
        LeviLaminaEntityBridge.WriteDecision(actionOut, decodedAction);
        Check(
            "a LeviLamina v2 decision writes cancel and destination back",
            actionOut[0].Cancel == 1
                && actionOut[0].ToX == 7.0f
                && actionOut[0].ToY == 70.0f
                && actionOut[0].ToZ == 8.0f
                && actionOut[0].ToYaw == 45.0f
                && actionOut[0].ToPitch == 15.0f
                && actionOut[0].SourceEntityId == 17
        );
        Check(
            "a LeviLamina v2 record defaults the v3 block fields",
            decodedAction is
            {
                SourceItemType: "",
                ResultItemType: "",
                Direction: -1,
                SourceAmount: 0,
                ResultAmount: 0,
                State: 0,
            }
        );
    }

    var cookSourceText = Encoding.UTF8.GetBytes("minecraft:beef");
    var cookResultText = Encoding.UTF8.GetBytes("minecraft:cooked_beef");
    var campfireText = Encoding.UTF8.GetBytes("minecraft:campfire");
    var campfireStatesText = Encoding.UTF8.GetBytes(
        "{\"extinguished\":false,\"minecraft:cardinal_direction\":\"south\"}"
    );
    fixed (byte* cookSourcePointer = cookSourceText)
    fixed (byte* cookResultPointer = cookResultText)
    fixed (byte* campfirePointer = campfireText)
    fixed (byte* campfireStatesPointer = campfireStatesText)
    {
        var nativeCook = new NativeEntityEvent
        {
            Size = 240,
            Version = 3,
            Kind = (int)LeviLaminaEntityKind.BlockCook,
            X = -86,
            Y = 101,
            Z = 12,
            World = new NativeEntityStringView(),
            EntityType = new NativeEntityStringView(),
            BlockType = new NativeEntityStringView
            {
                Data = (nint)campfirePointer,
                Size = (nuint)campfireText.Length,
            },
            BlockStates = new NativeEntityStringView
            {
                Data = (nint)campfireStatesPointer,
                Size = (nuint)campfireStatesText.Length,
            },
            SourceItemType = new NativeEntityStringView
            {
                Data = (nint)cookSourcePointer,
                Size = (nuint)cookSourceText.Length,
            },
            ResultItemType = new NativeEntityStringView
            {
                Data = (nint)cookResultPointer,
                Size = (nuint)cookResultText.Length,
            },
            Direction = 5,
            SourceAmount = 1,
            ResultAmount = 2,
        };
        var decodedCook = LeviLaminaEntityBridge.Decode(nativeCook);
        Check(
            "the LeviLamina entity v3 record decodes cook snapshots and direction",
            decodedCook is
            {
                Kind: (int)LeviLaminaEntityKind.BlockCook,
                X: -86,
                Y: 101,
                Z: 12,
                BlockType: "minecraft:campfire",
                BlockStates: "{\"extinguished\":false,\"minecraft:cardinal_direction\":\"south\"}",
                SourceItemType: "minecraft:beef",
                ResultItemType: "minecraft:cooked_beef",
                Direction: 5,
                SourceAmount: 1,
                ResultAmount: 2,
                Cancel: false,
            }
        );
        decodedCook.Cancel = true;
        var cookOut = stackalloc NativeEntityEvent[1];
        cookOut[0] = nativeCook;
        LeviLaminaEntityBridge.WriteDecision(cookOut, decodedCook);
        Check(
            "a LeviLamina v3 decision writes cancel without changing the tail",
            cookOut[0].Cancel == 1
                && cookOut[0].Direction == 5
                && cookOut[0].SourceAmount == 1
                && cookOut[0].ResultAmount == 2
                && cookOut[0].SourceItemType.Size == (nuint)cookSourceText.Length
                && cookOut[0].State == 0
        );
    }

    var worldStateText = Encoding.UTF8.GetBytes("Overworld");
    fixed (byte* worldStatePointer = worldStateText)
    {
        var nativeWorld = new NativeEntityEvent
        {
            Size = 248,
            Version = 4,
            Kind = (int)LeviLaminaEntityKind.WeatherChange,
            World = new NativeEntityStringView
            {
                Data = (nint)worldStatePointer,
                Size = (nuint)worldStateText.Length,
            },
            State = 1,
        };
        var decodedWorld = LeviLaminaEntityBridge.Decode(nativeWorld);
        Check(
            "the LeviLamina entity v4 record decodes the world state",
            decodedWorld is
            {
                Kind: (int)LeviLaminaEntityKind.WeatherChange,
                World: "Overworld",
                State: 1,
                SourceItemType: "",
                ResultItemType: "",
            }
        );
        decodedWorld.Cancel = true;
        var worldOut = stackalloc NativeEntityEvent[1];
        worldOut[0] = nativeWorld;
        LeviLaminaEntityBridge.WriteDecision(worldOut, decodedWorld);
        Check(
            "a LeviLamina v4 decision writes cancel without changing the state",
            worldOut[0].Cancel == 1 && worldOut[0].State == 1
        );
    }
}

var llEntityBus = new FakeEventBus();
var llEntityBridge = new FakeLeviLaminaEntityBridge();
var llEntityLogs = new List<string>();
var llEntityService = new LeviLaminaEntityService(
    llEntityBridge,
    llEntityBus,
    llEntityLogs.Add
);
llEntityService.Start();
Check("the LeviLamina entity service attaches its bridge", llEntityBridge.AttachCount == 1);
var llRemoveRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.EntityRemove,
    EntityType = "minecraft:armor_stand",
    EntityId = 81,
    World = "Overworld",
    X = 1,
    Y = 64,
    Z = 2,
};
llEntityBridge.Emit(llRemoveRecord);
var llRemoveEvent = llEntityBus.Published.OfType<EntityRemoveEvent>().Last();
Check(
    "a LeviLamina entity remove publishes the contract",
    llRemoveEvent is
    {
        EntityType: "minecraft:armor_stand",
        EntityId: 81,
        World: "Overworld",
        X: 1,
        Y: 64,
        Z: 2,
    }
        && !llRemoveRecord.Cancel
);
var llExplodeRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.EntityExplode,
    EntityType = "minecraft:creeper",
    EntityId = 82,
    World = "Nether",
    X = -4,
    Y = 80,
    Z = 7,
};
llEntityBridge.Emit(llExplodeRecord);
var llExplodeEvent = llEntityBus.Published.OfType<EntityExplodeEvent>().Last();
Check(
    "a LeviLamina entity explode publishes the contract",
    llExplodeEvent is
    {
        EntityType: "minecraft:creeper",
        EntityId: 82,
        World: "Nether",
        X: -4,
        Y: 80,
        Z: 7,
    }
        && !llExplodeRecord.Cancel
);
using (llEntityBus.Subscribe<EntityExplodeEvent>(contract => contract.Cancel()))
{
    var llCancelledExplode = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.EntityExplode,
        EntityType = "minecraft:creeper",
        EntityId = 83,
        World = "Nether",
    };
    llEntityBridge.Emit(llCancelledExplode);
    Check("a cancelled LeviLamina entity explode writes cancel back", llCancelledExplode.Cancel);
}
var llBlockExplodeRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.BlockExplode,
    World = "TheEnd",
    X = 5,
    Y = 70,
    Z = -6,
    BlockType = "minecraft:bed",
    BlockStates = "{\"occupied\":false,\"part\":\"foot\"}",
};
llEntityBridge.Emit(llBlockExplodeRecord);
var llBlockExplodeEvent = llEntityBus.Published.OfType<BlockExplodeEvent>().Last();
Check(
    "a LeviLamina block explode publishes the block snapshot",
    llBlockExplodeEvent is
    {
        World: "TheEnd",
        X: 5,
        Y: 70,
        Z: -6,
        BlockType: "minecraft:bed",
    }
        && llBlockExplodeEvent.BlockStates.Count == 2
        && llBlockExplodeEvent.BlockStates["occupied"] is false
        && (string)llBlockExplodeEvent.BlockStates["part"] == "foot"
        && llBlockExplodeEvent.BlockStatesJson == "{\"occupied\":false,\"part\":\"foot\"}"
        && !llBlockExplodeRecord.Cancel
);
using (llEntityBus.Subscribe<BlockExplodeEvent>(contract => contract.Cancel()))
{
    var llCancelledBlockExplode = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.BlockExplode,
        World = "TheEnd",
        BlockType = "minecraft:bed",
        BlockStates = "{}",
    };
    llEntityBridge.Emit(llCancelledBlockExplode);
    Check(
        "a cancelled LeviLamina block explode writes cancel back",
        llCancelledBlockExplode.Cancel
    );
}
var llBadStatesRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.BlockExplode,
    World = "Overworld",
    BlockType = "minecraft:bed",
    BlockStates = "{\"bad\":1.5}",
};
llEntityBridge.Emit(llBadStatesRecord);
Check(
    "malformed LeviLamina block states fall back to empty and are logged",
    llEntityBus.Published.OfType<BlockExplodeEvent>().Last() is
    {
        BlockStates.Count: 0,
        BlockStatesJson: null,
    } && llEntityLogs.Count > 0
);
var llUnknownRecord = new LeviLaminaEntityRecord { Kind = 99 };
llEntityBridge.Emit(llUnknownRecord);
Check(
    "an unknown LeviLamina entity kind is ignored and logged",
    llEntityLogs.Any(line => line.Contains("unknown", StringComparison.OrdinalIgnoreCase))
);
var llSpawnRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.EntitySpawn,
    EntityType = "minecraft:zombie",
    EntityId = 0,
    World = "Overworld",
    X = 2,
    Y = 65,
    Z = 3,
};
llEntityBridge.Emit(llSpawnRecord);
Check(
    "a LeviLamina entity spawn record publishes and cancels",
    llEntityBus.Published.OfType<EntitySpawnEvent>().Last() is
    {
        EntityType: "minecraft:zombie",
        EntityId: 0,
        World: "Overworld",
        X: 2,
        Y: 65,
        Z: 3,
    }
);
var llKnockbackRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.EntityKnockback,
    EntityType = "minecraft:zombie",
    EntityId = 66,
    World = "Overworld",
    X = 1,
    Y = 64,
    Z = 2,
    SourceEntityType = "minecraft:player",
    SourceEntityId = 77,
    KnockbackX = 0.5f,
    KnockbackY = 0.4f,
    KnockbackZ = -0.3f,
};
llEntityBridge.Emit(llKnockbackRecord);
var llKnockbackEvent = llEntityBus.Published.OfType<EntityKnockbackEvent>().Last();
Check(
    "a LeviLamina knockback publishes the source and vector",
    llKnockbackEvent is
    {
        EntityType: "minecraft:zombie",
        EntityId: 66,
        World: "Overworld",
        X: 1,
        Y: 64,
        Z: 2,
        SourceEntityType: "minecraft:player",
        SourceEntityId: 77,
    }
        && llKnockbackEvent.Knockback == new Vector3(0.5f, 0.4f, -0.3f)
        && !llKnockbackRecord.Cancel
);
using (llEntityBus.Subscribe<EntityKnockbackEvent>(contract => contract.Cancel()))
{
    var cancelledKnockback = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.EntityKnockback,
        EntityType = "minecraft:zombie",
    };
    llEntityBridge.Emit(cancelledKnockback);
    Check("a cancelled LeviLamina knockback writes cancel back", cancelledKnockback.Cancel);
}
var llTeleportRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.EntityTeleport,
    EntityType = "minecraft:cow",
    EntityId = 67,
    World = "Overworld",
    FromX = 1.5f,
    FromY = 64.0f,
    FromZ = 2.5f,
    FromYaw = 90.0f,
    FromPitch = 10.0f,
    ToX = 20.0f,
    ToY = 65.0f,
    ToZ = -4.0f,
    ToYaw = 180.0f,
    ToPitch = 0.0f,
};
llEntityBridge.Emit(llTeleportRecord);
var llTeleportEvent = llEntityBus.Published.OfType<EntityTeleportEvent>().Last();
Check(
    "a LeviLamina teleport publishes its entity and locations",
    llTeleportEvent is { EntityType: "minecraft:cow", EntityId: 67 }
        && llTeleportEvent.From is
        {
            World: "Overworld",
            X: 1.5f,
            Y: 64.0f,
            Z: 2.5f,
            Yaw: 90.0f,
            Pitch: 10.0f,
        }
        && llTeleportEvent.To is
        {
            World: "Overworld",
            X: 20.0f,
            Y: 65.0f,
            Z: -4.0f,
            Yaw: 180.0f,
            Pitch: 0.0f,
        }
        && !llTeleportRecord.Cancel
);
using (
    llEntityBus.Subscribe<EntityTeleportEvent>(contract =>
        contract.To = new PlayerLocation("Nether", 7.0f, 70.0f, 8.0f, 45.0f, 15.0f)
    )
)
{
    var rewrittenTeleport = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.EntityTeleport,
        EntityType = "minecraft:cow",
        EntityId = 68,
        World = "Overworld",
        ToX = 20.0f,
        ToY = 65.0f,
        ToZ = -4.0f,
    };
    llEntityBridge.Emit(rewrittenTeleport);
    Check(
        "a replaced LeviLamina teleport destination is written back",
        rewrittenTeleport.ToX == 7.0f
            && rewrittenTeleport.ToY == 70.0f
            && rewrittenTeleport.ToZ == 8.0f
            && rewrittenTeleport.ToYaw == 45.0f
            && rewrittenTeleport.ToPitch == 15.0f
            && !rewrittenTeleport.Cancel
    );
}
using (llEntityBus.Subscribe<EntityTeleportEvent>(contract => contract.Cancel()))
{
    var cancelledTeleport = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.EntityTeleport,
        EntityType = "minecraft:cow",
    };
    llEntityBridge.Emit(cancelledTeleport);
    Check("a cancelled LeviLamina teleport writes cancel back", cancelledTeleport.Cancel);
}
using (llEntityBus.Subscribe<EntitySpawnEvent>(contract => contract.Cancel()))
{
    var llCancelledSpawn = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.EntitySpawn,
    };
    llEntityBridge.Emit(llCancelledSpawn);
    Check("a cancelled LeviLamina spawn record writes cancel back", llCancelledSpawn.Cancel);
}
var llBlockCookRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.BlockCook,
    World = "Overworld",
    X = -86,
    Y = 101,
    Z = 12,
    BlockType = "minecraft:campfire",
    BlockStates = "{\"extinguished\":false}",
    SourceItemType = "minecraft:beef",
    SourceAmount = 1,
    ResultItemType = "minecraft:cooked_beef",
    ResultAmount = 1,
};
llEntityBridge.Emit(llBlockCookRecord);
var llBlockCookEvent = llEntityBus.Published.OfType<BlockCookEvent>().Last();
Check(
    "a LeviLamina block cook publishes the source and result snapshots",
    llBlockCookEvent is
    {
        World: "Overworld",
        X: -86,
        Y: 101,
        Z: 12,
        BlockType: "minecraft:campfire",
        SourceItemType: "minecraft:beef",
        SourceAmount: 1,
        ResultItemType: "minecraft:cooked_beef",
        ResultAmount: 1,
    }
        && llBlockCookEvent.BlockStates.Count == 1
        && llBlockCookEvent.BlockStates["extinguished"] is false
        && llBlockCookEvent.BlockStatesJson == "{\"extinguished\":false}"
        && !llBlockCookRecord.Cancel
);
using (llEntityBus.Subscribe<BlockCookEvent>(contract => contract.Cancel()))
{
    var llCancelledCook = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.BlockCook,
        World = "Overworld",
        BlockType = "minecraft:campfire",
    };
    llEntityBridge.Emit(llCancelledCook);
    Check("a cancelled LeviLamina block cook writes cancel back", llCancelledCook.Cancel);
}
var llPistonExtendRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.BlockPistonExtend,
    World = "Overworld",
    X = -90,
    Y = 101,
    Z = 6,
    BlockType = "minecraft:sticky_piston",
    BlockStates = "{\"facing_direction\":4}",
    Direction = (int)BlockFace.East,
};
llEntityBridge.Emit(llPistonExtendRecord);
var llPistonExtendEvent = llEntityBus.Published.OfType<BlockPistonExtendEvent>().Last();
Check(
    "a LeviLamina piston extend publishes the block and direction",
    llPistonExtendEvent is
    {
        World: "Overworld",
        X: -90,
        Y: 101,
        Z: 6,
        BlockType: "minecraft:sticky_piston",
        Direction: BlockFace.East,
    }
        && llPistonExtendEvent.BlockStates.Count == 1
        && llPistonExtendEvent.BlockStates["facing_direction"] is 4
        && !llPistonExtendRecord.Cancel
);
using (llEntityBus.Subscribe<BlockPistonExtendEvent>(contract => contract.Cancel()))
{
    var llCancelledPistonExtend = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.BlockPistonExtend,
        World = "Overworld",
        BlockType = "minecraft:piston",
    };
    llEntityBridge.Emit(llCancelledPistonExtend);
    Check(
        "a cancelled LeviLamina piston extend writes cancel back",
        llCancelledPistonExtend.Cancel
    );
}
var llPistonRetractRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.BlockPistonRetract,
    World = "Overworld",
    X = -90,
    Y = 101,
    Z = 6,
    BlockType = "minecraft:sticky_piston",
    BlockStates = "{\"facing_direction\":4}",
    Direction = (int)BlockFace.West,
};
llEntityBridge.Emit(llPistonRetractRecord);
var llPistonRetractEvent = llEntityBus.Published.OfType<BlockPistonRetractEvent>().Last();
Check(
    "a LeviLamina piston retract publishes the block and opposite direction",
    llPistonRetractEvent is
    {
        World: "Overworld",
        X: -90,
        Y: 101,
        Z: 6,
        BlockType: "minecraft:sticky_piston",
        Direction: BlockFace.West,
    }
        && llPistonRetractEvent.BlockStates.Count == 1
        && !llPistonRetractRecord.Cancel
);
using (llEntityBus.Subscribe<BlockPistonRetractEvent>(contract => contract.Cancel()))
{
    var llCancelledPistonRetract = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.BlockPistonRetract,
        World = "Overworld",
        BlockType = "minecraft:sticky_piston",
    };
    llEntityBridge.Emit(llCancelledPistonRetract);
    Check(
        "a cancelled LeviLamina piston retract writes cancel back",
        llCancelledPistonRetract.Cancel
    );
}
var llUnknownDirectionRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.BlockPistonExtend,
    World = "Overworld",
    BlockType = "minecraft:piston",
    Direction = 99,
};
llEntityBridge.Emit(llUnknownDirectionRecord);
Check(
    "an out-of-range LeviLamina piston direction falls back to unknown",
    llEntityBus.Published.OfType<BlockPistonExtendEvent>().Last().Direction
        == BlockFace.Unknown
);
var llLeavesDecayRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.LeavesDecay,
    World = "Overworld",
    X = -84,
    Y = 101,
    Z = 4,
    BlockType = "minecraft:oak_leaves",
    BlockStates = "{\"persistent_bit\":false,\"update_bit\":true}",
};
llEntityBridge.Emit(llLeavesDecayRecord);
var llLeavesDecayEvent = llEntityBus.Published.OfType<LeavesDecayEvent>().Last();
Check(
    "a LeviLamina leaves decay publishes the block snapshot",
    llLeavesDecayEvent is
    {
        World: "Overworld",
        X: -84,
        Y: 101,
        Z: 4,
        BlockType: "minecraft:oak_leaves",
    }
        && llLeavesDecayEvent.BlockStates.Count == 2
        && llLeavesDecayEvent.BlockStates["persistent_bit"] is false
        && llLeavesDecayEvent.BlockStates["update_bit"] is true
        && llLeavesDecayEvent.BlockStatesJson
            == "{\"persistent_bit\":false,\"update_bit\":true}"
        && !llLeavesDecayRecord.Cancel
);
using (llEntityBus.Subscribe<LeavesDecayEvent>(contract => contract.Cancel()))
{
    var llCancelledLeavesDecay = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.LeavesDecay,
        World = "Overworld",
        BlockType = "minecraft:oak_leaves",
    };
    llEntityBridge.Emit(llCancelledLeavesDecay);
    Check(
        "a cancelled LeviLamina leaves decay writes cancel back",
        llCancelledLeavesDecay.Cancel
    );
}
var llChunkLoadRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.ChunkLoad,
    World = "Overworld",
    X = 100,
    Z = 200,
};
llEntityBridge.Emit(llChunkLoadRecord);
var llChunkLoadEvent = llEntityBus.Published.OfType<ChunkLoadEvent>().Last();
Check(
    "a LeviLamina chunk load publishes the chunk coordinates",
    llChunkLoadEvent is { World: "Overworld", ChunkX: 100, ChunkZ: 200 }
        && !llChunkLoadRecord.Cancel
);
var llChunkUnloadRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.ChunkUnload,
    World = "Overworld",
    X = 200,
    Z = -300,
};
llEntityBridge.Emit(llChunkUnloadRecord);
var llChunkUnloadEvent = llEntityBus.Published.OfType<ChunkUnloadEvent>().Last();
Check(
    "a LeviLamina chunk unload publishes the chunk coordinates",
    llChunkUnloadEvent is { World: "Overworld", ChunkX: 200, ChunkZ: -300 }
        && !llChunkUnloadRecord.Cancel
);
var llWeatherRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.WeatherChange,
    World = "Overworld",
    State = 1,
};
llEntityBridge.Emit(llWeatherRecord);
var llWeatherEvent = llEntityBus.Published.OfType<WeatherChangeEvent>().Last();
Check(
    "a LeviLamina weather change publishes the target state",
    llWeatherEvent is { World: "Overworld", ToWeatherState: true } && !llWeatherRecord.Cancel
);
using (llEntityBus.Subscribe<WeatherChangeEvent>(contract => contract.Cancel()))
{
    var llCancelledWeather = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.WeatherChange,
        World = "Overworld",
        State = 0,
    };
    llEntityBridge.Emit(llCancelledWeather);
    Check(
        "a cancelled LeviLamina weather change writes cancel back",
        llCancelledWeather.Cancel
            && !llEntityBus.Published.OfType<WeatherChangeEvent>().Last().ToWeatherState
    );
}
var llThunderRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.ThunderChange,
    World = "Overworld",
    State = 1,
};
llEntityBridge.Emit(llThunderRecord);
var llThunderEvent = llEntityBus.Published.OfType<ThunderChangeEvent>().Last();
Check(
    "a LeviLamina thunder change publishes the target state",
    llThunderEvent is { World: "Overworld", ToThunderState: true } && !llThunderRecord.Cancel
);
using (llEntityBus.Subscribe<ThunderChangeEvent>(contract => contract.Cancel()))
{
    var llCancelledThunder = new LeviLaminaEntityRecord
    {
        Kind = (int)LeviLaminaEntityKind.ThunderChange,
        World = "Overworld",
        State = 1,
    };
    llEntityBridge.Emit(llCancelledThunder);
    Check(
        "a cancelled LeviLamina thunder change writes cancel back",
        llCancelledThunder.Cancel
    );
}
var throwingEntityBus = new ThrowingEventBus();
var throwingEntityBridge = new FakeLeviLaminaEntityBridge();
var throwingEntityLogs = new List<string>();
var throwingEntityService = new LeviLaminaEntityService(
    throwingEntityBridge,
    throwingEntityBus,
    throwingEntityLogs.Add
);
throwingEntityService.Start();
var throwingEntityRecord = new LeviLaminaEntityRecord
{
    Kind = (int)LeviLaminaEntityKind.EntityExplode,
    Cancel = true,
};
throwingEntityBridge.Emit(throwingEntityRecord);
Check(
    "a throwing LeviLamina entity mapper leaves the explosion allowed",
    !throwingEntityRecord.Cancel && throwingEntityLogs.Count > 0
);
throwingEntityService.Stop();
llEntityService.Stop();
llEntityService.Stop();
Check("stopping the LeviLamina entity service detaches once", llEntityBridge.DetachCount == 1);

var refusingEntityBridge = new FakeLeviLaminaEntityBridge
{
    AttachResult = -1,
    LastErrorText = "busy",
};
var refusingEntityService = new LeviLaminaEntityService(
    refusingEntityBridge,
    llEntityBus,
    llEntityLogs.Add
);
var refusedEntityStart = Throws<InvalidOperationException>(() => refusingEntityService.Start());
refusingEntityService.Stop();
Check(
    "a refused LeviLamina entity attach throws with the shim error",
    refusedEntityStart && refusingEntityBridge.AttachCount == 1
);

Check(
    "interact rejects a null player",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractEvent(null!, PlayerInteractAction.LeftClickBlock, "w", 0, 0, 0, "t")
    )
);
Check(
    "interact rejects a null world",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractEvent(new FakePlayer(), PlayerInteractAction.RightClickBlock, null!, 0, 0, 0, "t")
    )
);
Check(
    "interact rejects a null type",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractEvent(new FakePlayer(), PlayerInteractAction.LeftClickBlock, "w", 0, 0, 0, null!)
    )
);
Check(
    "air interact rejects a null player",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractEvent(null!, PlayerInteractAction.LeftClickAir, "w")
    )
);
Check(
    "air interact rejects a null world",
    Throws<ArgumentNullException>(() =>
        new PlayerInteractEvent(new FakePlayer(), PlayerInteractAction.RightClickAir, null!)
    )
);
Check(
    "interact rejects an unknown action",
    Throws<ArgumentOutOfRangeException>(() =>
        new PlayerInteractEvent(
            new FakePlayer(),
            (PlayerInteractAction)99,
            "w",
            0,
            0,
            0,
            "t"
        )
    )
);

// Player views send plain chat lines: the default member keeps old implementers compiling and
// fails loudly unless overridden, and the carrier views validate before touching native code.
var messagingPlayer = new FakePlayer();
IPlayerView messagingView = messagingPlayer;
Check(
    "a player view send rejects null",
    Throws<ArgumentNullException>(() => messagingView.SendMessage(null!))
);
messagingView.SendMessage("hello");
Check("a player view override receives the line", messagingPlayer.LastMessage == "hello");
IPlayerView minimalView = new MinimalPlayerView();
Check(
    "the default send rejects null before refusing",
    Throws<ArgumentNullException>(() => minimalView.SendMessage(null!))
);
Check(
    "a view without an override refuses to send",
    Throws<NotSupportedException>(() => minimalView.SendMessage("hello"))
);

var bedrockEventView = new Hosihikari.Extension.Event.Bedrock.BedrockPlayerView(
    new BedrockEvent { Kind = BedrockEventKind.Join, Name = "Ghost", Xuid = "" }
);
Check(
    "a Bedrock event view without a native player refuses to send",
    Throws<InvalidOperationException>(() => bedrockEventView.SendMessage("hello"))
);

using (var messagingScope = new BindingScope { Identities = new IdentityRegistry() })
{
    var endstoneNative = EndstonePlayer.From(InteropEndstonePlayer.Borrow(0x6000), messagingScope);
    IPlayerView[] endstoneViews =
    [
        new Hosihikari.Extension.Command.Endstone.EndstonePlayerView(endstoneNative),
        new Hosihikari.Extension.Event.Endstone.EndstonePlayerView(endstoneNative),
    ];
    foreach (var endstoneView in endstoneViews)
    {
        Check(
            "an Endstone view send rejects null",
            Throws<ArgumentNullException>(() => endstoneView.SendMessage(null!))
        );
    }

    endstoneNative.Dispose();
    foreach (var endstoneView in endstoneViews)
    {
        Check(
            "an Endstone view refuses to send through an invalidated player",
            Throws<ObjectDisposedException>(() => endstoneView.SendMessage("hello"))
        );
    }
}

// The carrier marks the event capability available once its listeners are attached.
EventExtension.MarkAvailable();
Check("event is available after the mark", EventExtension.IsAvailable);

// Async: the adapter's service becomes the entry point's target.
var async = new FakeAsyncService();
AsyncExtension.Use(async);
Check("async is available after Use", AsyncExtension.IsAvailable);
Check("async service is the registered one", ReferenceEquals(AsyncExtension.Service, async));

var posted = 0;
AsyncExtension.Post(() => posted++);
Check("post reaches the service", posted == 1);

var fault = AsyncExtension.RunAsync(() => throw new InvalidOperationException("boom"));
Check(
    "run surfaces the work's exception",
    fault.IsFaulted && fault.Exception!.InnerException!.Message == "boom"
);

// The awaitable always yields and posts its continuation to the server thread.
var awaiter = AsyncExtension.SwitchToServerThread().GetAwaiter();
Check("awaitable always yields", !awaiter.IsCompleted);
awaiter.OnCompleted(() => posted += 10);
Check("awaitable posts the continuation", async.PostCount == 3 && posted == 11);

var resumed = false;
await AsyncExtension.SwitchToServerThread();
resumed = true;
Check("await resumes through the service", resumed && async.PostCount == 4);

// Hook: the adapter's service receives the raw addresses and the options.
var hooks = new FakeHookService();
HookExtension.Use(hooks);
Check("hook is available after Use", HookExtension.IsAvailable);
var hook = HookExtension.Attach(0x1000, 0x2000, HookPriority.High, suspendThreads: false);
Check("hook forwards the target", hooks.Target == 0x1000);
Check("hook forwards the detour", hooks.Detour == 0x2000);
Check("hook forwards the priority", hooks.Priority == HookPriority.High);
Check("hook forwards thread suspension", !hooks.SuspendThreads);
Check("hook returns the installed hook", hook.IsInstalled && hook.Target == 0x1000);
hook.Dispose();
Check("disposing uninstalls", !hook.IsInstalled);

// UI: the form definition and both callbacks reach the adapter unchanged, and the handle comes
// back. Buttons are elements; the mixed ctor keeps every element in order.
var ui = new FakeUiService();
UiExtension.Use(ui);
Check("ui is available after Use", UiExtension.IsAvailable);
ActionFormElementDefinition promoted = new ActionButtonDefinition("B");
Check("a button is an element", promoted is ActionButtonDefinition { Text: "B" });
var mixed = new ActionFormDefinition(
    "Mixed",
    "Body",
    (IReadOnlyList<ActionFormElementDefinition>)
        [
            new ActionFormHeaderDefinition("Head"),
            new ActionFormLabelDefinition("Label"),
            new ActionFormDividerDefinition(),
            new ActionButtonDefinition("One"),
        ]
);
Check(
    "the element ctor keeps order and kinds",
    mixed.Elements is
        [ActionFormHeaderDefinition, ActionFormLabelDefinition, ActionFormDividerDefinition, ActionButtonDefinition]
        && mixed.Elements[0] is ActionFormHeaderDefinition { Text: "Head" }
);
var form = new ActionFormDefinition(
    "Pick",
    "Choose one",
    [new ActionButtonDefinition("One"), new ActionButtonDefinition("Two", "textures/items/apple")]
);
Check("the buttons ctor fills the element list", form.Elements.Count == 2);
ActionFormResponse? chosen = null;
var closed = false;
var player = new FakePlayer();
var handle = UiExtension.ShowActionForm(player, form, response => chosen = response, () => closed = true);
Check("ui forwards the player", ReferenceEquals(ui.Player, player));
Check("ui forwards the form", ReferenceEquals(ui.Form, form));
Check("ui returns the handle", ReferenceEquals(handle, ui.Handle));
Check("a fresh handle is live and updatable", handle.IsLive && handle.SupportsUpdate);

// The update call reaches the handle with both new values, and its answer is the handle's.
Check("update is forwarded", handle.TryUpdate("fresh", "New title"));
Check("update forwards the content", ui.UpdatedContent == "fresh");
Check("update forwards the title", ui.UpdatedTitle == "New title");
ui.UpdatesAccepted = false;
Check("a refused update answers false", !handle.TryUpdate());

ui.Submit!.Invoke(new ActionFormResponse(1));
ui.Close!.Invoke();
Check("ui forwards the submit callback", chosen is { ButtonIndex: 1 });
Check("ui forwards the close callback", closed);

// Message and modal forms: definitions, callbacks and close handlers travel the same way.
MessageFormResponse? messageChosen = null;
var messageClosed = false;
var message = new MessageFormDefinition("Ask", "Body", "Yes", "No", () => messageClosed = true);
var messageHandle = UiExtension.ShowMessageForm(
    player,
    message,
    response => messageChosen = response
);
Check("ui forwards the message form", ReferenceEquals(ui.MessageForm, message));
ui.MessageSubmit!.Invoke(new MessageFormResponse(MessageFormButton.Button2));
Check("ui forwards the message callback", messageChosen is { Button: MessageFormButton.Button2 });
Check(
    "the message enum matches the wire ordinals",
    (int)MessageFormButton.Button1 == 0 && (int)MessageFormButton.Button2 == 1
);

ModalFormResponse? modalChosen = null;
var modalClosed = false;
var modal = new ModalFormDefinition("Sure", "Body", "Confirm", "Decline", () => modalClosed = true);
var modalHandle = UiExtension.ShowModalForm(player, modal, response => modalChosen = response);
Check("ui forwards the modal form", ReferenceEquals(ui.ModalForm, modal));
ui.ModalSubmit!.Invoke(new ModalFormResponse(ModalFormSelectedButton.Upper));
Check("ui forwards the modal callback", modalChosen is { Button: ModalFormSelectedButton.Upper });
Check(
    "the modal enum keeps Lower first",
    (int)ModalFormSelectedButton.Lower == 0 && (int)ModalFormSelectedButton.Upper == 1
);

// The adapters invoke the close handler carried on the definition, not a second parameter.
message.OnClose!.Invoke();
modal.OnClose!.Invoke();
Check("the message close handler travels", messageClosed);
Check("the modal close handler travels", modalClosed);

// Disposing a handle reaches the adapter's handle and kills it; the modal handle was untouched.
messageHandle.Dispose();
Check("dispose reaches the handle", ui.Handles[^2].Disposed && !ui.Handles[^2].IsLive);
Check("another handle stays live", modalHandle.IsLive && !ui.Handles[^1].Disposed);

// Command: the definition and the handler reach the adapter unchanged, and the context reads
// its arguments back with the declared kinds. The definition carries flags, and the second
// invocation is a player sender: the handler must see the player and the omitted optional must
// throw rather than yield a quiet default.
CommandFlag[] singleFlags =
[
    CommandFlag.UsageTest,
    CommandFlag.HiddenFromCommandBlockOrigin,
    CommandFlag.HiddenFromPlayerOrigin,
    CommandFlag.HiddenFromAutomationOrigin,
    CommandFlag.SyncLocal,
    CommandFlag.ExecuteDisallowed,
    CommandFlag.TypeMessage,
    CommandFlag.NotCheat,
    CommandFlag.Async,
    CommandFlag.NoEditor,
];
var singleBitsDistinct = true;
var singleBitsUnion = CommandFlag.None;
for (var index = 0; index < singleFlags.Length; index++)
{
    var bit = (ushort)singleFlags[index];
    singleBitsDistinct &= bit != 0 && (bit & (bit - 1)) == 0;
    for (var earlier = 0; earlier < index; earlier++)
    {
        singleBitsDistinct &= (singleFlags[earlier] & singleFlags[index]) == CommandFlag.None;
    }

    singleBitsUnion |= singleFlags[index];
}

Check("command flags are independent single bits", singleBitsDistinct);
Check("CommandFlag.All is the union of the single bits", CommandFlag.All == singleBitsUnion);
Check(
    "the alias flags are unions",
    CommandFlag.Hidden == (CommandFlag.HiddenFromCommandBlockOrigin | CommandFlag.HiddenFromPlayerOrigin)
        && CommandFlag.Removed == (CommandFlag.Hidden | CommandFlag.HiddenFromAutomationOrigin)
);
Check("the internal level keeps its engine value", (byte)CommandPermission.Internal == 5);
Check(
    "an unknown permission level is rejected",
    Throws<ArgumentOutOfRangeException>(() =>
        new CommandDefinition("probe", "d", (CommandPermission)99).Validate()
    )
);
Check(
    "an unknown flag bit is rejected",
    Throws<ArgumentOutOfRangeException>(() =>
        new CommandDefinition("probe", "d", Flags: (CommandFlag)1024).Validate()
    )
);
Check(
    "an empty name is rejected",
    Throws<ArgumentException>(() => new CommandDefinition(" ", "d").Validate())
);

var commands = new FakeCommandService();
CommandExtension.Use(commands);
Check("command is available after Use", CommandExtension.IsAvailable);
Check(
    "command reports the adapter's supported flags",
    CommandExtension.SupportedFlags == CommandFlag.All
);
var definition = new CommandDefinition(
    "probe",
    "does nothing",
    CommandPermission.Admin,
    [
        new CommandArgument("count", CommandArgumentKind.Integer),
        new CommandArgument("ratio", CommandArgumentKind.Float),
        new CommandArgument("force", CommandArgumentKind.Boolean),
        new CommandArgument("word", CommandArgumentKind.String, false),
    ],
    CommandFlag.NotCheat | CommandFlag.ExecuteDisallowed
);
Check("a valid definition validates", !Throws<Exception>(() => definition.Validate()));
var messageDefinition = new CommandDefinition(
    "raw",
    "d",
    Arguments: [new CommandArgument("args", CommandArgumentKind.Message)]
);
Check("a message definition validates", !Throws<Exception>(() => messageDefinition.Validate()));
Check(
    "a message argument must be trailing",
    Throws<ArgumentException>(() =>
        new CommandDefinition(
            "raw",
            "d",
            Arguments:
            [
                new CommandArgument("args", CommandArgumentKind.Message),
                new CommandArgument("count", CommandArgumentKind.Integer),
            ]
        ).Validate()
    )
);
Check(
    "a message argument must be required",
    Throws<ArgumentException>(() =>
        new CommandDefinition(
            "raw",
            "d",
            Arguments: [new CommandArgument("args", CommandArgumentKind.Message, false)]
        ).Validate()
    )
);
var messageContext = new CommandContext(
    new FakeSender(),
    (name, kind) =>
        name == "args" && kind == CommandArgumentKind.Message
            ? "u:ProtonBot r:5 c:1,2,3"
            : null,
    _ => { }
);
Check(
    "context reads a message argument",
    messageContext.GetMessage("args") == "u:ProtonBot r:5 c:1,2,3"
);
Check(
    "context rejects a message read as a string",
    Throws<InvalidOperationException>(() => messageContext.GetString("args"))
);
var ran = 0;
IPlayerView? seenPlayer = null;
var registration = CommandExtension.Register(definition, context =>
{
    ran++;
    seenPlayer = context.Sender.Player;
    Check("context reads an integer argument", context.GetInt("count") == 7);
    Check("context reads a float argument", context.GetFloat("ratio") == 1.5f);
    Check("context reads a boolean argument", context.GetBool("force"));
    Check("context rejects the wrong kind", Throws<InvalidOperationException>(() => context.GetInt("word")));
    if (context.Sender.Player is null)
    {
        Check("context forwards the console sender", context.Sender.Name == "Console");
        Check("context reads a string argument", context.GetString("word") == "text");
    }
    else
    {
        Check("context forwards the player sender", context.Sender.Player.Name == "Steve");
        Check(
            "an omitted optional throws",
            Throws<InvalidOperationException>(() => context.GetString("word"))
        );
    }
    context.Reply("done");
});
Check("command forwards the definition", ReferenceEquals(commands.Definition, definition));
Check(
    "command forwards the definition flags",
    commands.Definition!.Flags == (CommandFlag.NotCheat | CommandFlag.ExecuteDisallowed)
);
Check("command returns the registration", registration.Name == "probe");
var endstoneConsoleSender = new FakeSender();
commands.Invoke!.Invoke(
    new CommandContext(
        endstoneConsoleSender,
        (name, kind) =>
            name switch
            {
                "count" => 7,
                "ratio" => 1.5f,
                "force" => true,
                "word" => "text",
                _ => null,
            },
        line => Check("reply reaches the sender", line == "done")
    )
);
Check("the console sender carries no player", seenPlayer is null);
Check("the console sender is not an actor", !endstoneConsoleSender.IsActor);
var endstonePlayerSender = new FakeSender(new FakePlayer());
commands.Invoke!.Invoke(
    new CommandContext(
        endstonePlayerSender,
        (name, kind) =>
            name switch
            {
                "count" => 7,
                "ratio" => 1.5f,
                "force" => true,
                _ => null,
            },
        line => Check("the player reply reaches the sender", line == "done")
    )
);
Check("the player sender carries the player", seenPlayer is { Name: "Steve" });
Check("the player sender is an actor", endstonePlayerSender.IsActor);
Check("command forwards the handler twice", ran == 2);
registration.Dispose();
Check("disposing the registration reaches the adapter", commands.Disposed);
Check("disposing twice is harmless", !Throws<Exception>(() => registration.Dispose()));

// Bedrock adapter: queue/flush, sender mapping, multi-line reply, tombstone.
const nint registry = 0x1000;
static unsafe void Fire(FakeDirector director, int index, nint origin = 0x3000)
{
    var call = director.Registered[index];
    ((delegate* unmanaged[Cdecl]<nint, nint, nint, nint, nint, nuint, void>)call.Invoke)(
        call.UserData,
        origin,
        0x4000,
        0,
        0,
        0
    );
}

// A foreign name never reaches the native register and has no call of its own; the invoke
// pointer is the same for every registration and only the user data differs.
static unsafe void FireHandle(FakeDirector director, nint userData)
{
    ((delegate* unmanaged[Cdecl]<nint, nint, nint, nint, nint, nuint, void>)
        director.Registered[0].Invoke)(userData, 0x3000, 0x4000, 0, 0, 0);
}

var bedrockDirector = new FakeDirector();
var bedrockLogs = new List<string>();
var bedrock = new BedrockCommandService(
    bedrockDirector,
    handle => handle == 0x2000 ? new FakePlayer() : null,
    bedrockLogs.Add
);
Check("the bedrock adapter is available", bedrock.IsAvailable);
Check(
    "the bedrock adapter supports no flags",
    bedrock.SupportedFlags == CommandFlag.None
);
bedrock.Attach();
Check("the bedrock adapter installs the capture hook", bedrockDirector.CaptureCallback != 0);
Check(
    "bedrock rejects the message argument kind",
    Throws<NotSupportedException>(() =>
        bedrock.Register(
            new CommandDefinition(
                "raw",
                "d",
                Arguments: [new CommandArgument("args", CommandArgumentKind.Message)]
            ),
            _ => { }
        )
    )
);

var first = bedrock.Register(new CommandDefinition("first", "d"), _ => { });
var second = bedrock.Register(
    new CommandDefinition("second", "d", CommandPermission.Admin, [new CommandArgument("name", CommandArgumentKind.String, false)]),
    _ => { }
);
Check("registrations queue before the registry lands", bedrockDirector.Registered.Count == 0);
bedrockDirector.FireCapture(registry);
Check("the capture flushes the queue in order", bedrockDirector.Registered.Count == 2);
Check("the flush keeps the registration order", bedrockDirector.Registered[0].Name == "first");
Check("the flush forwards name, permission and optional count", bedrockDirector.Registered[1] is { Name: "second", Permission: 2, Optional: 1 });

var consoleSender = "";
IPlayerView? consolePlayer = new FakePlayer();
bool? consoleIsActor = null;
var handled = 0;
var consoleRegistration = bedrock.Register(
    new CommandDefinition("probe", "d"),
    context =>
    {
        handled++;
        consoleSender = context.Sender.Name;
        consolePlayer = context.Sender.Player;
        consoleIsActor = context.Sender.IsActor;
        Check("the console reports the host level", context.Sender.PermissionLevel == CommandPermission.Host);
        Check("the console holds an unregistered node", context.Sender.HasPermission("nobody-registered-this"));
        context.Reply("line one");
        context.Reply("line two");
    }
);
var consoleCall = bedrockDirector.Registered.Count - 1;
Fire(bedrockDirector, consoleCall);
Check("the console maps to the name Server", consoleSender == "Server");
Check("the console has no player", consolePlayer is null);
Check("the console sender is not an actor", consoleIsActor == false);
Check("one reply call is one line", bedrockDirector.Successes.SequenceEqual(["line one", "line two"]));
Check("a clean run writes no error", bedrockDirector.Errors.Count == 0);
Check("the clean run called the handler once", handled == 1);

bedrockDirector.SenderPlayerValue = 0x2000;
bedrockDirector.SenderPermissionValue = CommandPermission.Any;
IPlayerView? playerSender = null;
bool? playerIsActor = null;
bool? playerUnknown = null;
bool? playerRegistered = null;
bedrock.Register(
    new CommandDefinition("who", "d"),
    context =>
    {
        playerSender = context.Sender.Player;
        playerIsActor = context.Sender.IsActor;
        playerUnknown = context.Sender.HasPermission("nobody-registered-this");
        playerRegistered = context.Sender.HasPermission("who");
    }
);
Fire(bedrockDirector, bedrockDirector.Registered.Count - 1);
Check("a player origin resolves a player", playerSender is { Name: "Steve" });
Check("a player origin is an actor", playerIsActor == true);
Check("a player is refused an unregistered node", playerUnknown == false);
Check("a player passes an Any command", playerRegistered == true);

consoleRegistration.Dispose();
Check(
    "a disposed registration drops its handler",
    ((BedrockCommandService.Registration)consoleRegistration).Handler is null
);
var errorsBefore = bedrockDirector.Errors.Count;
Fire(bedrockDirector, consoleCall);
Check("a disposed registration answers the tombstone", bedrockDirector.Errors[^1] == "probe: unregistered");
Check("a disposed registration writes exactly one line", bedrockDirector.Errors.Count == errorsBefore + 1);
Check("a disposed registration does not run", handled == 1);

bedrockDirector.ProbeResult = 2;
var foreign = bedrock.Register(new CommandDefinition("vanilla", "d"), _ => handled++);
FireHandle(bedrockDirector, ((BedrockCommandService.Registration)foreign).Handle);
Check("a foreign name tombstones", bedrockDirector.Errors[^1] == "vanilla: unregistered");
Check("a foreign name is logged", bedrockLogs.Any(line => line.Contains("belongs to another")));
Check(
    "a failed registration drops its handler",
    ((BedrockCommandService.Registration)foreign).Handler is null
);

bedrockDirector.ProbeResult = 0;
var replaced = bedrock.Register(new CommandDefinition("repeat", "d"), _ => { });
var replacement = bedrock.Register(new CommandDefinition("repeat", "d"), _ => { });
Check(
    "a duplicate registration drops the replaced handler",
    ((BedrockCommandService.Registration)replaced).Handler is null
);
Check(
    "a duplicate registration marks the replaced registration dead",
    ((BedrockCommandService.Registration)replaced).Dead
);
Check(
    "a duplicate registration keeps the new handler",
    ((BedrockCommandService.Registration)replacement).Handler is not null
);

var callerArguments = new SyntheticArgumentList(
    [new CommandArgument("name", CommandArgumentKind.String, false)]
);
var snapshotRegistration = bedrock.Register(
    new CommandDefinition("snapshot", "d", CommandPermission.Any, callerArguments),
    _ => { }
);
var retainedDefinition = ((BedrockCommandService.Registration)snapshotRegistration).Definition;
Check(
    "a registration copies the caller's argument list",
    retainedDefinition.Arguments is CommandArgument[]
);
Check(
    "the copied arguments are not the caller's list",
    !ReferenceEquals(retainedDefinition.Arguments, callerArguments)
);
Check(
    "the copied arguments keep their contents",
    retainedDefinition.Arguments.Count == 1
        && retainedDefinition.Arguments[0].Name == "name"
        && !retainedDefinition.Arguments[0].Required
);

var releaseDirector = new FakeDirector();
var releaseService = new BedrockCommandService(releaseDirector, _ => null, _ => { });
releaseService.Attach();
var queuedFirst = releaseService.Register(new CommandDefinition("queued", "d"), _ => { });
var queuedSecond = releaseService.Register(new CommandDefinition("queued", "d"), _ => { });
Check(
    "a queued duplicate drops the replaced handler",
    ((BedrockCommandService.Registration)queuedFirst).Handler is null
);
Check(
    "the queued duplicate keeps its handler",
    ((BedrockCommandService.Registration)queuedSecond).Handler is not null
);
releaseDirector.FireCapture(0x2000);
var late = releaseService.Register(new CommandDefinition("late", "d"), _ => { });
releaseService.Stop();
Check(
    "stop drops queued handlers",
    ((BedrockCommandService.Registration)queuedSecond).Handler is null
);
Check("stop drops live handlers", ((BedrockCommandService.Registration)late).Handler is null);

Check(
    "a required argument after an optional is rejected",
    Throws<ArgumentException>(() =>
        bedrock.Register(
            new CommandDefinition(
                "shape",
                "d",
                CommandPermission.Any,
                [
                    new CommandArgument("tail", CommandArgumentKind.String, false),
                    new CommandArgument("head", CommandArgumentKind.String),
                ]
            ),
            _ => { }
        )
    )
);
Check(
    "a duplicate argument name is rejected",
    Throws<ArgumentException>(() =>
        bedrock.Register(
            new CommandDefinition(
                "dupe",
                "d",
                CommandPermission.Any,
                [
                    new CommandArgument("same", CommandArgumentKind.String),
                    new CommandArgument("same", CommandArgumentKind.Integer),
                ]
            ),
            _ => { }
        )
    )
);

// Bedrock UI adapter: the wire JSON, the element-to-button map, id filtering, the modal
// inversions, and the dead-before-callback rule. The bridge and transport are fakes; the player
// view only carries a borrowed InteropPlayer handle, so nothing reaches native code.
var uiBridge = new FakeFormBridge();
var uiTransport = new FakeFormTransport();
var uiLogs = new List<string>();
var bedrockUi = new BedrockUiService(uiBridge, uiTransport, uiLogs.Add);
bedrockUi.Attach();
Check("the bedrock ui hook is attached", uiBridge.AttachCallback != 0);

var bedrockPlayer = new FakePlayer { NativeView = InteropPlayer.Borrow(0x4000) };

var actionPayload = FormPayload.BuildAction(
    new ActionFormDefinition(
        "Title \"T\"",
        "Body",
        (IReadOnlyList<ActionFormElementDefinition>)
            [
                new ActionFormHeaderDefinition("Head"),
                new ActionFormLabelDefinition("Label"),
                new ActionFormDividerDefinition(),
                new ActionButtonDefinition("One", "textures/items/apple"),
                new ActionButtonDefinition("Two <&>", "https://example.invalid/icon.png"),
            ]
    )
);
Check(
    "the action payload keeps the wire shape and escapes text",
    actionPayload.Json
        == "{\"type\":\"form\",\"title\":{\"rawtext\":[{\"text\":\"Title \\u0022T\\u0022\"}]},"
            + "\"content\":{\"rawtext\":[{\"text\":\"Body\"}]},\"elements\":["
            + "{\"type\":\"header\",\"text\":{\"rawtext\":[{\"text\":\"Head\"}]}},"
            + "{\"type\":\"label\",\"text\":{\"rawtext\":[{\"text\":\"Label\"}]}},"
            + "{\"type\":\"divider\",\"text\":\"\"},"
            + "{\"type\":\"button\",\"text\":{\"rawtext\":[{\"text\":\"One\"}]},"
            + "\"image\":{\"type\":\"path\",\"data\":\"textures/items/apple\"}},"
            + "{\"type\":\"button\",\"text\":{\"rawtext\":[{\"text\":\"Two \\u003C\\u0026\\u003E\"}]},"
            + "\"image\":{\"type\":\"url\",\"data\":\"https://example.invalid/icon.png\"}}]}"
);
Check(
    "the element map marks decorations and numbers buttons",
    actionPayload.ElementToButton is [-1, -1, -1, 0, 1]
);
Check(
    "the modal payload is the two-button shape",
    FormPayload.BuildModal(new ModalFormDefinition("Sure", "Body", "Yes", "No"))
        == "{\"type\":\"modal\",\"title\":{\"rawtext\":[{\"text\":\"Sure\"}]},"
            + "\"content\":{\"rawtext\":[{\"text\":\"Body\"}]},"
            + "\"button1\":{\"rawtext\":[{\"text\":\"Yes\"}]},"
            + "\"button2\":{\"rawtext\":[{\"text\":\"No\"}]}}"
);

// A submit on decoration is dropped, but the form is consumed and the handle was already dead.
ActionFormResponse? bedrockAction = null;
var droppedHandle = bedrockUi.ShowActionForm(
    bedrockPlayer,
    new ActionFormDefinition(
        "Pick",
        "Body",
        (IReadOnlyList<ActionFormElementDefinition>)
            [new ActionFormHeaderDefinition("Head"), new ActionButtonDefinition("One")]
    ),
    response => bedrockAction = response
);
bedrockUi.Dispatch(
    new NativeFormResponse
    {
        FormId = uiTransport.Sends[^1].Id,
        Kind = FormResultKind.Index,
        Index = 0,
    }
);
Check("the action payload was sent with its player", uiTransport.Sends[^1].Player == 0x4000);
Check("a submit on decoration is dropped", bedrockAction is null && !droppedHandle.IsLive);

// A button submit reports the button ordinal, not the element ordinal; the callback sees a dead
// handle, an unknown id is ignored, and a dispose only stops updates.
var deadInCallback = true;
IFormHandle actionHandle = null!;
actionHandle = bedrockUi.ShowActionForm(
    bedrockPlayer,
    new ActionFormDefinition(
        "Pick",
        "Body",
        (IReadOnlyList<ActionFormElementDefinition>)
            [new ActionFormHeaderDefinition("Head"), new ActionButtonDefinition("One")]
    ),
    response =>
    {
        bedrockAction = response;
        deadInCallback = !actionHandle.IsLive;
    }
);
var actionId = uiTransport.Sends[^1].Id;
bedrockUi.Dispatch(new NativeFormResponse { FormId = actionId + 100, Kind = FormResultKind.Index, Index = 1 });
Check("an unknown form id is ignored", bedrockAction is null);
Check("the unknown id leaves the handle live", actionHandle.IsLive);
bedrockUi.Dispatch(new NativeFormResponse { FormId = actionId, Kind = FormResultKind.Index, Index = 1 });
Check("the element ordinal maps to the button ordinal", bedrockAction is { ButtonIndex: 0 });
Check("the handle is dead inside the callback", deadInCallback && !actionHandle.IsLive);
Check("the bedrock handle never updates", !actionHandle.SupportsUpdate && !actionHandle.TryUpdate());
actionHandle.Dispose();
Check("disposing leaves it dead", !actionHandle.IsLive);

// Message submits invert the wire boolean onto the contract enum; a close reaches the definition.
MessageFormResponse? messageResponse = null;
var bedrockMessageClosed = 0;
var bedrockMessageHandle = bedrockUi.ShowMessageForm(
    bedrockPlayer,
    new MessageFormDefinition("Ask", "Body", "Yes", "No", () => bedrockMessageClosed++),
    response => messageResponse = response
);
bedrockUi.Dispatch(
    new NativeFormResponse
    {
        FormId = uiTransport.Sends[^1].Id,
        Kind = FormResultKind.Choice,
        Choice = 0,
    }
);
Check("a message false picks Button2", messageResponse is { Button: MessageFormButton.Button2 });
Check("the answered message handle is dead", !bedrockMessageHandle.IsLive);
messageResponse = null;
_ = bedrockUi.ShowMessageForm(
    bedrockPlayer,
    new MessageFormDefinition("Ask", "Body", "Yes", "No"),
    response => messageResponse = response
);
bedrockUi.Dispatch(
    new NativeFormResponse
    {
        FormId = uiTransport.Sends[^1].Id,
        Kind = FormResultKind.Choice,
        Choice = 1,
    }
);
Check("a message true picks Button1", messageResponse is { Button: MessageFormButton.Button1 });

// Modal submits use the same boolean, with true as the upper button; a close is a close.
ModalFormResponse? modalResponse = null;
_ = bedrockUi.ShowModalForm(
    bedrockPlayer,
    new ModalFormDefinition("Sure", "Body", "Yes", "No"),
    response => modalResponse = response
);
bedrockUi.Dispatch(
    new NativeFormResponse
    {
        FormId = uiTransport.Sends[^1].Id,
        Kind = FormResultKind.Choice,
        Choice = 1,
    }
);
Check("a modal true picks the upper button", modalResponse is { Button: ModalFormSelectedButton.Upper });
modalResponse = null;
_ = bedrockUi.ShowModalForm(
    bedrockPlayer,
    new ModalFormDefinition("Sure", "Body", "Yes", "No", () => bedrockMessageClosed++),
    response => modalResponse = response
);
bedrockUi.Dispatch(
    new NativeFormResponse
    {
        FormId = uiTransport.Sends[^1].Id,
        Kind = FormResultKind.Choice,
        Choice = 0,
    }
);
Check("a modal false picks the lower button", modalResponse is { Button: ModalFormSelectedButton.Lower });
_ = bedrockUi.ShowModalForm(
    bedrockPlayer,
    new ModalFormDefinition("Sure", "Body", "Yes", "No", () => bedrockMessageClosed++)
);
bedrockUi.Dispatch(
    new NativeFormResponse { FormId = uiTransport.Sends[^1].Id, Kind = FormResultKind.Close }
);
Check("a close reaches the definition handler", bedrockMessageClosed == 1);

// An action form takes its close from the parameter; a throwing callback is logged.
var actionClosed = 0;
_ = bedrockUi.ShowActionForm(
    bedrockPlayer,
    new ActionFormDefinition("Pick", "Body", [new ActionButtonDefinition("One")]),
    _ => throw new InvalidOperationException("boom"),
    () => actionClosed++
);
bedrockUi.Dispatch(
    new NativeFormResponse
    {
        FormId = uiTransport.Sends[^1].Id,
        Kind = FormResultKind.Index,
        Index = 0,
    }
);
Check("a throwing callback is logged", uiLogs.Any(line => line.Contains("boom")));
_ = bedrockUi.ShowActionForm(
    bedrockPlayer,
    new ActionFormDefinition("Pick", "Body", [new ActionButtonDefinition("One")]),
    null,
    () => actionClosed++
);
bedrockUi.Dispatch(
    new NativeFormResponse { FormId = uiTransport.Sends[^1].Id, Kind = FormResultKind.Close }
);
Check("the action close parameter is used", actionClosed == 1);

// A view that did not come from the Bedrock adapter is rejected before any send.
Check(
    "a foreign view is rejected",
    Throws<ArgumentException>(() =>
        bedrockUi.ShowActionForm(
            new FakePlayer(),
            new ActionFormDefinition("Pick", "Body", [new ActionButtonDefinition("One")])
        )
    )
);

// Stop kills everything outstanding and a later response is ignored.
var stoppedHandle = bedrockUi.ShowActionForm(
    bedrockPlayer,
    new ActionFormDefinition("Pick", "Body", [new ActionButtonDefinition("One")])
);
var stoppedId = uiTransport.Sends[^1].Id;
bedrockUi.Stop();
Check("stop kills outstanding handles", !stoppedHandle.IsLive);
bedrockUi.Dispatch(new NativeFormResponse { FormId = stoppedId, Kind = FormResultKind.Index, Index = 0 });
Check("a response after stop is ignored", bedrockAction is { ButtonIndex: 0 });

// A failing attach surfaces the shim error.
var refusingBridge = new FakeFormBridge { AttachResult = -1, LastErrorText = "hook refused" };
var refusingUi = new BedrockUiService(refusingBridge, uiTransport, uiLogs.Add);
Check(
    "a refused attach throws with the shim error",
    Throws<InvalidOperationException>(() => refusingUi.Attach())
        && refusingBridge.LastErrorText == "hook refused"
);
// Endstone adapter definition checks (a live map is not needed): usage lines follow the
// declared kinds and requiredness, the permission becomes a node only above Any, and the shape
// rules are the same as the other adapters'.
Check(
    "endstone reports no supported flags",
    new EndstoneCommandService(default!, default!).SupportedFlags == CommandFlag.None
);
Check(
    "levilamina maps command flags onto its engine mask",
    LeviLaminaCommandService.MapFlags(CommandFlag.None) == InteropCommandFlagValue.None
        && LeviLaminaCommandService.MapFlags(CommandFlag.Hidden)
            == (
                InteropCommandFlagValue.HiddenFromCommandBlockOrigin
                | InteropCommandFlagValue.HiddenFromPlayerOrigin
            )
        && LeviLaminaCommandService.MapFlags(CommandFlag.Removed)
            == (
                InteropCommandFlagValue.HiddenFromCommandBlockOrigin
                | InteropCommandFlagValue.HiddenFromPlayerOrigin
                | InteropCommandFlagValue.HiddenFromAutomationOrigin
            )
        && LeviLaminaCommandService.MapFlags(CommandFlag.All)
            == (
                InteropCommandFlagValue.UsageTest
                | InteropCommandFlagValue.HiddenFromCommandBlockOrigin
                | InteropCommandFlagValue.HiddenFromPlayerOrigin
                | InteropCommandFlagValue.HiddenFromAutomationOrigin
                | InteropCommandFlagValue.SyncLocal
                | InteropCommandFlagValue.ExecuteDisallowed
                | InteropCommandFlagValue.TypeMessage
                | InteropCommandFlagValue.NotCheat
                | InteropCommandFlagValue.Async
                | InteropCommandFlagValue.NoEditor
            )
);
Check(
    "levilamina reports all flags as supported",
    new LeviLaminaCommandService(default!, default!).SupportedFlags == CommandFlag.All
);
var endstoneMixed = new CommandDefinition(
    "mixed",
    "d",
    CommandPermission.Admin,
    [
        new CommandArgument("count", CommandArgumentKind.Integer),
        new CommandArgument("ratio", CommandArgumentKind.Float),
        new CommandArgument("force", CommandArgumentKind.Boolean),
        new CommandArgument("word", CommandArgumentKind.String, false),
    ]
);
Check(
    "endstone renders usages",
    EndstoneCommandService
        .BuildUsages("mixed", endstoneMixed)
        .SequenceEqual(["/mixed <count: int> <ratio: float> <force: int> [word: string]"])
);
var endstoneMessage = new CommandDefinition(
    "raw",
    "d",
    Arguments:
    [
        new CommandArgument("limit", CommandArgumentKind.Integer),
        new CommandArgument("args", CommandArgumentKind.Message),
    ]
);
Check(
    "endstone maps a message argument to the message usage type",
    EndstoneCommandService
        .BuildUsages("raw", endstoneMessage)
        .SequenceEqual(["/raw <limit: int> <args: message>"])
);
Check(
    "endstone renders no usage without arguments",
    EndstoneCommandService.BuildUsages("bare", new CommandDefinition("bare", "d")).Length == 0
);
Check(
    "endstone maps a level to a permission node",
    EndstoneCommandService.BuildPermissions("mixed", endstoneMixed) is ["hosihikari.command.mixed"]
);
Check(
    "endstone sets no permission for Any",
    EndstoneCommandService.BuildPermissions("bare", new CommandDefinition("bare", "d")).Length == 0
);
Check(
    "endstone accepts a valid shape",
    !Throws<Exception>(() => EndstoneCommandService.ValidateArguments(endstoneMixed))
);
Check(
    "endstone rejects a required argument after an optional",
    Throws<ArgumentException>(() =>
        EndstoneCommandService.ValidateArguments(
            new CommandDefinition(
                "shape",
                "d",
                CommandPermission.Any,
                [
                    new CommandArgument("tail", CommandArgumentKind.String, false),
                    new CommandArgument("head", CommandArgumentKind.String),
                ]
            )
        )
    )
);
Check(
    "endstone rejects a duplicate argument name",
    Throws<ArgumentException>(() =>
        EndstoneCommandService.ValidateArguments(
            new CommandDefinition(
                "dupe",
                "d",
                CommandPermission.Any,
                [
                    new CommandArgument("same", CommandArgumentKind.String),
                    new CommandArgument("same", CommandArgumentKind.Integer),
                ]
            )
        )
    )
);
Check(
    "endstone rejects a blank argument name",
    Throws<ArgumentException>(() =>
        EndstoneCommandService.ValidateArguments(
            new CommandDefinition("blank", "d", CommandPermission.Any, [new CommandArgument(" ", CommandArgumentKind.String)])
        )
    )
);

// Bedrock async: the tick attaches, work drains once the fake tick fires, the context installs on
// that first tick, RunAsync faults through, and stopping refuses new work and faults pending.
{
    var bridge = new FakeAsyncBridge();
    var logs = new List<string>();
    var bedrockAsync = new Hosihikari.Extension.Async.Bedrock.BedrockAsyncService(bridge, logs.Add);
    Check("bedrock async is unavailable before start", !bedrockAsync.IsAvailable);
    Check(
        "bedrock async refuses Post before start",
        Throws<CarrierCapabilityUnavailableException>(() => bedrockAsync.Post(() => { }))
    );
    bedrockAsync.Start();
    Check("bedrock async attaches the tick", bridge.AttachCount == 1 && bridge.Callback != 0);
    Check("bedrock async is available after start", bedrockAsync.IsAvailable);
    var ranCount = 0;
    bedrockAsync.Post(() => ranCount++);
    bridge.Fire();
    Check("the tick drains posted work", ranCount == 1);
    Check("the first tick installs the context", bedrockAsync.HasSynchronizationContext);
    var completed = false;
    var task = bedrockAsync.RunAsync(() => completed = true);
    bridge.Fire();
    Check("RunAsync completes on the tick", completed && task.IsCompletedSuccessfully);
    var faulted = bedrockAsync.RunAsync(() => throw new InvalidOperationException("boom"));
    bridge.Fire();
    Check(
        "RunAsync faults with the work's exception",
        faulted.IsFaulted && faulted.Exception!.InnerException is InvalidOperationException { Message: "boom" }
    );
    var hanging = bedrockAsync.RunAsync(() => { });
    bedrockAsync.Stop();
    Check("stopping detaches the tick", bridge.DetachCount == 1);
    Check("bedrock async is unavailable after stop", !bedrockAsync.IsAvailable);
    Check(
        "stopping faults a pending task",
        Throws<CarrierCapabilityUnavailableException>(() => hanging.GetAwaiter().GetResult())
    );
    Check(
        "bedrock async refuses Post after stop",
        Throws<CarrierCapabilityUnavailableException>(() => bedrockAsync.Post(() => { }))
    );

    var failed = new FakeAsyncBridge { AttachResult = 7, LastErrorText = "no tick" };
    var failedService = new Hosihikari.Extension.Async.Bedrock.BedrockAsyncService(failed, logs.Add);
    Check(
        "a failed tick attach surfaces the shim error",
        Throws<InvalidOperationException>(failedService.Start)
    );
    Check("a failed tick attach leaves it unavailable", !failedService.IsAvailable);

    var capped = new FakeAsyncBridge();
    var cappedService = new Hosihikari.Extension.Async.Bedrock.BedrockAsyncService(capped, logs.Add);
    cappedService.Start();
    var drained = 0;
    for (var index = 0; index < 200; ++index)
    {
        cappedService.Post(() => drained++);
    }
    capped.Fire();
    Check("one tick drains at most the cap", drained == 128);
    capped.Fire();
    Check("the next tick continues the queue", drained == 200);
    cappedService.Stop();
}

// Bedrock hook: prepare stores the original, commit activates, and disposal unhooks once.
{
    var bridge = new FakeHookBridge { Original = 0x3000, Handle = 0x10 };
    var service = new Hosihikari.Extension.Hook.Bedrock.BedrockHookService(bridge);
    var bedrockHook = service.Attach(0x1000, 0x2000, HookPriority.High, suspendThreads: false);
    Check(
        "the hook adapter prepares and commits",
        bridge.Calls == "prepare(1000,2000,100,0),commit(10)"
    );
    Check("the hook adapter forwards the original", bedrockHook.Original == 0x3000);
    Check("the hook adapter forwards the target and detour", bedrockHook.Target == 0x1000 && bedrockHook.Detour == 0x2000);
    Check("the hook adapter reports installed", bedrockHook.IsInstalled);
    bedrockHook.Dispose();
    bedrockHook.Dispose();
    Check("disposal unhooks exactly once", bridge.Calls.EndsWith(",unhook(10,0)", StringComparison.Ordinal) && !bedrockHook.IsInstalled);

    var refusing = new FakeHookBridge { PrepareResult = 4, LastErrorText = "not relocatable" };
    var refusingService = new Hosihikari.Extension.Hook.Bedrock.BedrockHookService(refusing);
    Check(
        "a refused prepare surfaces the shim error",
        Throws<InvalidOperationException>(() => refusingService.Attach(0x1000, 0x2000))
    );
    Check("a refused prepare never commits", refusing.CommitCount == 0);

    var commitless = new FakeHookBridge { CommitResult = 5, Handle = 0x20 };
    var commitlessService = new Hosihikari.Extension.Hook.Bedrock.BedrockHookService(commitless);
    Check(
        "a failed commit surfaces the shim error",
        Throws<InvalidOperationException>(() => commitlessService.Attach(0x1000, 0x2000))
    );
    Check("a failed commit rolls the node back", commitless.Calls.EndsWith(",unhook(20,1)", StringComparison.Ordinal));

    Check(
        "the hook adapter refuses a zero target",
        Throws<ArgumentOutOfRangeException>(() => service.Attach(0, 0x2000))
    );
}

// Endstone hook: the same two-phase detour contract over the Endstone shim bridge.
{
    var bridge = new FakeEndstoneHookBridge { Original = 0x3000, Handle = 0x10 };
    var service = new EndstoneHookService(bridge);
    var endstoneHook = service.Attach(0x1000, 0x2000, HookPriority.High, suspendThreads: false);
    Check(
        "the Endstone hook adapter prepares and commits",
        bridge.Calls == "prepare(1000,2000,100,0),commit(10)"
    );
    Check("the Endstone hook adapter forwards the original", endstoneHook.Original == 0x3000);
    Check(
        "the Endstone hook adapter forwards the target and detour",
        endstoneHook.Target == 0x1000 && endstoneHook.Detour == 0x2000
    );
    Check("the Endstone hook adapter reports installed", endstoneHook.IsInstalled);
    endstoneHook.Dispose();
    endstoneHook.Dispose();
    Check(
        "Endstone hook disposal unhooks exactly once",
        bridge.Calls.EndsWith(",unhook(10,0)", StringComparison.Ordinal) && !endstoneHook.IsInstalled
    );

    var refusing = new FakeEndstoneHookBridge { PrepareResult = 4, LastErrorText = "not relocatable" };
    var refusingService = new EndstoneHookService(refusing);
    Check(
        "a refused Endstone prepare surfaces the shim error",
        Throws<InvalidOperationException>(() => refusingService.Attach(0x1000, 0x2000))
    );
    Check("a refused Endstone prepare never commits", refusing.CommitCount == 0);

    var commitless = new FakeEndstoneHookBridge { CommitResult = 5, Handle = 0x20 };
    var commitlessService = new EndstoneHookService(commitless);
    Check(
        "a failed Endstone commit surfaces the shim error",
        Throws<InvalidOperationException>(() => commitlessService.Attach(0x1000, 0x2000))
    );
    Check(
        "a failed Endstone commit rolls the node back",
        commitless.Calls.EndsWith(",unhook(20,1)", StringComparison.Ordinal)
    );

    Check(
        "the Endstone hook adapter refuses a zero target",
        Throws<ArgumentOutOfRangeException>(() => service.Attach(0, 0x2000))
    );
    Check(
        "the Endstone hook adapter refuses a zero detour",
        Throws<ArgumentOutOfRangeException>(() => service.Attach(0x1000, 0))
    );

    var stopBridge = new FakeEndstoneHookBridge { Original = 0x3000, Handle = 0x30 };
    var stopService = new EndstoneHookService(stopBridge);
    var firstStop = stopService.Attach(0x1000, 0x2000);
    var secondStop = stopService.Attach(0x1001, 0x2001);
    stopService.Stop();
    Check(
        "Endstone stop unhooks every installed hook",
        !firstStop.IsInstalled && !secondStop.IsInstalled && stopBridge.UnhookCount == 2
    );
}

// Bedrock event: attach marks available, join/leave publish views, chat cancel/rewrite decisions
// are written back, oversized rewrites fall back to allow, subscriber errors stay isolated, and
// stop detaches and ignores late callbacks.
{
    EventExtension.ResetAvailability();
    var eventBridge = new FakeEventBridge();
    var eventBus = new FakeEventBus();
    var eventLogs = new List<string>();
    var bedrockEvent = new BedrockEventService(eventBridge, eventBus, eventLogs.Add);
    Check("bedrock event is unavailable before start", !EventExtension.IsAvailable);
    bedrockEvent.Start();
    Check("bedrock event attaches once", eventBridge.AttachCount == 1 && eventBridge.Sink is not null);
    Check("bedrock event marks the capability available", EventExtension.IsAvailable);

    eventBridge.Emit(
        new BedrockEvent
        {
            Kind = BedrockEventKind.Join,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "12345",
        }
    );
    Check("join publishes a join event", eventBus.Published.OfType<PlayerJoinEvent>().Count() == 1);
    var joinView = eventBus.Published.OfType<PlayerJoinEvent>().Last().Player;
    Check("the join view carries name and xuid", joinView.Name == "Alex" && joinView.Xuid == "12345");
    Check(
        "the join view borrows the player",
        joinView.NativeView is InteropPlayer joined && joined.Handle == 0x5000
    );

    eventBridge.Emit(
        new BedrockEvent
        {
            Kind = BedrockEventKind.Leave,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "12345",
        }
    );
    var leaveView = eventBus.Published.OfType<PlayerLeaveEvent>().Last().Player;
    Check("leave publishes a leave event", leaveView.Name == "Alex" && leaveView.Xuid == "12345");

    PlayerChatEvent? seenChat = null;
    eventBus.Subscribe<PlayerChatEvent>(contract => seenChat = contract);
    var chatEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.Chat,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        Message = "hello",
        RewriteCapacity = 64,
    };
    eventBridge.Emit(chatEvent);
    Check(
        "chat publishes the message",
        seenChat is { Message: "hello" } && seenChat.Player.Name == "Alex"
    );
    Check("chat passes through by default", !chatEvent.Cancelled && chatEvent.RewrittenMessage is null);

    using (eventBus.Subscribe<PlayerChatEvent>(contract => contract.Cancel()))
    {
        chatEvent = new BedrockEvent
        {
            Kind = BedrockEventKind.Chat,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            Message = "hello",
            RewriteCapacity = 64,
        };
        eventBridge.Emit(chatEvent);
        Check(
            "a cancelled chat is written back",
            chatEvent.Cancelled && chatEvent.RewrittenMessage is null
        );
    }

    using (eventBus.Subscribe<PlayerChatEvent>(contract => contract.Message = "edited"))
    {
        chatEvent = new BedrockEvent
        {
            Kind = BedrockEventKind.Chat,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            Message = "hello",
            RewriteCapacity = 64,
        };
        eventBridge.Emit(chatEvent);
        Check(
            "a rewritten chat is written back",
            !chatEvent.Cancelled && chatEvent.RewrittenMessage == "edited"
        );
    }

    using (eventBus.Subscribe<PlayerChatEvent>(contract => contract.Message = new string('x', 8)))
    {
        chatEvent = new BedrockEvent
        {
            Kind = BedrockEventKind.Chat,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            Message = "hello",
            RewriteCapacity = 4,
        };
        eventBridge.Emit(chatEvent);
        Check(
            "an oversized rewrite falls back to allow",
            !chatEvent.Cancelled && chatEvent.RewrittenMessage is null
        );
        Check("an oversized rewrite is reported", eventLogs.Any(line => line.Contains("refused")));
    }

    using (eventBus.Subscribe<PlayerChatEvent>(contract => contract.Message = "éé"))
    {
        chatEvent = new BedrockEvent
        {
            Kind = BedrockEventKind.Chat,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            Message = "hello",
            RewriteCapacity = 3,
        };
        eventBridge.Emit(chatEvent);
        Check(
            "the rewrite cap is measured in UTF-8 bytes",
            !chatEvent.Cancelled && chatEvent.RewrittenMessage is null
        );
    }

    // Version 5 record layout and payload helpers.
    Check("the Bedrock event record is 632 bytes", Marshal.SizeOf<NativeEvent>() == 632);
    Check(
        "the Bedrock event v2 fields start at offset 96",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.Killer)).ToInt32() == 96
    );
    Check(
        "the Bedrock event world sits at offset 136",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.World)).ToInt32() == 136
    );
    Check(
        "the Bedrock event block states sit at offset 184",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.BlockStates)).ToInt32() == 184
    );
    Check(
        "the Bedrock event command sits at offset 264",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.Command)).ToInt32() == 264
    );
    Check(
        "the Bedrock event v3 fields start at offset 280",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.Face)).ToInt32() == 280
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.HasClickedPosition)).ToInt32() == 284
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ClickedX)).ToInt32() == 288
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ClickedY)).ToInt32() == 292
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ClickedZ)).ToInt32() == 296
    );
    Check(
        "the Bedrock event v4 fields start at offset 300",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ReplacedX)).ToInt32() == 300
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ReplacedY)).ToInt32() == 304
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ReplacedZ)).ToInt32() == 308
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ReplacedBlockType)).ToInt32() == 312
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ReplacedBlockStates)).ToInt32() == 328
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.AgainstX)).ToInt32() == 344
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.AgainstY)).ToInt32() == 348
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.AgainstZ)).ToInt32() == 352
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.AgainstBlockType)).ToInt32() == 360
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.AgainstBlockStates)).ToInt32() == 376
    );
    Check(
        "the Bedrock event v5 fields start at offset 392",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.KillerEntityId)).ToInt32() == 392
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.KillerEntityType)).ToInt32() == 400
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.DeathMessage)).ToInt32() == 416
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.DeathMessageParameters)).ToInt32()
                == 432
    );
    Check(
        "the Bedrock event v6 fields start at offset 448",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ItemData)).ToInt32() == 448
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ItemSlot)).ToInt32() == 452
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ItemDisplayName)).ToInt32() == 456
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ItemLore)).ToInt32() == 472
    );
    Check(
        "the Bedrock event v7 entity id sits at offset 488",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.EntityId)).ToInt32() == 488
    );
    Check(
        "the Bedrock event v8 fields start at offset 496",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.SourceEntityId)).ToInt32() == 496
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.SourceEntityType)).ToInt32()
                == 504
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.KnockbackX)).ToInt32() == 520
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.KnockbackY)).ToInt32() == 524
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.KnockbackZ)).ToInt32() == 528
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.FromX)).ToInt32() == 532
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.FromY)).ToInt32() == 536
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.FromZ)).ToInt32() == 540
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.FromYaw)).ToInt32() == 544
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.FromPitch)).ToInt32() == 548
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ToX)).ToInt32() == 552
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ToY)).ToInt32() == 556
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ToZ)).ToInt32() == 560
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ToYaw)).ToInt32() == 564
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ToPitch)).ToInt32() == 568
    );
    Check(
        "the Bedrock event v9 fields start at offset 576",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.SourceItemType)).ToInt32() == 576
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ResultItemType)).ToInt32() == 592
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.Direction)).ToInt32() == 608
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.SourceAmount)).ToInt32() == 612
            && Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.ResultAmount)).ToInt32() == 616
    );
    Check(
        "the Bedrock event v10 state sits at offset 624",
        Marshal.OffsetOf<NativeEvent>(nameof(NativeEvent.State)).ToInt32() == 624
    );
    Check(
        "Bedrock block states parse bool/string/int values",
        BedrockEventPayload.TryParseBlockStates(
            "{\"facing\":\"north\",\"lit\":true,\"age\":3}",
            out var parsedStates
        )
            && parsedStates.Count == 3
            && parsedStates["facing"] is "north"
            && parsedStates["lit"] is true
            && parsedStates["age"] is 3
    );
    Check(
        "Bedrock empty block states parse as empty",
        BedrockEventPayload.TryParseBlockStates("{}", out var emptyStates)
            && emptyStates.Count == 0
    );
    Check(
        "Bedrock malformed block states are rejected",
        !BedrockEventPayload.TryParseBlockStates("[1]", out _)
            && !BedrockEventPayload.TryParseBlockStates("{\"a\":1.5}", out _)
            && !BedrockEventPayload.TryParseBlockStates("not json", out _)
    );
    Check(
        "Bedrock death message parameters parse as a string array",
        BedrockEventPayload.TryParseStringArray("[\"Alex\",\"Zombie\"]", out var parsedMessageParams)
            && parsedMessageParams is ["Alex", "Zombie"]
            && BedrockEventPayload.TryParseStringArray("[]", out var emptyMessageParams)
            && emptyMessageParams.Count == 0
            && BedrockEventPayload.TryParseStringArray(string.Empty, out var missingMessageParams)
            && missingMessageParams.Count == 0
            && !BedrockEventPayload.TryParseStringArray("{\"a\":1}", out _)
            && !BedrockEventPayload.TryParseStringArray("[1]", out _)
            && !BedrockEventPayload.TryParseStringArray("not json", out _)
    );
    Check(
        "Bedrock interact actions map one to one",
        BedrockEventPayload.TryMapInteractAction(0, out var leftBlockAction)
            && leftBlockAction == PlayerInteractAction.LeftClickBlock
            && BedrockEventPayload.TryMapInteractAction(1, out var rightBlockAction)
            && rightBlockAction == PlayerInteractAction.RightClickBlock
            && BedrockEventPayload.TryMapInteractAction(2, out var leftAirAction)
            && leftAirAction == PlayerInteractAction.LeftClickAir
            && BedrockEventPayload.TryMapInteractAction(3, out var rightAirAction)
            && rightAirAction == PlayerInteractAction.RightClickAir
            && !BedrockEventPayload.TryMapInteractAction(4, out _)
    );

    // Block events: snapshots and cancel write-back.
    var blockBreakEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.BlockBreak,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Overworld",
        X = 10,
        Y = 64,
        Z = -3,
        BlockType = "minecraft:stone",
        BlockStates = "{\"age\":2,\"lit\":false}",
        ItemType = "minecraft:iron_pickaxe",
    };
    eventBridge.Emit(blockBreakEvent);
    var blockBreakPublished = eventBus.Published.OfType<BlockBreakEvent>().Last();
    Check(
        "block break publishes the block snapshot",
        blockBreakPublished.Player.Name == "Alex"
            && blockBreakPublished.World == "Overworld"
            && blockBreakPublished is { X: 10, Y: 64, Z: -3, BlockType: "minecraft:stone" }
            && blockBreakPublished.BlockStates.Count == 2
            && blockBreakPublished.BlockStates["age"] is 2
            && blockBreakPublished.BlockStates["lit"] is false
            && blockBreakPublished.BlockStatesJson == "{\"age\":2,\"lit\":false}"
            && !blockBreakEvent.Cancelled
    );
    Check(
        "block break carries its held item",
        blockBreakPublished.HasItem
            && blockBreakPublished.ItemType == "minecraft:iron_pickaxe"
    );
    var blockBreakItemlessEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.BlockBreak,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Overworld",
        X = 10,
        Y = 64,
        Z = -3,
        BlockType = "minecraft:stone",
        BlockStates = "{}",
    };
    eventBridge.Emit(blockBreakItemlessEvent);
    var blockBreakItemlessPublished = eventBus.Published.OfType<BlockBreakEvent>().Last();
    Check(
        "a legacy block break without item_type has no held item",
        !blockBreakItemlessPublished.HasItem
            && blockBreakItemlessPublished.ItemType == string.Empty
    );
    using (eventBus.Subscribe<BlockBreakEvent>(contract => contract.Cancel()))
    {
        var cancelledBreak = new BedrockEvent
        {
            Kind = BedrockEventKind.BlockBreak,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            World = "Overworld",
            X = 1,
            Y = 2,
            Z = 3,
            BlockType = "minecraft:dirt",
            BlockStates = "{}",
        };
        eventBridge.Emit(cancelledBreak);
        Check("a cancelled block break is written back", cancelledBreak.Cancelled);
    }

    var blockPlaceEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.BlockPlace,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Nether",
        X = 1,
        Y = 2,
        Z = 3,
        BlockType = "minecraft:oak_log",
        BlockStates = "{}",
        ItemType = "minecraft:oak_log",
        ReplacedX = 1,
        ReplacedY = 2,
        ReplacedZ = 3,
        ReplacedBlockType = "minecraft:air",
        ReplacedBlockStates = "{}",
        AgainstX = 1,
        AgainstY = 1,
        AgainstZ = 3,
        AgainstBlockType = "minecraft:stone",
        AgainstBlockStates = "{\"lit\":true}",
    };
    eventBridge.Emit(blockPlaceEvent);
    var blockPlacePublished = eventBus.Published.OfType<BlockPlaceEvent>().Last();
    Check(
        "block place publishes the block snapshot",
        blockPlacePublished.World == "Nether"
            && blockPlacePublished is { X: 1, Y: 2, Z: 3, BlockType: "minecraft:oak_log" }
            && blockPlacePublished.BlockStates.Count == 0
            && blockPlacePublished.BlockStatesJson is null
            && !blockPlaceEvent.Cancelled
    );
    Check(
        "block place carries its held item",
        blockPlacePublished.HasItem && blockPlacePublished.ItemType == "minecraft:oak_log"
    );
    Check(
        "block place carries its replaced and against blocks",
        blockPlacePublished.ReplacedBlock is { X: 1, Y: 2, Z: 3, BlockType: "minecraft:air" }
            && blockPlacePublished.ReplacedBlock.BlockStates.Count == 0
            && blockPlacePublished.AgainstBlock is { X: 1, Y: 1, Z: 3, BlockType: "minecraft:stone" }
            && blockPlacePublished.AgainstBlock.BlockStates["lit"] is true
            && blockPlacePublished.AgainstBlock.BlockStatesJson == "{\"lit\":true}"
    );
    using (eventBus.Subscribe<BlockPlaceEvent>(contract => contract.Cancel()))
    {
        var cancelledPlace = new BedrockEvent
        {
            Kind = BedrockEventKind.BlockPlace,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            World = "Nether",
            X = 1,
            Y = 2,
            Z = 3,
            BlockType = "minecraft:oak_log",
            BlockStates = "{}",
        };
        eventBridge.Emit(cancelledPlace);
        Check("a cancelled block place is written back", cancelledPlace.Cancelled);
        Check(
            "a block place without item_type has no held item",
            eventBus.Published.OfType<BlockPlaceEvent>().Last() is
            {
                HasItem: false,
                ItemType: "",
                ReplacedBlock: null,
                AgainstBlock: null
            }
        );
    }

    // Interaction events: block and air shapes, cancel write-back and unknown actions.
    var interactBlockEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerInteract,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "TheEnd",
        HasBlock = true,
        InteractAction = 1,
        X = 4,
        Y = 5,
        Z = 6,
        BlockType = "minecraft:obsidian",
        BlockStates = "{\"lit\":true}",
        Face = 1,
        HasClickedPosition = true,
        ClickedX = 0.25f,
        ClickedY = 1.0f,
        ClickedZ = 0.75f,
        ItemType = "minecraft:diamond_sword",
    };
    eventBridge.Emit(interactBlockEvent);
    var interactBlockPublished = eventBus.Published.OfType<PlayerInteractEvent>().Last();
    Check(
        "a block interaction publishes the right-click snapshot",
        interactBlockPublished.Action == PlayerInteractAction.RightClickBlock
            && interactBlockPublished.HasBlock
            && interactBlockPublished.World == "TheEnd"
            && interactBlockPublished is { X: 4, Y: 5, Z: 6, BlockType: "minecraft:obsidian" }
            && interactBlockPublished.BlockStates["lit"] is true
            && !interactBlockEvent.Cancelled
    );
    Check(
        "a block interaction carries its face and clicked position",
        interactBlockPublished.Face == BlockFace.Up
            && interactBlockPublished.ClickedPosition == new Vector3(0.25f, 1.0f, 0.75f)
    );
    Check(
        "a block interaction carries its held item",
        interactBlockPublished.HasItem
            && interactBlockPublished.ItemType == "minecraft:diamond_sword"
    );
    var interactLegacyEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerInteract,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "TheEnd",
        HasBlock = true,
        InteractAction = 1,
        X = 4,
        Y = 5,
        Z = 6,
        BlockType = "minecraft:obsidian",
    };
    eventBridge.Emit(interactLegacyEvent);
    var interactLegacyPublished = eventBus.Published.OfType<PlayerInteractEvent>().Last();
    Check(
        "a block interaction without geometry defaults to unknown face and no click point",
        interactLegacyPublished.Face == BlockFace.Unknown
            && interactLegacyPublished.ClickedPosition is null
    );
    Check(
        "a block interaction without an item reports no held item",
        !interactLegacyPublished.HasItem && interactLegacyPublished.ItemType == string.Empty
    );
    var interactBadFaceEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerInteract,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "TheEnd",
        HasBlock = true,
        InteractAction = 1,
        X = 4,
        Y = 5,
        Z = 6,
        BlockType = "minecraft:obsidian",
        Face = 9,
    };
    eventBridge.Emit(interactBadFaceEvent);
    Check(
        "an unknown native face maps to the unknown face",
        eventBus.Published.OfType<PlayerInteractEvent>().Last().Face == BlockFace.Unknown
    );
    var interactAirEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerInteract,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Overworld",
        HasBlock = false,
        InteractAction = 2,
    };
    eventBridge.Emit(interactAirEvent);
    var interactAirPublished = eventBus.Published.OfType<PlayerInteractEvent>().Last();
    Check(
        "an air interaction publishes the air shape",
        interactAirPublished.Action == PlayerInteractAction.LeftClickAir
            && !interactAirPublished.HasBlock
            && interactAirPublished.World == "Overworld"
            && interactAirPublished is { X: 0, Y: 0, Z: 0, BlockType: "", BlockStatesJson: null }
            && interactAirPublished.BlockStates.Count == 0
            && interactAirPublished.Face == BlockFace.Unknown
            && interactAirPublished.ClickedPosition is null
            && !interactAirPublished.HasItem
            && interactAirPublished.ItemType == string.Empty
    );
    var interactAirItemEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerInteract,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Overworld",
        HasBlock = false,
        InteractAction = 2,
        ItemType = "minecraft:shield",
    };
    eventBridge.Emit(interactAirItemEvent);
    var interactAirItemPublished = eventBus.Published.OfType<PlayerInteractEvent>().Last();
    Check(
        "an air interaction carries its held item",
        interactAirItemPublished.HasItem
            && interactAirItemPublished.ItemType == "minecraft:shield"
            && interactAirItemPublished.Face == BlockFace.Unknown
            && interactAirItemPublished.ClickedPosition is null
    );
    using (eventBus.Subscribe<PlayerInteractEvent>(contract => contract.Cancel()))
    {
        var cancelledInteract = new BedrockEvent
        {
            Kind = BedrockEventKind.PlayerInteract,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            World = "Overworld",
            HasBlock = false,
            InteractAction = 3,
        };
        eventBridge.Emit(cancelledInteract);
        Check("a cancelled interaction is written back", cancelledInteract.Cancelled);
    }

    var publishedBeforeUnknownAction = eventBus.Published.Count;
    eventBridge.Emit(
        new BedrockEvent
        {
            Kind = BedrockEventKind.PlayerInteract,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            World = "Overworld",
            InteractAction = 9,
        }
    );
    Check(
        "an unknown interaction action is ignored",
        eventBus.Published.Count == publishedBeforeUnknownAction
            && eventLogs.Any(line => line.Contains("interaction action", StringComparison.Ordinal))
    );

    // Command events: publish, cancel and rewrite write-back.
    var bedrockCommandEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerCommand,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        Command = "say hi",
        RewriteCapacity = 64,
    };
    eventBridge.Emit(bedrockCommandEvent);
    var commandPublished = eventBus.Published.OfType<PlayerCommandEvent>().Last();
    Check(
        "a player command publishes the command line",
        commandPublished.Player.Name == "Alex"
            && commandPublished.Command == "say hi"
            && !bedrockCommandEvent.Cancelled
            && bedrockCommandEvent.RewrittenCommand is null
    );
    using (eventBus.Subscribe<PlayerCommandEvent>(contract => contract.Cancel()))
    {
        var cancelledCommand = new BedrockEvent
        {
            Kind = BedrockEventKind.PlayerCommand,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            Command = "say hi",
            RewriteCapacity = 64,
        };
        eventBridge.Emit(cancelledCommand);
        Check(
            "a cancelled command is written back",
            cancelledCommand.Cancelled && cancelledCommand.RewrittenCommand is null
        );
    }
    using (eventBus.Subscribe<PlayerCommandEvent>(contract => contract.Command = "say bye"))
    {
        var rewrittenCommand = new BedrockEvent
        {
            Kind = BedrockEventKind.PlayerCommand,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            Command = "say hi",
            RewriteCapacity = 64,
        };
        eventBridge.Emit(rewrittenCommand);
        Check(
            "a rewritten command is written back",
            !rewrittenCommand.Cancelled && rewrittenCommand.RewrittenCommand == "say bye"
        );
    }
    using (eventBus.Subscribe<PlayerCommandEvent>(contract => contract.Command = new string('x', 8)))
    {
        var oversizedCommand = new BedrockEvent
        {
            Kind = BedrockEventKind.PlayerCommand,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            Command = "say hi",
            RewriteCapacity = 4,
        };
        eventBridge.Emit(oversizedCommand);
        Check(
            "an oversized command rewrite falls back to allow",
            !oversizedCommand.Cancelled && oversizedCommand.RewrittenCommand is null
        );
    }

    // Death events: player and mob shapes with killer attribution.
    eventBridge.Emit(
        new BedrockEvent
        {
            Kind = BedrockEventKind.EntityDeath,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            World = "Overworld",
            X = 7,
            Y = 65,
            Z = 8,
            IsPlayer = true,
            EntityType = "minecraft:player",
            DamageType = "entity_attack",
            Killer = 0x6000,
            KillerName = "Steve",
            KillerXuid = "42",
            KillerEntityId = 9001,
            KillerEntityType = "minecraft:player",
            DeathMessage = "death.attack.mob",
            DeathMessageParameters = "[\"Alex\",\"Steve\"]",
        }
    );
    var playerDeathPublished = eventBus.Published.OfType<EntityDeathEvent>().Last();
    Check(
        "a player death publishes the player and killer views",
        playerDeathPublished.EntityType == "minecraft:player"
            && playerDeathPublished.Player is { Name: "Alex", Xuid: "1" }
            && playerDeathPublished.Player.NativeView is InteropPlayer diedPlayer
            && diedPlayer.Handle == 0x5000
            && playerDeathPublished.Killer is { Name: "Steve", Xuid: "42" }
            && playerDeathPublished.Killer.NativeView is InteropPlayer killerPlayer
            && killerPlayer.Handle == 0x6000
            && playerDeathPublished.DamageType == "entity_attack"
            && playerDeathPublished.World == "Overworld"
            && playerDeathPublished is { X: 7, Y: 65, Z: 8 }
    );
    Check(
        "a player death publishes the killer entity and death message",
        playerDeathPublished.KillerEntityType == "minecraft:player"
            && playerDeathPublished.KillerEntityId == 9001
            && playerDeathPublished.DeathMessage == "death.attack.mob"
            && playerDeathPublished.DeathMessageParameters is ["Alex", "Steve"]
    );
    eventBridge.Emit(
        new BedrockEvent
        {
            Kind = BedrockEventKind.EntityDeath,
            World = "Nether",
            X = 1,
            Y = 2,
            Z = 3,
            IsPlayer = false,
            EntityType = "minecraft:zombie",
            DamageType = "fire",
            KillerEntityId = 777,
            KillerEntityType = "minecraft:zombie",
            DeathMessage = "death.attack.mob",
            DeathMessageParameters = "[\"Zombie\"]",
        }
    );
    var mobDeathPublished = eventBus.Published.OfType<EntityDeathEvent>().Last();
    Check(
        "a mob death leaves player and killer null",
        mobDeathPublished.EntityType == "minecraft:zombie"
            && mobDeathPublished.Player is null
            && mobDeathPublished.Killer is null
            && mobDeathPublished.DamageType == "fire"
            && mobDeathPublished.World == "Nether"
            && mobDeathPublished is { X: 1, Y: 2, Z: 3 }
    );
    Check(
        "a mob death publishes the non-player killer entity without a death message",
        mobDeathPublished.KillerEntityType == "minecraft:zombie"
            && mobDeathPublished.KillerEntityId == 777
            && mobDeathPublished.DeathMessage == string.Empty
            && mobDeathPublished.DeathMessageParameters.Count == 0
    );
    eventBridge.Emit(
        new BedrockEvent
        {
            Kind = BedrockEventKind.EntityDeath,
            World = "Overworld",
            IsPlayer = true,
            EntityType = "minecraft:player",
            DamageType = "entity_attack",
            KillerEntityType = "minecraft:zombie",
            KillerEntityId = 12,
            DeathMessage = "death.attack.mob",
            DeathMessageParameters = "not json",
        }
    );
    var malformedDeath = eventBus.Published.OfType<EntityDeathEvent>().Last();
    Check(
        "a malformed death message parameter payload falls back to empty",
        malformedDeath.DeathMessage == "death.attack.mob"
            && malformedDeath.KillerEntityType == "minecraft:zombie"
            && malformedDeath.KillerEntityId == 12
            && malformedDeath.DeathMessageParameters.Count == 0
            && eventLogs.Any(line =>
                line.Contains("death message parameter", StringComparison.Ordinal)
            )
    );

    // Drop and pickup events: publish and cancel write-back.
    var dropEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerDropItem,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Overworld",
        X = 11,
        Y = 66,
        Z = 12,
        ItemType = "minecraft:diamond",
        Amount = 3,
    };
    eventBridge.Emit(dropEvent);
    var dropPublished = eventBus.Published.OfType<PlayerDropItemEvent>().Last();
    Check(
        "a drop publishes the item snapshot",
        dropPublished.Player.Name == "Alex"
            && dropPublished is { World: "Overworld", X: 11, Y: 66, Z: 12 }
            && dropPublished.ItemType == "minecraft:diamond"
            && dropPublished.Amount == 3
            && ReferenceEquals(dropPublished.Meta, ItemMetaSnapshot.Empty)
            && dropPublished.Slot == -1
            && !dropEvent.Cancelled
    );
    var dropWithMetaEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerDropItem,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Overworld",
        X = 11,
        Y = 66,
        Z = 12,
        ItemType = "minecraft:diamond_sword",
        Amount = 1,
        ItemData = 5,
        ItemDisplayName = "Lucky Blade",
        ItemLore = "[\"Sharp\",\"Glowing\"]",
    };
    eventBridge.Emit(dropWithMetaEvent);
    var dropWithMetaPublished = eventBus.Published.OfType<PlayerDropItemEvent>().Last();
    Check(
        "a Bedrock v6 drop publishes its item metadata",
        dropWithMetaPublished.Meta is { Data: 5, DisplayName: "Lucky Blade" }
            && dropWithMetaPublished.Meta.Lore is ["Sharp", "Glowing"]
            && dropWithMetaPublished.Slot == -1
    );
    var malformedLoreDrop = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerDropItem,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Overworld",
        ItemType = "minecraft:diamond",
        Amount = 1,
        ItemData = 2,
        ItemLore = "{\"not\":\"an array\"}",
    };
    eventBridge.Emit(malformedLoreDrop);
    var malformedLorePublished = eventBus.Published.OfType<PlayerDropItemEvent>().Last();
    Check(
        "a malformed Bedrock item lore falls back to empty and is logged",
        malformedLorePublished.Meta is { Data: 2, DisplayName: "", Lore.Count: 0 }
            && eventLogs.Any(line => line.Contains("item lore", StringComparison.Ordinal))
    );
    using (eventBus.Subscribe<PlayerDropItemEvent>(contract => contract.Cancel()))
    {
        var cancelledDrop = new BedrockEvent
        {
            Kind = BedrockEventKind.PlayerDropItem,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            World = "Overworld",
            ItemType = "minecraft:diamond",
            Amount = 1,
        };
        eventBridge.Emit(cancelledDrop);
        Check("a cancelled drop is written back", cancelledDrop.Cancelled);
    }

    var pickupEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerPickupItem,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Overworld",
        X = 21,
        Y = 67,
        Z = 22,
        ItemType = "minecraft:emerald",
        Amount = 2,
    };
    eventBridge.Emit(pickupEvent);
    var pickupPublished = eventBus.Published.OfType<PlayerPickupItemEvent>().Last();
    Check(
        "a pickup publishes the item snapshot",
        pickupPublished.Player.Name == "Alex"
            && pickupPublished is { World: "Overworld", X: 21, Y: 67, Z: 22 }
            && pickupPublished.ItemType == "minecraft:emerald"
            && pickupPublished.Amount == 2
            && ReferenceEquals(pickupPublished.Meta, ItemMetaSnapshot.Empty)
            && pickupPublished.Slot == -1
            && !pickupEvent.Cancelled
    );
    var pickupWithMetaEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerPickupItem,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Overworld",
        X = 21,
        Y = 67,
        Z = 22,
        ItemType = "minecraft:emerald",
        Amount = 2,
        ItemData = 1,
        ItemSlot = 9,
        ItemDisplayName = "Trade Gem",
        ItemLore = "[\"Rare\"]",
    };
    eventBridge.Emit(pickupWithMetaEvent);
    var pickupWithMetaPublished = eventBus.Published.OfType<PlayerPickupItemEvent>().Last();
    Check(
        "a Bedrock v6 pickup publishes its item metadata and favored slot",
        pickupWithMetaPublished.Meta is { Data: 1, DisplayName: "Trade Gem" }
            && pickupWithMetaPublished.Meta.Lore is ["Rare"]
            && pickupWithMetaPublished.Slot == 9
    );
    var negativeSlotPickup = new BedrockEvent
    {
        Kind = BedrockEventKind.PlayerPickupItem,
        Player = 0x5000,
        Name = "Alex",
        Xuid = "1",
        World = "Overworld",
        ItemType = "minecraft:emerald",
        Amount = 1,
        ItemSlot = -5,
    };
    eventBridge.Emit(negativeSlotPickup);
    Check(
        "a negative Bedrock pickup slot normalizes to unknown",
        eventBus.Published.OfType<PlayerPickupItemEvent>().Last().Slot == -1
    );
    using (eventBus.Subscribe<PlayerPickupItemEvent>(contract => contract.Cancel()))
    {
        var cancelledPickup = new BedrockEvent
        {
            Kind = BedrockEventKind.PlayerPickupItem,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
            World = "Overworld",
            ItemType = "minecraft:emerald",
            Amount = 2,
        };
        eventBridge.Emit(cancelledPickup);
        Check("a cancelled pickup is written back", cancelledPickup.Cancelled);
    }

    // Entity spawn, remove and explosion events: layered entity fields and cancel write-back.
    var entitySpawnEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.EntitySpawn,
        EntityType = "minecraft:zombie",
        EntityId = 0,
        World = "Overworld",
        X = 3,
        Y = 64,
        Z = -4,
    };
    eventBridge.Emit(entitySpawnEvent);
    var entitySpawnPublished = eventBus.Published.OfType<EntitySpawnEvent>().Last();
    Check(
        "an entity spawn publishes the contract",
        entitySpawnPublished is
        {
            EntityType: "minecraft:zombie",
            EntityId: 0,
            World: "Overworld",
            X: 3,
            Y: 64,
            Z: -4,
        } && !entitySpawnEvent.Cancelled
    );
    using (eventBus.Subscribe<EntitySpawnEvent>(contract => contract.Cancel()))
    {
        var cancelledSpawn = new BedrockEvent
        {
            Kind = BedrockEventKind.EntitySpawn,
            EntityType = "minecraft:zombie",
            World = "Overworld",
        };
        eventBridge.Emit(cancelledSpawn);
        Check("a cancelled entity spawn is written back", cancelledSpawn.Cancelled);
    }
    var entityRemoveEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.EntityRemove,
        EntityType = "minecraft:armor_stand",
        EntityId = 91,
        World = "Nether",
        X = -5,
        Y = 72,
        Z = 8,
    };
    eventBridge.Emit(entityRemoveEvent);
    var entityRemovePublished = eventBus.Published.OfType<EntityRemoveEvent>().Last();
    Check(
        "an entity remove publishes the observation-only contract",
        entityRemovePublished is
        {
            EntityType: "minecraft:armor_stand",
            EntityId: 91,
            World: "Nether",
            X: -5,
            Y: 72,
            Z: 8,
        } && !entityRemoveEvent.Cancelled
    );
    var entityExplodeEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.EntityExplode,
        EntityType = "minecraft:creeper",
        EntityId = 92,
        World = "TheEnd",
        X = 9,
        Y = 70,
        Z = -2,
    };
    eventBridge.Emit(entityExplodeEvent);
    var entityExplodePublished = eventBus.Published.OfType<EntityExplodeEvent>().Last();
    Check(
        "an entity explode publishes the contract",
        entityExplodePublished is
        {
            EntityType: "minecraft:creeper",
            EntityId: 92,
            World: "TheEnd",
            X: 9,
            Y: 70,
            Z: -2,
        } && !entityExplodeEvent.Cancelled
    );
    using (eventBus.Subscribe<EntityExplodeEvent>(contract => contract.Cancel()))
    {
        var cancelledExplode = new BedrockEvent
        {
            Kind = BedrockEventKind.EntityExplode,
            EntityType = "minecraft:creeper",
            World = "TheEnd",
        };
        eventBridge.Emit(cancelledExplode);
        Check("a cancelled entity explode is written back", cancelledExplode.Cancelled);
    }
    var bedrockBlockExplodeEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.BlockExplode,
        EntityId = 0,
        World = "Overworld",
        X = 6,
        Y = 60,
        Z = 7,
        BlockType = "minecraft:bed",
        BlockStates = "{\"occupied\":false,\"part\":\"foot\"}",
    };
    eventBridge.Emit(bedrockBlockExplodeEvent);
    var blockExplodePublished = eventBus.Published.OfType<BlockExplodeEvent>().Last();
    Check(
        "a block explode publishes the block snapshot",
        blockExplodePublished is
        {
            World: "Overworld",
            X: 6,
            Y: 60,
            Z: 7,
            BlockType: "minecraft:bed",
        }
            && blockExplodePublished.BlockStates.Count == 2
            && blockExplodePublished.BlockStates["occupied"] is false
            && (string)blockExplodePublished.BlockStates["part"] == "foot"
            && blockExplodePublished.BlockStatesJson
                == "{\"occupied\":false,\"part\":\"foot\"}"
            && !bedrockBlockExplodeEvent.Cancelled
    );
    using (eventBus.Subscribe<BlockExplodeEvent>(contract => contract.Cancel()))
    {
        var cancelledBlockExplode = new BedrockEvent
        {
            Kind = BedrockEventKind.BlockExplode,
            World = "Overworld",
            BlockType = "minecraft:bed",
            BlockStates = "{}",
        };
        eventBridge.Emit(cancelledBlockExplode);
        Check("a cancelled block explode is written back", cancelledBlockExplode.Cancelled);
    }

    // Entity knockback and teleport events: source/vector and location fields, cancel and rewrite.
    var bedrockKnockbackEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.EntityKnockback,
        EntityType = "minecraft:zombie",
        EntityId = 71,
        World = "Overworld",
        X = 4,
        Y = 65,
        Z = -3,
        SourceEntityType = "minecraft:player",
        SourceEntityId = 18,
        KnockbackX = 0.5f,
        KnockbackY = 0.4f,
        KnockbackZ = -0.3f,
    };
    eventBridge.Emit(bedrockKnockbackEvent);
    var bedrockKnockbackPublished = eventBus.Published.OfType<EntityKnockbackEvent>().Last();
    Check(
        "an entity knockback publishes the source and vector",
        bedrockKnockbackPublished is
        {
            EntityType: "minecraft:zombie",
            EntityId: 71,
            World: "Overworld",
            X: 4,
            Y: 65,
            Z: -3,
            SourceEntityType: "minecraft:player",
            SourceEntityId: 18,
        }
            && bedrockKnockbackPublished.Knockback == new Vector3(0.5f, 0.4f, -0.3f)
            && !bedrockKnockbackEvent.Cancelled
    );
    using (eventBus.Subscribe<EntityKnockbackEvent>(contract => contract.Cancel()))
    {
        var cancelledKnockback = new BedrockEvent
        {
            Kind = BedrockEventKind.EntityKnockback,
            EntityType = "minecraft:zombie",
            World = "Overworld",
        };
        eventBridge.Emit(cancelledKnockback);
        Check("a cancelled entity knockback is written back", cancelledKnockback.Cancelled);
    }
    var bedrockTeleportEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.EntityTeleport,
        EntityType = "minecraft:cow",
        EntityId = 72,
        World = "Overworld",
        FromX = 1.5f,
        FromY = 64.0f,
        FromZ = 2.5f,
        FromYaw = 90.0f,
        FromPitch = 10.0f,
        ToX = 20.0f,
        ToY = 65.0f,
        ToZ = -4.0f,
        ToYaw = 180.0f,
        ToPitch = 0.0f,
    };
    eventBridge.Emit(bedrockTeleportEvent);
    var bedrockTeleportPublished = eventBus.Published.OfType<EntityTeleportEvent>().Last();
    Check(
        "an entity teleport publishes its entity and locations",
        bedrockTeleportPublished is { EntityType: "minecraft:cow", EntityId: 72 }
            && bedrockTeleportPublished.From is
            {
                World: "Overworld",
                X: 1.5f,
                Y: 64.0f,
                Z: 2.5f,
                Yaw: 90.0f,
                Pitch: 10.0f,
            }
            && bedrockTeleportPublished.To is
            {
                World: "Overworld",
                X: 20.0f,
                Y: 65.0f,
                Z: -4.0f,
                Yaw: 180.0f,
                Pitch: 0.0f,
            }
            && !bedrockTeleportEvent.Cancelled
    );
    using (
        eventBus.Subscribe<EntityTeleportEvent>(contract =>
            contract.To = new PlayerLocation("Nether", 7.0f, 70.0f, 8.0f, 45.0f, 15.0f)
        )
    )
    {
        var rewrittenTeleport = new BedrockEvent
        {
            Kind = BedrockEventKind.EntityTeleport,
            EntityType = "minecraft:cow",
            EntityId = 73,
            World = "Overworld",
            ToX = 20.0f,
            ToY = 65.0f,
            ToZ = -4.0f,
        };
        eventBridge.Emit(rewrittenTeleport);
        Check(
            "a replaced entity teleport destination is written back",
            rewrittenTeleport.ToX == 7.0f
                && rewrittenTeleport.ToY == 70.0f
                && rewrittenTeleport.ToZ == 8.0f
                && rewrittenTeleport.ToYaw == 45.0f
                && rewrittenTeleport.ToPitch == 15.0f
                && !rewrittenTeleport.Cancelled
        );
    }
    using (eventBus.Subscribe<EntityTeleportEvent>(contract => contract.Cancel()))
    {
        var cancelledTeleport = new BedrockEvent
        {
            Kind = BedrockEventKind.EntityTeleport,
            EntityType = "minecraft:cow",
            World = "Overworld",
        };
        eventBridge.Emit(cancelledTeleport);
        Check("a cancelled entity teleport is written back", cancelledTeleport.Cancelled);
    }

    // Block cook, piston and leaves-decay events: snapshots, direction and cancel.
    var bedrockBlockCookEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.BlockCook,
        World = "Overworld",
        X = -86,
        Y = 101,
        Z = 12,
        BlockType = "minecraft:campfire",
        BlockStates = "{\"extinguished\":false}",
        SourceItemType = "minecraft:beef",
        SourceAmount = 1,
        ResultItemType = "minecraft:cooked_beef",
        ResultAmount = 1,
    };
    eventBridge.Emit(bedrockBlockCookEvent);
    var bedrockBlockCookPublished = eventBus.Published.OfType<BlockCookEvent>().Last();
    Check(
        "a block cook publishes the source and result snapshots",
        bedrockBlockCookPublished is
        {
            World: "Overworld",
            X: -86,
            Y: 101,
            Z: 12,
            BlockType: "minecraft:campfire",
            SourceItemType: "minecraft:beef",
            SourceAmount: 1,
            ResultItemType: "minecraft:cooked_beef",
            ResultAmount: 1,
        }
            && bedrockBlockCookPublished.BlockStates.Count == 1
            && bedrockBlockCookPublished.BlockStates["extinguished"] is false
            && bedrockBlockCookPublished.BlockStatesJson == "{\"extinguished\":false}"
            && !bedrockBlockCookEvent.Cancelled
    );
    using (eventBus.Subscribe<BlockCookEvent>(contract => contract.Cancel()))
    {
        var cancelledCook = new BedrockEvent
        {
            Kind = BedrockEventKind.BlockCook,
            World = "Overworld",
            BlockType = "minecraft:campfire",
        };
        eventBridge.Emit(cancelledCook);
        Check("a cancelled block cook is written back", cancelledCook.Cancelled);
    }
    var bedrockPistonExtendEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.BlockPistonExtend,
        World = "Overworld",
        X = -90,
        Y = 101,
        Z = 6,
        BlockType = "minecraft:sticky_piston",
        BlockStates = "{\"facing_direction\":4}",
        Direction = (int)BlockFace.East,
    };
    eventBridge.Emit(bedrockPistonExtendEvent);
    var bedrockPistonExtendPublished = eventBus.Published.OfType<BlockPistonExtendEvent>().Last();
    Check(
        "a block piston extend publishes the block and direction",
        bedrockPistonExtendPublished is
        {
            World: "Overworld",
            X: -90,
            Y: 101,
            Z: 6,
            BlockType: "minecraft:sticky_piston",
            Direction: BlockFace.East,
        }
            && bedrockPistonExtendPublished.BlockStates.Count == 1
            && bedrockPistonExtendPublished.BlockStates["facing_direction"] is 4
            && !bedrockPistonExtendEvent.Cancelled
    );
    using (eventBus.Subscribe<BlockPistonExtendEvent>(contract => contract.Cancel()))
    {
        var cancelledPistonExtend = new BedrockEvent
        {
            Kind = BedrockEventKind.BlockPistonExtend,
            World = "Overworld",
            BlockType = "minecraft:piston",
        };
        eventBridge.Emit(cancelledPistonExtend);
        Check("a cancelled block piston extend is written back", cancelledPistonExtend.Cancelled);
    }
    var bedrockPistonRetractEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.BlockPistonRetract,
        World = "Overworld",
        X = -90,
        Y = 101,
        Z = 6,
        BlockType = "minecraft:sticky_piston",
        BlockStates = "{\"facing_direction\":4}",
        Direction = (int)BlockFace.West,
    };
    eventBridge.Emit(bedrockPistonRetractEvent);
    var bedrockPistonRetractPublished = eventBus.Published.OfType<BlockPistonRetractEvent>().Last();
    Check(
        "a block piston retract publishes the block and opposite direction",
        bedrockPistonRetractPublished is
        {
            World: "Overworld",
            X: -90,
            Y: 101,
            Z: 6,
            BlockType: "minecraft:sticky_piston",
            Direction: BlockFace.West,
        }
            && bedrockPistonRetractPublished.BlockStates.Count == 1
            && !bedrockPistonRetractEvent.Cancelled
    );
    using (eventBus.Subscribe<BlockPistonRetractEvent>(contract => contract.Cancel()))
    {
        var cancelledPistonRetract = new BedrockEvent
        {
            Kind = BedrockEventKind.BlockPistonRetract,
            World = "Overworld",
            BlockType = "minecraft:sticky_piston",
        };
        eventBridge.Emit(cancelledPistonRetract);
        Check("a cancelled block piston retract is written back", cancelledPistonRetract.Cancelled);
    }
    var bedrockUnknownDirection = new BedrockEvent
    {
        Kind = BedrockEventKind.BlockPistonExtend,
        World = "Overworld",
        BlockType = "minecraft:piston",
        Direction = 99,
    };
    eventBridge.Emit(bedrockUnknownDirection);
    Check(
        "an out-of-range Bedrock piston direction falls back to unknown",
        eventBus.Published.OfType<BlockPistonExtendEvent>().Last().Direction == BlockFace.Unknown
    );
    var bedrockLeavesDecayEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.LeavesDecay,
        World = "Overworld",
        X = -84,
        Y = 101,
        Z = 4,
        BlockType = "minecraft:oak_leaves",
        BlockStates = "{\"persistent_bit\":false,\"update_bit\":true}",
    };
    eventBridge.Emit(bedrockLeavesDecayEvent);
    var bedrockLeavesDecayPublished = eventBus.Published.OfType<LeavesDecayEvent>().Last();
    Check(
        "a leaves decay publishes the block snapshot",
        bedrockLeavesDecayPublished is
        {
            World: "Overworld",
            X: -84,
            Y: 101,
            Z: 4,
            BlockType: "minecraft:oak_leaves",
        }
            && bedrockLeavesDecayPublished.BlockStates.Count == 2
            && bedrockLeavesDecayPublished.BlockStates["persistent_bit"] is false
            && bedrockLeavesDecayPublished.BlockStates["update_bit"] is true
            && bedrockLeavesDecayPublished.BlockStatesJson
                == "{\"persistent_bit\":false,\"update_bit\":true}"
            && !bedrockLeavesDecayEvent.Cancelled
    );
    using (eventBus.Subscribe<LeavesDecayEvent>(contract => contract.Cancel()))
    {
        var cancelledLeavesDecay = new BedrockEvent
        {
            Kind = BedrockEventKind.LeavesDecay,
            World = "Overworld",
            BlockType = "minecraft:oak_leaves",
        };
        eventBridge.Emit(cancelledLeavesDecay);
        Check("a cancelled leaves decay is written back", cancelledLeavesDecay.Cancelled);
    }
    var bedrockChunkLoadEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.ChunkLoad,
        World = "Overworld",
        X = 100,
        Z = 200,
    };
    eventBridge.Emit(bedrockChunkLoadEvent);
    var bedrockChunkLoadPublished = eventBus.Published.OfType<ChunkLoadEvent>().Last();
    Check(
        "a chunk load publishes the chunk coordinates",
        bedrockChunkLoadPublished is { World: "Overworld", ChunkX: 100, ChunkZ: 200 }
            && !bedrockChunkLoadEvent.Cancelled
    );
    var bedrockChunkUnloadEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.ChunkUnload,
        World = "Overworld",
        X = 200,
        Z = -300,
    };
    eventBridge.Emit(bedrockChunkUnloadEvent);
    var bedrockChunkUnloadPublished = eventBus.Published.OfType<ChunkUnloadEvent>().Last();
    Check(
        "a chunk unload publishes the chunk coordinates",
        bedrockChunkUnloadPublished is { World: "Overworld", ChunkX: 200, ChunkZ: -300 }
            && !bedrockChunkUnloadEvent.Cancelled
    );
    var bedrockWeatherEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.WeatherChange,
        World = "Overworld",
        State = 1,
    };
    eventBridge.Emit(bedrockWeatherEvent);
    var bedrockWeatherPublished = eventBus.Published.OfType<WeatherChangeEvent>().Last();
    Check(
        "a weather change publishes the target state",
        bedrockWeatherPublished is { World: "Overworld", ToWeatherState: true }
            && !bedrockWeatherEvent.Cancelled
    );
    using (eventBus.Subscribe<WeatherChangeEvent>(contract => contract.Cancel()))
    {
        var cancelledWeather = new BedrockEvent
        {
            Kind = BedrockEventKind.WeatherChange,
            World = "Overworld",
            State = 0,
        };
        eventBridge.Emit(cancelledWeather);
        Check(
            "a cancelled weather change is written back",
            cancelledWeather.Cancelled
                && !eventBus.Published.OfType<WeatherChangeEvent>().Last().ToWeatherState
        );
    }
    var bedrockThunderEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.ThunderChange,
        World = "Overworld",
        State = 1,
    };
    eventBridge.Emit(bedrockThunderEvent);
    var bedrockThunderPublished = eventBus.Published.OfType<ThunderChangeEvent>().Last();
    Check(
        "a thunder change publishes the target state",
        bedrockThunderPublished is { World: "Overworld", ToThunderState: true }
            && !bedrockThunderEvent.Cancelled
    );
    using (eventBus.Subscribe<ThunderChangeEvent>(contract => contract.Cancel()))
    {
        var cancelledThunder = new BedrockEvent
        {
            Kind = BedrockEventKind.ThunderChange,
            World = "Overworld",
            State = 1,
        };
        eventBridge.Emit(cancelledThunder);
        Check("a cancelled thunder change is written back", cancelledThunder.Cancelled);
    }
    var bedrockServerCommandEvent = new BedrockEvent
    {
        Kind = BedrockEventKind.ServerCommand,
        Name = "Server",
        Command = "setblock 1 2 3 stone",
        RewriteCapacity = 64,
    };
    eventBridge.Emit(bedrockServerCommandEvent);
    var bedrockServerCommandPublished = eventBus.Published.OfType<ServerCommandEvent>().Last();
    Check(
        "a server command publishes the console sender and command",
        bedrockServerCommandPublished is
        {
            SenderName: "Server",
            Command: "setblock 1 2 3 stone",
        }
            && !bedrockServerCommandEvent.Cancelled
            && bedrockServerCommandEvent.RewrittenCommand is null
    );
    using (
        eventBus.Subscribe<ServerCommandEvent>(contract =>
            contract.Command = "setblock 1 2 3 gold_block"
        )
    )
    {
        var rewrittenServerCommand = new BedrockEvent
        {
            Kind = BedrockEventKind.ServerCommand,
            Name = "Server",
            Command = "setblock 1 2 3 stone",
            RewriteCapacity = 64,
        };
        eventBridge.Emit(rewrittenServerCommand);
        Check(
            "a server command rewrite is staged",
            rewrittenServerCommand.RewrittenCommand == "setblock 1 2 3 gold_block"
                && !rewrittenServerCommand.Cancelled
        );
    }
    using (eventBus.Subscribe<ServerCommandEvent>(contract => contract.Cancel()))
    {
        var cancelledServerCommand = new BedrockEvent
        {
            Kind = BedrockEventKind.ServerCommand,
            Name = "Server",
            Command = "setblock 1 2 3 stone",
            RewriteCapacity = 64,
        };
        eventBridge.Emit(cancelledServerCommand);
        Check(
            "a cancelled server command is written back",
            cancelledServerCommand.Cancelled && cancelledServerCommand.RewrittenCommand is null
        );
    }
    var bedrockServerLoadEvent = new BedrockEvent { Kind = BedrockEventKind.ServerLoad };
    eventBridge.Emit(bedrockServerLoadEvent);
    var bedrockServerLoadPublished = eventBus.Published.OfType<ServerLoadEvent>().Last();
    Check(
        "a server load publishes startup",
        bedrockServerLoadPublished.LoadType == ServerLoadType.Startup
    );

    // A throwing subscriber does not stop the others (the bus contract isolates handlers).
    var joinedAfterThrow = 0;
    var throwingJoin = eventBus.Subscribe<PlayerJoinEvent>(_ =>
        throw new InvalidOperationException("boom")
    );
    var countingJoin = eventBus.Subscribe<PlayerJoinEvent>(_ => joinedAfterThrow++);
    eventBridge.Emit(
        new BedrockEvent
        {
            Kind = BedrockEventKind.Join,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
        }
    );
    Check(
        "a throwing subscriber does not stop the rest",
        joinedAfterThrow == 1 && eventBus.Errors.Contains("boom")
    );
    throwingJoin.Dispose();
    countingJoin.Dispose();

    // Stop detaches once and late callbacks are ignored.
    var stoppedSink = eventBridge.LastSink;
    bedrockEvent.Stop();
    bedrockEvent.Stop();
    Check(
        "stopping detaches the event hooks once",
        eventBridge.DetachCount == 1 && eventBridge.Sink is null
    );
    var publishedBefore = eventBus.Published.Count;
    eventBridge.Emit(
        new BedrockEvent
        {
            Kind = BedrockEventKind.Join,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
        }
    );
    stoppedSink!(
        new BedrockEvent
        {
            Kind = BedrockEventKind.Join,
            Player = 0x5000,
            Name = "Alex",
            Xuid = "1",
        }
    );
    Check("a callback after stop is ignored", eventBus.Published.Count == publishedBefore);

    // A failed attach leaves the capability unavailable.
    EventExtension.ResetAvailability();
    Check("the availability seam clears the flag", !EventExtension.IsAvailable);
    var refusingEventBridge = new FakeEventBridge { AttachResult = -1, LastErrorText = "hook refused" };
    var refusingEvent = new BedrockEventService(refusingEventBridge, eventBus, eventLogs.Add);
    var refusedMessage = string.Empty;
    try
    {
        refusingEvent.Start();
    }
    catch (InvalidOperationException exception)
    {
        refusedMessage = exception.Message;
    }

    Check(
        "a failed event attach surfaces the shim error",
        refusedMessage.Contains("hook refused", StringComparison.Ordinal)
    );
    Check("a failed event attach leaves the capability unavailable", !EventExtension.IsAvailable);
}

// LeviLamina event mapping: the adapter reports the same world and damage-type strings as the
// Endstone carrier for the shared native values.
{
    Check(
        "LL world maps the vanilla dimensions",
        LeviLaminaEventMapping.WorldName(0) == "Overworld"
            && LeviLaminaEventMapping.WorldName(1) == "Nether"
            && LeviLaminaEventMapping.WorldName(2) == "TheEnd"
    );
    Check("LL world keeps an unknown dimension id", LeviLaminaEventMapping.WorldName(7) == "7");
    Check(
        "LL damage causes map to snake_case",
        LeviLaminaEventMapping.DamageTypeName(-1) == "none"
            && LeviLaminaEventMapping.DamageTypeName(2) == "entity_attack"
            && LeviLaminaEventMapping.DamageTypeName(7) == "fire_tick"
            && LeviLaminaEventMapping.DamageTypeName(13) == "self_destruct"
            && LeviLaminaEventMapping.DamageTypeName(34) == "mace_smash"
            && LeviLaminaEventMapping.DamageTypeName(35) == "all"
    );
    var unmappedCauses = 0;
    for (var cause = -1; cause <= 35; cause++)
    {
        if (LeviLaminaEventMapping.DamageTypeName(cause).Length == 0)
        {
            unmappedCauses++;
        }
    }

    Check("LL maps every defined damage cause", unmappedCauses == 0);
    Check(
        "LL damage cause keeps unknown values empty",
        LeviLaminaEventMapping.DamageTypeName(99) == string.Empty
    );
    Check(
        "LL actor types map to canonical entity identifiers",
        LeviLaminaEventMapping.ActorTypeName(319) == "minecraft:player"
            && LeviLaminaEventMapping.ActorTypeName(199456) == "minecraft:zombie"
            && LeviLaminaEventMapping.ActorTypeName(2858) == "minecraft:magma_cube"
            && LeviLaminaEventMapping.ActorTypeName(12582992) == "minecraft:arrow"
            && LeviLaminaEventMapping.ActorTypeName(4194445)
                == "minecraft:breeze_wind_charge_projectile"
    );
    var abstractActorTypes = new HashSet<int>
    {
        1, // Undefined
        255, // TypeMask
        256, // Mob
        768, // PathfinderMob
        2816, // Monster
        4864, // Animal
        21248, // TamableAnimal
        8960, // WaterAnimal
        33024, // Ambient
        65792, // Undead
        68352, // UndeadMonster
        199424, // ZombieMonster
        264960, // Arthropod
        1116928, // SkeletonMonster
        2118400, // EquineAnimal
        4194304, // Projectile
        8388608, // AbstractArrow
        16777984, // VillagerBase
    };
    var unmappedActorTypes = 0;
    foreach (var actorType in Enum.GetValues<Hosihikari.Binding.LeviLamina.Interop.ActorType>())
    {
        var mapped = LeviLaminaEventMapping.ActorTypeName((int)actorType);
        if (abstractActorTypes.Contains((int)actorType) ? mapped.Length != 0 : mapped.Length == 0)
        {
            unmappedActorTypes++;
        }
    }

    Check("LL maps every concrete actor type", unmappedActorTypes == 0);
    Check(
        "LL actor type keeps category and unknown values empty",
        LeviLaminaEventMapping.ActorTypeName(256) == string.Empty
            && LeviLaminaEventMapping.ActorTypeName(999999) == string.Empty
    );
}

// Endstone container transactions: native record layout, decoding and contract publication.
{
    Check(
        "the Endstone container record is 160 bytes",
        Marshal.SizeOf<NativeContainerEvent>() == 160
    );
    Check(
        "the Endstone container fields keep their offsets",
        Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.Player)).ToInt32() == 8
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.PlayerName)).ToInt32() == 16
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.PlayerXuid)).ToInt32() == 32
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.World)).ToInt32() == 48
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.ItemType)).ToInt32() == 64
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.ContainerId)).ToInt32() == 80
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.ContainerType)).ToInt32() == 84
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.X)).ToInt32() == 88
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.Y)).ToInt32() == 92
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.Z)).ToInt32() == 96
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.HasBlock)).ToInt32() == 100
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.Amount)).ToInt32() == 104
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.Action)).ToInt32() == 108
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.Slot)).ToInt32() == 112
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.PlayerSlot)).ToInt32() == 116
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.ItemData)).ToInt32() == 120
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.DisplayName)).ToInt32() == 128
            && Marshal.OffsetOf<NativeContainerEvent>(nameof(NativeContainerEvent.Lore)).ToInt32() == 144
    );

    var containerNameBytes = System.Text.Encoding.UTF8.GetBytes("Alex");
    var containerXuidBytes = System.Text.Encoding.UTF8.GetBytes("12345");
    var containerWorldBytes = System.Text.Encoding.UTF8.GetBytes("Overworld");
    var containerItemBytes = System.Text.Encoding.UTF8.GetBytes("minecraft:stone");
    unsafe
    {
        fixed (byte* namePointer = containerNameBytes)
        fixed (byte* xuidPointer = containerXuidBytes)
        fixed (byte* worldPointer = containerWorldBytes)
        fixed (byte* itemPointer = containerItemBytes)
        {
            var nativeContainerEvent = new NativeContainerEvent
            {
                Size = (uint)sizeof(NativeContainerEvent),
                Version = 2,
                Player = 0x7000,
                PlayerName = new NativeContainerStringView
                {
                    Data = (nint)namePointer,
                    Size = (nuint)containerNameBytes.Length,
                },
                PlayerXuid = new NativeContainerStringView
                {
                    Data = (nint)xuidPointer,
                    Size = (nuint)containerXuidBytes.Length,
                },
                World = new NativeContainerStringView
                {
                    Data = (nint)worldPointer,
                    Size = (nuint)containerWorldBytes.Length,
                },
                ItemType = new NativeContainerStringView
                {
                    Data = (nint)itemPointer,
                    Size = (nuint)containerItemBytes.Length,
                },
                ContainerId = 6,
                ContainerType = 8,
                X = 10,
                Y = 64,
                Z = -3,
                HasBlock = 1,
                Amount = 5,
                Action = 1,
                Slot = 4,
            };
            var decodedContainer = EndstoneContainerBridge.Decode(nativeContainerEvent);
            Check(
                "the Endstone container record decodes its native layout",
                decodedContainer.Player == 0x7000
                    && decodedContainer.PlayerName == "Alex"
                    && decodedContainer.PlayerXuid == "12345"
                    && decodedContainer.World == "Overworld"
                    && decodedContainer.ItemType == "minecraft:stone"
                    && decodedContainer is
                    {
                        ContainerId: 6,
                        ContainerType: 8,
                        X: 10,
                        Y: 64,
                        Z: -3,
                        Amount: 5,
                        Action: 1,
                        Slot: 4,
                    }
                    && decodedContainer.HasBlock
                    && decodedContainer.PlayerSlot == -1
                    && ReferenceEquals(decodedContainer.Meta, ItemMetaSnapshot.Empty)
            );
        }
    }

    var containerDisplayNameBytes = System.Text.Encoding.UTF8.GetBytes("Lucky Blade");
    var containerLoreBytes = System.Text.Encoding.UTF8.GetBytes("[\"Line one\",\"Line two\"]");
    var containerBadLoreBytes = System.Text.Encoding.UTF8.GetBytes("not json");
    unsafe
    {
        fixed (byte* displayNamePointer = containerDisplayNameBytes)
        fixed (byte* lorePointer = containerLoreBytes)
        fixed (byte* badLorePointer = containerBadLoreBytes)
        {
            var nativeContainerV3 = new NativeContainerEvent
            {
                Size = (uint)sizeof(NativeContainerEvent),
                Version = 3,
                Player = 0x7000,
                PlayerSlot = 21,
                ItemData = 9,
                Slot = 4,
                DisplayName = new NativeContainerStringView
                {
                    Data = (nint)displayNamePointer,
                    Size = (nuint)containerDisplayNameBytes.Length,
                },
                Lore = new NativeContainerStringView
                {
                    Data = (nint)lorePointer,
                    Size = (nuint)containerLoreBytes.Length,
                },
            };
            var decodedContainerV3 = EndstoneContainerBridge.Decode(nativeContainerV3);
            Check(
                "the Endstone container v3 record decodes the player slot and item meta",
                decodedContainerV3.PlayerSlot == 21
                    && decodedContainerV3.Meta is { Data: 9, DisplayName: "Lucky Blade" }
                    && decodedContainerV3.Meta.Lore is ["Line one", "Line two"]
            );
            nativeContainerV3.Lore = new NativeContainerStringView
            {
                Data = (nint)badLorePointer,
                Size = (nuint)containerBadLoreBytes.Length,
            };
            Check(
                "a malformed Endstone container lore falls back to empty",
                EndstoneContainerBridge.Decode(nativeContainerV3).Meta.Lore.Count == 0
            );
        }
    }

    Check(
        "the Endstone container transaction record is 104 bytes",
        Marshal.SizeOf<NativeContainerTransactionEvent>() == 104
    );
    Check(
        "the Endstone container transaction change is 80 bytes",
        Marshal.SizeOf<NativeContainerChange>() == 80
    );
    Check(
        "the Endstone container transaction fields keep their offsets",
        Marshal.OffsetOf<NativeContainerTransactionEvent>(
                nameof(NativeContainerTransactionEvent.Player)
            )
            .ToInt32() == 8
            && Marshal.OffsetOf<NativeContainerTransactionEvent>(
                nameof(NativeContainerTransactionEvent.PlayerName)
            )
                .ToInt32() == 16
            && Marshal.OffsetOf<NativeContainerTransactionEvent>(
                nameof(NativeContainerTransactionEvent.X)
            )
                .ToInt32() == 64
            && Marshal.OffsetOf<NativeContainerTransactionEvent>(
                nameof(NativeContainerTransactionEvent.HasBlock)
            )
                .ToInt32() == 76
            && Marshal.OffsetOf<NativeContainerTransactionEvent>(
                nameof(NativeContainerTransactionEvent.ContainerId)
            )
                .ToInt32() == 80
            && Marshal.OffsetOf<NativeContainerTransactionEvent>(
                nameof(NativeContainerTransactionEvent.ChangeCount)
            )
                .ToInt32() == 88
            && Marshal.OffsetOf<NativeContainerTransactionEvent>(
                nameof(NativeContainerTransactionEvent.Cancel)
            )
                .ToInt32() == 92
            && Marshal.OffsetOf<NativeContainerTransactionEvent>(
                nameof(NativeContainerTransactionEvent.Changes)
            )
                .ToInt32() == 96
            && Marshal.OffsetOf<NativeContainerChange>(nameof(NativeContainerChange.Slot))
                .ToInt32() == 0
            && Marshal.OffsetOf<NativeContainerChange>(nameof(NativeContainerChange.WriteAmount))
                .ToInt32() == 20
            && Marshal.OffsetOf<NativeContainerChange>(nameof(NativeContainerChange.ItemType))
                .ToInt32() == 32
            && Marshal.OffsetOf<NativeContainerChange>(nameof(NativeContainerChange.Lore))
                .ToInt32() == 64
    );

    var txnNameBytes = System.Text.Encoding.UTF8.GetBytes("Alex");
    var txnXuidBytes = System.Text.Encoding.UTF8.GetBytes("12345");
    var txnWorldBytes = System.Text.Encoding.UTF8.GetBytes("Overworld");
    var txnItemBytes = System.Text.Encoding.UTF8.GetBytes("minecraft:stone");
    var txnDisplayBytes = System.Text.Encoding.UTF8.GetBytes("Smoke Gem");
    var txnLoreBytes = System.Text.Encoding.UTF8.GetBytes("[\"Line one\"]");
    unsafe
    {
        fixed (byte* namePointer = txnNameBytes)
        fixed (byte* xuidPointer = txnXuidBytes)
        fixed (byte* worldPointer = txnWorldBytes)
        fixed (byte* itemPointer = txnItemBytes)
        fixed (byte* displayPointer = txnDisplayBytes)
        fixed (byte* lorePointer = txnLoreBytes)
        {
            var nativeChanges = new NativeContainerChange[1];
            nativeChanges[0] = new NativeContainerChange
            {
                Slot = 5,
                PlayerSlot = 21,
                Amount = 3,
                Action = 0,
                ItemData = 9,
                WriteAmount = 3,
                ItemType = new NativeContainerStringView
                {
                    Data = (nint)itemPointer,
                    Size = (nuint)txnItemBytes.Length,
                },
                DisplayName = new NativeContainerStringView
                {
                    Data = (nint)displayPointer,
                    Size = (nuint)txnDisplayBytes.Length,
                },
                Lore = new NativeContainerStringView
                {
                    Data = (nint)lorePointer,
                    Size = (nuint)txnLoreBytes.Length,
                },
            };
            fixed (NativeContainerChange* changesPointer = nativeChanges)
            {
                var nativeTxn = new NativeContainerTransactionEvent
                {
                    Size = (uint)Marshal.SizeOf<NativeContainerTransactionEvent>(),
                    Version = 4,
                    Player = 0x7000,
                    PlayerName = new NativeContainerStringView
                    {
                        Data = (nint)namePointer,
                        Size = (nuint)txnNameBytes.Length,
                    },
                    PlayerXuid = new NativeContainerStringView
                    {
                        Data = (nint)xuidPointer,
                        Size = (nuint)txnXuidBytes.Length,
                    },
                    World = new NativeContainerStringView
                    {
                        Data = (nint)worldPointer,
                        Size = (nuint)txnWorldBytes.Length,
                    },
                    X = 1,
                    Y = 64,
                    Z = 2,
                    HasBlock = 1,
                    ContainerId = 6,
                    ContainerType = 0,
                    ChangeCount = 1,
                    Changes = (nint)changesPointer,
                };
                var decodedTxn = EndstoneContainerBridge.DecodeTransaction(nativeTxn);
                Check(
                    "the Endstone container transaction v4 record decodes its header and changes",
                    decodedTxn.Player == 0x7000
                        && decodedTxn.PlayerName == "Alex"
                        && decodedTxn.PlayerXuid == "12345"
                        && decodedTxn.World == "Overworld"
                        && decodedTxn is
                        {
                            X: 1,
                            Y: 64,
                            Z: 2,
                            ContainerId: 6,
                            ContainerType: 0,
                        }
                        && decodedTxn.HasBlock
                        && decodedTxn.Changes.Count == 1
                        && decodedTxn.Changes[0] is
                        {
                            ItemType: "minecraft:stone",
                            Amount: 3,
                            Action: 0,
                            Slot: 5,
                            PlayerSlot: 21,
                            WriteAmount: 3,
                        }
                        && decodedTxn.Changes[0].Meta is { Data: 9, DisplayName: "Smoke Gem" }
                        && decodedTxn.Changes[0].Meta.Lore is ["Line one"]
                );
                decodedTxn.Cancel = true;
                decodedTxn.Changes[0].WriteAmount = 7;
                var txnPointer = stackalloc NativeContainerTransactionEvent[1];
                txnPointer[0] = nativeTxn;
                EndstoneContainerBridge.WriteTransactionDecision(txnPointer, decodedTxn);
                Check(
                    "a container transaction decision writes cancel and write amounts back",
                    txnPointer[0].Cancel == 1
                        && nativeChanges[0].WriteAmount == 7
                        && nativeChanges[0].Amount == 3
                );
            }
        }
    }

    var containerBus = new FakeEventBus();
    var containerBridge = new FakeEndstoneContainerBridge();
    var containerLogs = new List<string>();
    var containerLookup = (World: string.Empty, X: 0, Y: 0, Z: 0);
    var containerLookupCalls = 0;
    var containerService = new EndstoneContainerService(
        containerBridge,
        containerBus,
        (name, xuid) => new NamedPlayerView(name, xuid),
        (world, x, y, z) =>
        {
            containerLookupCalls++;
            containerLookup = (world, x, y, z);
            return "minecraft:chest";
        },
        containerLogs.Add
    );
    containerService.Start();
    Check("the Endstone container service attaches its bridge", containerBridge.AttachCount == 1);

    containerBridge.Emit(
        new EndstoneContainerRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            ItemType = "minecraft:stone",
            ContainerId = 6,
            ContainerType = 0,
            X = 1,
            Y = 64,
            Z = 2,
            HasBlock = true,
            Amount = 3,
            Action = 0,
            Slot = 5,
        }
    );
    var endstoneContainerAdded = containerBus.Published.OfType<ContainerTransactionEvent>().Last();
    Check(
        "an Endstone container add publishes the contract",
        endstoneContainerAdded.Player.Name == "Alex"
            && endstoneContainerAdded.Player.Xuid == "12345"
            && endstoneContainerAdded.World == "Overworld"
            && endstoneContainerAdded is
            {
                X: 1,
                Y: 64,
                Z: 2,
                ItemType: "minecraft:stone",
                Amount: 3,
                ContainerType: "minecraft:chest",
                Slot: 5,
            }
            && endstoneContainerAdded.Action == ContainerTransactionAction.Added
            && containerLookup == ("Overworld", 1, 64, 2)
    );

    containerBridge.Emit(
        new EndstoneContainerRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            ItemType = "minecraft:diamond_sword",
            ContainerId = 6,
            ContainerType = 0,
            X = 1,
            Y = 64,
            Z = 2,
            HasBlock = true,
            Amount = 1,
            Action = 0,
            Slot = 4,
            PlayerSlot = 21,
            Meta = itemMeta,
        }
    );
    var endstoneContainerPaired = containerBus.Published.OfType<ContainerTransactionEvent>().Last();
    Check(
        "an Endstone container v3 record publishes the paired player slot and item meta",
        endstoneContainerPaired.PlayerSlot == 21
            && ReferenceEquals(endstoneContainerPaired.Meta, itemMeta)
    );

    containerBridge.Emit(
        new EndstoneContainerRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Nether",
            ItemType = "minecraft:dirt",
            ContainerId = 8,
            ContainerType = 8,
            X = 9,
            Y = 65,
            Z = 8,
            HasBlock = true,
            Amount = 2,
            Action = 1,
            Slot = 0,
        }
    );
    var endstoneContainerRemoved = containerBus.Published.OfType<ContainerTransactionEvent>().Last();
    Check(
        "an Endstone container remove publishes the contract",
        endstoneContainerRemoved.Action == ContainerTransactionAction.Removed
            && endstoneContainerRemoved.World == "Nether"
            && endstoneContainerRemoved is
            {
                X: 9,
                Y: 65,
                Z: 8,
                ItemType: "minecraft:dirt",
                Amount: 2,
                ContainerType: "minecraft:chest",
                Slot: 0,
            }
            && containerLookup == ("Nether", 9, 65, 8)
    );

    containerLookupCalls = 0;
    containerLookup = default;
    containerBridge.Emit(
        new EndstoneContainerRecord
        {
            PlayerName = "Bob",
            PlayerXuid = "",
            World = "TheEnd",
            ItemType = "minecraft:ender_pearl",
            X = 30,
            Y = 31,
            Z = 32,
            HasBlock = false,
            Amount = 1,
            Action = 0,
        }
    );
    var containerNoBlock = containerBus.Published.OfType<ContainerTransactionEvent>().Last();
    Check(
        "an Endstone container event without a block uses zero coordinates",
        containerNoBlock.Player.Name == "Bob"
            && containerNoBlock is { X: 0, Y: 0, Z: 0, ContainerType: "", Slot: -1, PlayerSlot: -1 }
            && ReferenceEquals(containerNoBlock.Meta, ItemMetaSnapshot.Empty)
            && containerNoBlock.World == "TheEnd"
            && containerLookupCalls == 0
    );

    var containerCount = containerBus.Published.Count;
    containerBridge.Emit(
        new EndstoneContainerRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            ItemType = "minecraft:stone",
            HasBlock = true,
            Amount = 1,
            Action = 7,
        }
    );
    Check(
        "an unknown Endstone container action is ignored and logged",
        containerBus.Published.Count == containerCount
            && containerLogs.Any(line => line.Contains("unknown action 7", StringComparison.Ordinal))
    );

    var initialAmounts = new List<int>();
    var changingSub = containerBus.Subscribe<ContainerTransactionChangingEvent>(evt =>
    {
        initialAmounts.Add(evt.Changes[0].Amount);
        evt.Changes[0].Amount = 5;
    });
    var changingRecord = new EndstoneContainerTransactionRecord
    {
        PlayerName = "Alex",
        PlayerXuid = "12345",
        World = "Overworld",
        ContainerId = 6,
        ContainerType = 0,
        X = 1,
        Y = 64,
        Z = 2,
        HasBlock = true,
        Changes =
        [
            new EndstoneContainerChangeRecord
            {
                ItemType = "minecraft:stone",
                Amount = 3,
                Action = 0,
                Slot = 5,
                PlayerSlot = 21,
                Meta = itemMeta,
                WriteAmount = 3,
            },
        ],
    };
    containerBridge.EmitTransaction(changingRecord);
    var changingEvent = containerBus.Published.OfType<ContainerTransactionChangingEvent>().Last();
    Check(
        "an Endstone container transaction publishes a changing event before execution",
        initialAmounts is [3]
            && changingEvent.Player.Name == "Alex"
            && changingEvent.Player.Xuid == "12345"
            && changingEvent.World == "Overworld"
            && changingEvent is { X: 1, Y: 64, Z: 2, ContainerType: "minecraft:chest" }
            && changingEvent.Changes.Count == 1
            && changingEvent.Changes[0] is
            {
                ItemType: "minecraft:stone",
                Action: ContainerTransactionAction.Added,
                Slot: 5,
                PlayerSlot: 21,
            }
            && ReferenceEquals(changingEvent.Changes[0].Meta, itemMeta)
    );
    Check(
        "a changing handler writes its amount back to the shim record",
        !changingRecord.Cancel
            && changingEvent.Changes[0].Amount == 5
            && changingRecord.Changes[0].Amount == 3
            && changingRecord.Changes[0].WriteAmount == 5
    );
    changingSub.Dispose();

    var cancellingSub = containerBus.Subscribe<ContainerTransactionChangingEvent>(
        evt => evt.Cancel()
    );
    var cancelledRecord = new EndstoneContainerTransactionRecord
    {
        PlayerName = "Alex",
        PlayerXuid = "12345",
        World = "Overworld",
        X = 1,
        Y = 64,
        Z = 2,
        HasBlock = true,
        Changes =
        [
            new EndstoneContainerChangeRecord
            {
                ItemType = "minecraft:stone",
                Amount = 3,
                Action = 0,
                Slot = 5,
                WriteAmount = 3,
            },
        ],
    };
    containerBridge.EmitTransaction(cancelledRecord);
    var cancelledEvent = containerBus.Published.OfType<ContainerTransactionChangingEvent>().Last();
    Check(
        "a cancelled Endstone container transaction writes its cancel decision back",
        cancelledRecord.Cancel && cancelledEvent.IsCancelled
    );
    cancellingSub.Dispose();

    var mixedRecord = new EndstoneContainerTransactionRecord
    {
        PlayerName = "Alex",
        PlayerXuid = "12345",
        World = "Overworld",
        Changes =
        [
            new EndstoneContainerChangeRecord
            {
                ItemType = "minecraft:stone",
                Amount = 1,
                Action = 9,
                Slot = 0,
                WriteAmount = 1,
            },
            new EndstoneContainerChangeRecord
            {
                ItemType = "minecraft:dirt",
                Amount = 2,
                Action = 1,
                Slot = 1,
                WriteAmount = 2,
            },
        ],
    };
    containerBridge.EmitTransaction(mixedRecord);
    var mixedEvent = containerBus.Published.OfType<ContainerTransactionChangingEvent>().Last();
    Check(
        "an unknown pre-execution action is skipped and logged",
        mixedEvent.Changes.Count == 1
            && mixedEvent.Changes[0].ItemType == "minecraft:dirt"
            && mixedRecord.Changes[1].WriteAmount == 2
            && containerLogs.Any(line =>
                line.Contains("change with unknown action 9", StringComparison.Ordinal)
            )
    );
    containerCount = containerBus.Published.Count;
    containerService.Stop();
    Check("the Endstone container service detaches once", containerBridge.DetachCount == 1);
    containerBridge.Emit(
        new EndstoneContainerRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            ItemType = "minecraft:stone",
            HasBlock = true,
            Amount = 1,
            Action = 0,
        }
    );
    Check(
        "a stopped Endstone container service publishes nothing",
        containerBus.Published.Count == containerCount
    );
    containerService.Stop();
    Check("the Endstone container stop is idempotent", containerBridge.DetachCount == 1);

    var refusingContainerBridge = new FakeEndstoneContainerBridge
    {
        AttachResult = -2,
        LastErrorText = "another callback already owns the container bridge",
    };
    var refusingContainerService = new EndstoneContainerService(
        refusingContainerBridge,
        new FakeEventBus(),
        (name, xuid) => new NamedPlayerView(name, xuid),
        (_, _, _, _) => string.Empty,
        _ => { }
    );
    string? refusedContainerMessage = null;
    try
    {
        refusingContainerService.Start();
    }
    catch (InvalidOperationException exception)
    {
        refusedContainerMessage = exception.Message;
    }

    Check(
        "a refused Endstone container attach surfaces the shim error",
        refusedContainerMessage is not null
            && refusedContainerMessage.Contains(
                "another callback already owns the container bridge",
                StringComparison.Ordinal
            )
    );

    var fallbackContainerView = new EndstoneContainerPlayerView("Bob", "");
    Check(
        "the Endstone container fallback view carries the callback identity",
        fallbackContainerView.Name == "Bob"
            && fallbackContainerView.Xuid == ""
            && fallbackContainerView.NativeView is null
            && Throws<NotSupportedException>(() => fallbackContainerView.SendMessage("hi"))
    );
}

// Bedrock container transactions: native layout, decoding, decision write-back and publication.
{
    Check(
        "the Bedrock container record is 160 bytes",
        Marshal.SizeOf<NativeBedrockContainerEvent>() == 160
    );
    Check(
        "the Bedrock container fields keep their offsets",
        Marshal.OffsetOf<NativeBedrockContainerEvent>(nameof(NativeBedrockContainerEvent.Player)).ToInt32() == 8
            && Marshal.OffsetOf<NativeBedrockContainerEvent>(nameof(NativeBedrockContainerEvent.ContainerId)).ToInt32() == 80
            && Marshal.OffsetOf<NativeBedrockContainerEvent>(nameof(NativeBedrockContainerEvent.Slot)).ToInt32() == 112
            && Marshal.OffsetOf<NativeBedrockContainerEvent>(nameof(NativeBedrockContainerEvent.PlayerSlot)).ToInt32() == 116
            && Marshal.OffsetOf<NativeBedrockContainerEvent>(nameof(NativeBedrockContainerEvent.ItemData)).ToInt32() == 120
            && Marshal.OffsetOf<NativeBedrockContainerEvent>(nameof(NativeBedrockContainerEvent.DisplayName)).ToInt32() == 128
            && Marshal.OffsetOf<NativeBedrockContainerEvent>(nameof(NativeBedrockContainerEvent.Lore)).ToInt32() == 144
    );
    Check(
        "the Bedrock container change is 80 bytes",
        Marshal.SizeOf<NativeBedrockContainerChange>() == 80
            && Marshal.OffsetOf<NativeBedrockContainerChange>(nameof(NativeBedrockContainerChange.Slot)).ToInt32() == 0
            && Marshal.OffsetOf<NativeBedrockContainerChange>(nameof(NativeBedrockContainerChange.PlayerSlot)).ToInt32() == 4
            && Marshal.OffsetOf<NativeBedrockContainerChange>(nameof(NativeBedrockContainerChange.Amount)).ToInt32() == 8
            && Marshal.OffsetOf<NativeBedrockContainerChange>(nameof(NativeBedrockContainerChange.Action)).ToInt32() == 12
            && Marshal.OffsetOf<NativeBedrockContainerChange>(nameof(NativeBedrockContainerChange.ItemData)).ToInt32() == 16
            && Marshal.OffsetOf<NativeBedrockContainerChange>(nameof(NativeBedrockContainerChange.WriteAmount)).ToInt32() == 20
            && Marshal.OffsetOf<NativeBedrockContainerChange>(nameof(NativeBedrockContainerChange.ItemType)).ToInt32() == 32
            && Marshal.OffsetOf<NativeBedrockContainerChange>(nameof(NativeBedrockContainerChange.DisplayName)).ToInt32() == 48
            && Marshal.OffsetOf<NativeBedrockContainerChange>(nameof(NativeBedrockContainerChange.Lore)).ToInt32() == 64
    );
    Check(
        "the Bedrock container transaction record is 104 bytes",
        Marshal.SizeOf<NativeBedrockContainerTransactionEvent>() == 104
            && Marshal.OffsetOf<NativeBedrockContainerTransactionEvent>(nameof(NativeBedrockContainerTransactionEvent.Version)).ToInt32() == 4
            && Marshal.OffsetOf<NativeBedrockContainerTransactionEvent>(nameof(NativeBedrockContainerTransactionEvent.Player)).ToInt32() == 8
            && Marshal.OffsetOf<NativeBedrockContainerTransactionEvent>(nameof(NativeBedrockContainerTransactionEvent.PlayerName)).ToInt32() == 16
            && Marshal.OffsetOf<NativeBedrockContainerTransactionEvent>(nameof(NativeBedrockContainerTransactionEvent.World)).ToInt32() == 48
            && Marshal.OffsetOf<NativeBedrockContainerTransactionEvent>(nameof(NativeBedrockContainerTransactionEvent.X)).ToInt32() == 64
            && Marshal.OffsetOf<NativeBedrockContainerTransactionEvent>(nameof(NativeBedrockContainerTransactionEvent.ContainerId)).ToInt32() == 80
            && Marshal.OffsetOf<NativeBedrockContainerTransactionEvent>(nameof(NativeBedrockContainerTransactionEvent.ContainerType)).ToInt32() == 84
            && Marshal.OffsetOf<NativeBedrockContainerTransactionEvent>(nameof(NativeBedrockContainerTransactionEvent.ChangeCount)).ToInt32() == 88
            && Marshal.OffsetOf<NativeBedrockContainerTransactionEvent>(nameof(NativeBedrockContainerTransactionEvent.Cancel)).ToInt32() == 92
            && Marshal.OffsetOf<NativeBedrockContainerTransactionEvent>(nameof(NativeBedrockContainerTransactionEvent.Changes)).ToInt32() == 96
    );

    var bedrockContainerName = System.Text.Encoding.UTF8.GetBytes("Alex");
    var bedrockContainerXuid = System.Text.Encoding.UTF8.GetBytes("12345");
    var bedrockContainerWorld = System.Text.Encoding.UTF8.GetBytes("Overworld");
    var bedrockContainerItem = System.Text.Encoding.UTF8.GetBytes("minecraft:stone");
    var bedrockContainerDisplay = System.Text.Encoding.UTF8.GetBytes("Smoke Gem");
    var bedrockContainerLore = System.Text.Encoding.UTF8.GetBytes("[\"Line one\"]");
    unsafe
    {
        fixed (byte* namePointer = bedrockContainerName)
        fixed (byte* xuidPointer = bedrockContainerXuid)
        fixed (byte* worldPointer = bedrockContainerWorld)
        fixed (byte* itemPointer = bedrockContainerItem)
        fixed (byte* displayPointer = bedrockContainerDisplay)
        fixed (byte* lorePointer = bedrockContainerLore)
        {
            var nativeV3 = new NativeBedrockContainerEvent
            {
                Size = (uint)sizeof(NativeBedrockContainerEvent),
                Version = 3,
                Player = 0x7000,
                PlayerName = new NativeBedrockContainerStringView
                {
                    Data = (nint)namePointer,
                    Size = (nuint)bedrockContainerName.Length,
                },
                PlayerXuid = new NativeBedrockContainerStringView
                {
                    Data = (nint)xuidPointer,
                    Size = (nuint)bedrockContainerXuid.Length,
                },
                World = new NativeBedrockContainerStringView
                {
                    Data = (nint)worldPointer,
                    Size = (nuint)bedrockContainerWorld.Length,
                },
                ItemType = new NativeBedrockContainerStringView
                {
                    Data = (nint)itemPointer,
                    Size = (nuint)bedrockContainerItem.Length,
                },
                ContainerId = 6,
                ContainerType = 8,
                X = 1,
                Y = 64,
                Z = 2,
                HasBlock = 1,
                Amount = 3,
                Action = 0,
                Slot = 4,
                PlayerSlot = 21,
                ItemData = 9,
                DisplayName = new NativeBedrockContainerStringView
                {
                    Data = (nint)displayPointer,
                    Size = (nuint)bedrockContainerDisplay.Length,
                },
                Lore = new NativeBedrockContainerStringView
                {
                    Data = (nint)lorePointer,
                    Size = (nuint)bedrockContainerLore.Length,
                },
            };
            var decodedV3 = BedrockContainerBridge.Decode(nativeV3);
            Check(
                "the Bedrock container v3 record decodes its fields and meta",
                decodedV3.Player == 0x7000
                    && decodedV3.PlayerName == "Alex"
                    && decodedV3.PlayerXuid == "12345"
                    && decodedV3.World == "Overworld"
                    && decodedV3.ItemType == "minecraft:stone"
                    && decodedV3 is
                    {
                        ContainerId: 6,
                        ContainerType: 8,
                        X: 1,
                        Y: 64,
                        Z: 2,
                        Amount: 3,
                        Action: 0,
                        Slot: 4,
                        PlayerSlot: 21,
                    }
                    && decodedV3.HasBlock
                    && decodedV3.Meta is { Data: 9, DisplayName: "Smoke Gem" }
                    && decodedV3.Meta.Lore is ["Line one"]
            );

            var nativeChange = new NativeBedrockContainerChange
            {
                Slot = 5,
                PlayerSlot = 21,
                Amount = 3,
                Action = 0,
                ItemData = 9,
                WriteAmount = 3,
                ItemType = new NativeBedrockContainerStringView
                {
                    Data = (nint)itemPointer,
                    Size = (nuint)bedrockContainerItem.Length,
                },
                DisplayName = new NativeBedrockContainerStringView
                {
                    Data = (nint)displayPointer,
                    Size = (nuint)bedrockContainerDisplay.Length,
                },
                Lore = new NativeBedrockContainerStringView
                {
                    Data = (nint)lorePointer,
                    Size = (nuint)bedrockContainerLore.Length,
                },
            };
            var nativeChanges = new[] { nativeChange };
            fixed (NativeBedrockContainerChange* changesPointer = nativeChanges)
            {
                var nativeTxn = new NativeBedrockContainerTransactionEvent
                {
                    Size = (uint)sizeof(NativeBedrockContainerTransactionEvent),
                    Version = 4,
                    Player = 0x7000,
                    PlayerName = new NativeBedrockContainerStringView
                    {
                        Data = (nint)namePointer,
                        Size = (nuint)bedrockContainerName.Length,
                    },
                    PlayerXuid = new NativeBedrockContainerStringView
                    {
                        Data = (nint)xuidPointer,
                        Size = (nuint)bedrockContainerXuid.Length,
                    },
                    World = new NativeBedrockContainerStringView
                    {
                        Data = (nint)worldPointer,
                        Size = (nuint)bedrockContainerWorld.Length,
                    },
                    X = 1,
                    Y = 64,
                    Z = 2,
                    HasBlock = 1,
                    ContainerId = 6,
                    ContainerType = 0,
                    ChangeCount = 1,
                    Changes = (nint)changesPointer,
                };
                var decodedTxn = BedrockContainerBridge.DecodeTransaction(nativeTxn);
                Check(
                    "the Bedrock container transaction v4 record decodes its header and changes",
                    decodedTxn.Player == 0x7000
                        && decodedTxn.PlayerName == "Alex"
                        && decodedTxn.PlayerXuid == "12345"
                        && decodedTxn.World == "Overworld"
                        && decodedTxn is
                        {
                            X: 1,
                            Y: 64,
                            Z: 2,
                            ContainerId: 6,
                            ContainerType: 0,
                        }
                        && decodedTxn.HasBlock
                        && decodedTxn.Changes.Count == 1
                        && decodedTxn.Changes[0] is
                        {
                            ItemType: "minecraft:stone",
                            Amount: 3,
                            Action: 0,
                            Slot: 5,
                            PlayerSlot: 21,
                            WriteAmount: 3,
                        }
                        && decodedTxn.Changes[0].Meta is { Data: 9, DisplayName: "Smoke Gem" }
                        && decodedTxn.Changes[0].Meta.Lore is ["Line one"]
                );
                decodedTxn.Cancel = true;
                decodedTxn.Changes[0].WriteAmount = 7;
                var txnPointer = stackalloc NativeBedrockContainerTransactionEvent[1];
                txnPointer[0] = nativeTxn;
                BedrockContainerBridge.WriteTransactionDecision(txnPointer, decodedTxn);
                Check(
                    "a Bedrock container transaction decision writes cancel and write amounts back",
                    txnPointer[0].Cancel == 1
                        && nativeChanges[0].WriteAmount == 7
                        && nativeChanges[0].Amount == 3
                );
            }
        }
    }

    var bedrockContainerBus = new FakeEventBus();
    var bedrockContainerBridge = new FakeBedrockContainerBridge();
    var bedrockContainerLogs = new List<string>();
    var bedrockLookup = (Player: (nint)0, X: 0, Y: 0, Z: 0);
    var bedrockLookupCalls = 0;
    var bedrockContainerService = new BedrockContainerService(
        bedrockContainerBridge,
        bedrockContainerBus,
        (player, x, y, z) =>
        {
            bedrockLookupCalls++;
            bedrockLookup = (player, x, y, z);
            return "minecraft:chest";
        },
        bedrockContainerLogs.Add
    );
    bedrockContainerService.Start();
    Check(
        "the Bedrock container service attaches its bridge",
        bedrockContainerBridge.AttachCount == 1
    );
    bedrockContainerBridge.Emit(
        new BedrockContainerRecord
        {
            Player = 0x7000,
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            ItemType = "minecraft:stone",
            ContainerId = 6,
            ContainerType = 0,
            X = 1,
            Y = 64,
            Z = 2,
            HasBlock = true,
            Amount = 3,
            Action = 0,
            Slot = 5,
            PlayerSlot = 21,
            Meta = new ItemMetaSnapshot(9, "Smoke Gem", ["Line one"]),
        }
    );
    var bedrockContainerAdded = bedrockContainerBus.Published.OfType<ContainerTransactionEvent>().Last();
    Check(
        "a Bedrock container add publishes the contract",
        bedrockContainerAdded.Player.Name == "Alex"
            && bedrockContainerAdded.Player.Xuid == "12345"
            && bedrockContainerAdded.World == "Overworld"
            && bedrockContainerAdded is
            {
                X: 1,
                Y: 64,
                Z: 2,
                ItemType: "minecraft:stone",
                Amount: 3,
                ContainerType: "minecraft:chest",
                Slot: 5,
                PlayerSlot: 21,
            }
            && bedrockContainerAdded.Action == ContainerTransactionAction.Added
            && bedrockContainerAdded.Meta is { Data: 9, DisplayName: "Smoke Gem" }
            && bedrockContainerAdded.Meta.Lore is ["Line one"]
            && bedrockLookup == (0x7000, 1, 64, 2)
    );

    var bedrockRecord = new BedrockContainerTransactionRecord
    {
        Player = 0x7000,
        PlayerName = "Alex",
        PlayerXuid = "12345",
        World = "Overworld",
        X = 1,
        Y = 64,
        Z = 2,
        HasBlock = true,
        ContainerId = 6,
        ContainerType = 0,
        Changes =
        [
            new BedrockContainerChangeRecord
            {
                Slot = 5,
                PlayerSlot = 21,
                ItemType = "minecraft:golden_apple",
                Amount = 3,
                Action = 0,
                Meta = new ItemMetaSnapshot(9, "Smoke Gem", ["Line one"]),
                WriteAmount = 3,
            },
            new BedrockContainerChangeRecord
            {
                Slot = 6,
                PlayerSlot = 22,
                ItemType = "minecraft:diamond",
                Amount = 4,
                Action = 1,
                WriteAmount = 4,
            },
        ],
    };
    ContainerTransactionChangingEvent? bedrockChangingEvent = null;
    using (
        bedrockContainerBus.Subscribe<ContainerTransactionChangingEvent>(contract =>
        {
            bedrockChangingEvent = contract;
            contract.Changes[0].Amount = 2;
        })
    )
    {
        bedrockContainerBridge.EmitTransaction(bedrockRecord);
    }

    Check(
        "a Bedrock changing event carries ordered changes and writes the amount back",
        bedrockChangingEvent is not null
            && bedrockChangingEvent.Player.Name == "Alex"
            && bedrockChangingEvent is
            {
                World: "Overworld",
                X: 1,
                Y: 64,
                Z: 2,
                ContainerType: "minecraft:chest",
            }
            && bedrockChangingEvent.Changes.Count == 2
            && bedrockChangingEvent.Changes[0] is
            {
                ItemType: "minecraft:golden_apple",
                Amount: 2,
                Action: ContainerTransactionAction.Added,
                Slot: 5,
                PlayerSlot: 21,
            }
            && bedrockChangingEvent.Changes[1] is
            {
                ItemType: "minecraft:diamond",
                Amount: 4,
                Action: ContainerTransactionAction.Removed,
                Slot: 6,
                PlayerSlot: 22,
            }
            && bedrockChangingEvent.Changes[0].Meta is { Data: 9, DisplayName: "Smoke Gem" }
            && !bedrockRecord.Cancel
            && bedrockRecord.Changes[0].WriteAmount == 2
            && bedrockRecord.Changes[1].WriteAmount == 4
    );

    var cancelledBedrockRecord = new BedrockContainerTransactionRecord
    {
        Player = 0x7000,
        PlayerName = "Alex",
        PlayerXuid = "12345",
        World = "Overworld",
        HasBlock = true,
        Changes =
        [
            new BedrockContainerChangeRecord
            {
                Slot = 5,
                PlayerSlot = 21,
                ItemType = "minecraft:golden_apple",
                Amount = 3,
                Action = 0,
                WriteAmount = 3,
            },
        ],
    };
    using (
        bedrockContainerBus.Subscribe<ContainerTransactionChangingEvent>(contract => contract.Cancel())
    )
    {
        bedrockContainerBridge.EmitTransaction(cancelledBedrockRecord);
    }

    Check("a cancelled Bedrock transaction writes cancel back", cancelledBedrockRecord.Cancel);

    var mixedBedrockRecord = new BedrockContainerTransactionRecord
    {
        Player = 0x7000,
        PlayerName = "Alex",
        PlayerXuid = "12345",
        World = "Overworld",
        Changes =
        [
            new BedrockContainerChangeRecord
            {
                Slot = 1,
                PlayerSlot = 20,
                ItemType = "minecraft:dirt",
                Amount = 2,
                Action = 1,
                WriteAmount = 2,
            },
            new BedrockContainerChangeRecord
            {
                Slot = 2,
                PlayerSlot = 21,
                ItemType = "minecraft:dirt",
                Amount = 2,
                Action = 9,
                WriteAmount = 2,
            },
        ],
    };
    bedrockContainerBridge.EmitTransaction(mixedBedrockRecord);
    var mixedBedrockEvent = bedrockContainerBus.Published.OfType<ContainerTransactionChangingEvent>().Last();
    Check(
        "an unknown Bedrock pre-execution action is skipped and logged",
        mixedBedrockEvent.Changes.Count == 1
            && mixedBedrockEvent.Changes[0].ItemType == "minecraft:dirt"
            && mixedBedrockRecord.Changes[1].WriteAmount == 2
            && bedrockContainerLogs.Any(line =>
                line.Contains("change with unknown action 9", StringComparison.Ordinal)
            )
    );

    var removedBedrockRecord = new BedrockContainerRecord
    {
        PlayerName = "Bob",
        PlayerXuid = "",
        World = "Nether",
        ItemType = "minecraft:quartz",
        X = 99,
        Y = 88,
        Z = 77,
        HasBlock = false,
        Amount = 2,
        Action = 1,
        Slot = 3,
    };
    bedrockLookupCalls = 0;
    bedrockContainerBridge.Emit(removedBedrockRecord);
    var removedBedrockEvent = bedrockContainerBus.Published.OfType<ContainerTransactionEvent>().Last();
    Check(
        "a Bedrock container without a block normalizes its coordinates and type",
        removedBedrockEvent is
        {
            World: "Nether",
            X: 0,
            Y: 0,
            Z: 0,
            ContainerType: "",
            ItemType: "minecraft:quartz",
            Amount: 2,
            Action: ContainerTransactionAction.Removed,
        }
        && removedBedrockEvent.Player.Name == "Bob"
        && bedrockLookupCalls == 0
    );

    var throwingBedrockBridge = new FakeBedrockContainerBridge();
    var throwingBedrockBus = new FakeEventBus();
    var throwingBedrockService = new BedrockContainerService(
        throwingBedrockBridge,
        throwingBedrockBus,
        (_, _, _, _) => throw new InvalidOperationException("lookup"),
        _ => { }
    );
    throwingBedrockService.Start();
    throwingBedrockBridge.Emit(
        new BedrockContainerRecord
        {
            PlayerName = "Alex",
            World = "Overworld",
            ItemType = "minecraft:stone",
            X = 1,
            Y = 2,
            Z = 3,
            HasBlock = true,
            Amount = 1,
            Action = 0,
        }
    );
    var throwingBedrockEvent = throwingBedrockBus.Published.OfType<ContainerTransactionEvent>().Last();
    Check(
        "a throwing Bedrock container type lookup still publishes an empty type",
        throwingBedrockEvent is { ContainerType: "", X: 1, Y: 2, Z: 3 }
    );
    throwingBedrockService.Stop();

    var throwingChangingBridge = new FakeBedrockContainerBridge();
    var throwingChangingBus = new FakeEventBus();
    var throwingChangingService = new BedrockContainerService(
        throwingChangingBridge,
        throwingChangingBus,
        (_, _, _, _) => "minecraft:chest",
        _ => { }
    );
    throwingChangingService.Start();
    using (
        throwingChangingBus.Subscribe<ContainerTransactionChangingEvent>(_ =>
            throw new InvalidOperationException("boom")
        )
    )
    {
        var throwingChangingRecord = new BedrockContainerTransactionRecord
        {
            PlayerName = "Alex",
            World = "Overworld",
            HasBlock = true,
            Changes =
            [
                new BedrockContainerChangeRecord
                {
                    Slot = 1,
                    PlayerSlot = 2,
                    ItemType = "minecraft:stone",
                    Amount = 2,
                    Action = 0,
                    WriteAmount = 3,
                },
            ],
        };
        throwingChangingBridge.EmitTransaction(throwingChangingRecord);
        Check(
            "a throwing Bedrock changing handler restores the default decision",
            !throwingChangingRecord.Cancel
                && throwingChangingRecord.Changes[0].WriteAmount == 2
        );
    }

    throwingChangingService.Stop();
    var bedrockContainerCount = bedrockContainerBus.Published.Count;
    bedrockContainerService.Stop();
    Check(
        "the Bedrock container service detaches once",
        bedrockContainerBridge.DetachCount == 1
    );
    bedrockContainerBridge.Emit(
        new BedrockContainerRecord { Amount = 1, Action = 0 }
    );
    Check(
        "a stopped Bedrock container service publishes nothing",
        bedrockContainerBus.Published.Count == bedrockContainerCount
    );
    bedrockContainerService.Stop();
    Check(
        "the Bedrock container stop is idempotent",
        bedrockContainerBridge.DetachCount == 1
    );
}

// Endstone entity containers: item-frame and actor-equipment snapshots, diffing and publication.
{
    var decodedStone = EndstoneEntityContainerBridge.Decode(
        System.Text.Encoding.UTF8.GetBytes("minecraft:stone\0"),
        16,
        3
    );
    Check(
        "entity container bridge decodes an item snapshot",
        decodedStone is { ItemType: "minecraft:stone", Amount: 3 } && decodedStone.HasItem
    );
    Check(
        "entity container bridge decodes an empty snapshot",
        !EndstoneEntityContainerBridge.Decode([], 0, 0).HasItem
    );
    Check(
        "entity container bridge trims the terminator to the payload",
        EndstoneEntityContainerBridge.Decode(
            System.Text.Encoding.UTF8.GetBytes("minecraft:dirt\0"),
            15,
            1
        ) is { ItemType: "minecraft:dirt", Amount: 1 }
    );

    var noChanges = EndstoneEntityContainerService.ComputeChanges(
        [new("minecraft:stone", 2), EndstoneItemStackSnapshot.Empty],
        [new("minecraft:stone", 2), EndstoneItemStackSnapshot.Empty]
    );
    Check("entity container diff ignores unchanged slots", noChanges.Count == 0);
    var addedDelta = EndstoneEntityContainerService.ComputeChanges(
        [new("minecraft:stone", 2)],
        [new("minecraft:stone", 5)]
    );
    Check(
        "entity container diff reports a same-type addition",
        addedDelta is [ { Slot: 0, ItemType: "minecraft:stone", Amount: 3, Action: ContainerTransactionAction.Added } ]
    );
    var removedDelta = EndstoneEntityContainerService.ComputeChanges(
        [new("minecraft:dirt", 4)],
        [new("minecraft:dirt", 1)]
    );
    Check(
        "entity container diff reports a same-type removal",
        removedDelta is [ { Slot: 0, ItemType: "minecraft:dirt", Amount: 3, Action: ContainerTransactionAction.Removed } ]
    );
    var swapped = EndstoneEntityContainerService.ComputeChanges(
        [new("minecraft:gold_helmet", 1)],
        [new("minecraft:iron_helmet", 1)]
    );
    Check(
        "entity container diff reports a swap as remove then add",
        swapped is
        [
            { Slot: 0, ItemType: "minecraft:gold_helmet", Amount: 1, Action: ContainerTransactionAction.Removed },
            { Slot: 0, ItemType: "minecraft:iron_helmet", Amount: 1, Action: ContainerTransactionAction.Added }
        ]
    );
    Check(
        "entity container diff rejects mismatched slot counts",
        Throws<ArgumentException>(() =>
            EndstoneEntityContainerService.ComputeChanges(
                [EndstoneItemStackSnapshot.Empty],
                []
            )
        )
    );

    var entityBus = new FakeEventBus();
    var entityBridge = new FakeEndstoneEntityContainerBridge();
    var entityLogs = new List<string>();
    var entityService = new EndstoneEntityContainerService(
        entityBridge,
        entityBus,
        entityLogs.Add
    );

    entityBridge.NextItemFrameStatus = EndstoneEntityContainerStatus.Ok;
    entityBridge.NextItemFrame = new EndstoneItemStackSnapshot("minecraft:stone", 2);
    Check(
        "the entity container service reads an item frame snapshot",
        entityService.TryReadItemFrame("Overworld", 1, 2, 3, out var frameRead)
            && frameRead is { ItemType: "minecraft:stone", Amount: 2 }
    );
    Check(
        "the entity container service forwards item frame arguments",
        entityBridge.LastFrameRead == ("Overworld", 1, 2, 3)
    );

    entityBridge.NextItemFrameStatus = EndstoneEntityContainerStatus.NotFound;
    Check(
        "the entity container service treats a missing frame as empty",
        entityService.TryReadItemFrame("Overworld", 1, 2, 3, out var missingFrame)
            && !missingFrame.HasItem
    );

    entityBridge.NextItemFrameStatus = EndstoneEntityContainerStatus.UnknownWorld;
    entityBridge.LastErrorText = "world 'Nether' was not found";
    var frameLogCount = entityLogs.Count;
    Check(
        "the entity container service reports an item frame failure",
        !entityService.TryReadItemFrame("Nether", 0, 0, 0, out _)
            && entityLogs.Count == frameLogCount + 1
            && entityLogs[^1].Contains("was not found", StringComparison.Ordinal)
    );

    entityBridge.NextEquipment =
    [
        new("minecraft:diamond_boots", 1),
        EndstoneItemStackSnapshot.Empty,
        EndstoneItemStackSnapshot.Empty,
        new("minecraft:iron_helmet", 1),
        new("minecraft:stone", 12),
        EndstoneItemStackSnapshot.Empty,
    ];
    Check(
        "the entity container service reads six armor stand slots",
        entityService.TryReadArmorStand(0x800, out var slotsRead)
            && slotsRead.Length == 6
            && slotsRead[0].ItemType == "minecraft:diamond_boots"
            && slotsRead[3].ItemType == "minecraft:iron_helmet"
            && slotsRead[4] is { ItemType: "minecraft:stone", Amount: 12 }
    );
    Check(
        "the entity container service forwards the actor and every slot",
        entityBridge.LastEquipmentActor == 0x800
            && entityBridge.EquipmentSlotsRead.SequenceEqual([0, 1, 2, 3, 4, 5])
    );

    entityBridge.EquipmentStatus = EndstoneEntityContainerStatus.NotFound;
    entityBridge.LastErrorText = "the actor has no equipment component";
    var equipmentLogCount = entityLogs.Count;
    Check(
        "the entity container service reports an equipment failure",
        !entityService.TryReadArmorStand(0x801, out _)
            && entityLogs.Count == equipmentLogCount + 1
            && entityLogs[^1].Contains("equipment component", StringComparison.Ordinal)
    );
    entityBridge.EquipmentStatus = EndstoneEntityContainerStatus.Ok;

    entityBus.Published.Clear();
    entityService.PublishArmorStandChanges(
        new NamedPlayerView("Alex", "xuid-alex"),
        "Overworld",
        10,
        65,
        -2,
        "minecraft:armor_stand",
        321,
        654UL,
        "minecraft:armor_stand",
        [
            new("minecraft:diamond_boots", 1),
            EndstoneItemStackSnapshot.Empty,
            EndstoneItemStackSnapshot.Empty,
            EndstoneItemStackSnapshot.Empty,
            new("minecraft:stone", 12),
            new("minecraft:shield", 1),
        ],
        [
            EndstoneItemStackSnapshot.Empty,
            EndstoneItemStackSnapshot.Empty,
            EndstoneItemStackSnapshot.Empty,
            new("minecraft:iron_helmet", 1),
            new("minecraft:stone", 16),
            new("minecraft:shield", 1),
        ]
    );
    var standEvents = entityBus.Published.OfType<EntityContainerTransactionEvent>().ToArray();
    Check(
        "an armor stand diff publishes one event per changed slot",
        standEvents.Length == 3
            && standEvents[0] is
            {
                Slot: 0,
                ItemType: "minecraft:diamond_boots",
                Amount: 1,
                Action: ContainerTransactionAction.Removed,
            }
            && standEvents[1] is
            {
                Slot: 3,
                ItemType: "minecraft:iron_helmet",
                Amount: 1,
                Action: ContainerTransactionAction.Added,
            }
            && standEvents[2] is
            {
                Slot: 4,
                ItemType: "minecraft:stone",
                Amount: 4,
                Action: ContainerTransactionAction.Added,
            }
    );
    Check(
        "an armor stand event carries the actor identity and location",
        standEvents[0] is
        {
            ActorType: "minecraft:armor_stand",
            ActorId: 321,
            ActorRuntimeId: 654UL,
            ContainerType: "minecraft:armor_stand",
            World: "Overworld",
            X: 10,
            Y: 65,
            Z: -2,
            Facing: null,
        }
            && standEvents[0].Player.Name == "Alex"
    );

    entityBus.Published.Clear();
    entityService.PublishItemFrameChange(
        new NamedPlayerView("Alex", "xuid-alex"),
        "Overworld",
        4,
        70,
        9,
        "minecraft:item_frame",
        "NORTH",
        EndstoneItemStackSnapshot.Empty,
        new("minecraft:stone", 5)
    );
    var frameEvents = entityBus.Published.OfType<EntityContainerTransactionEvent>().ToArray();
    Check(
        "an item frame addition publishes one normalized stack",
        frameEvents is
        [
            {
                ActorType: "minecraft:item_frame",
                ActorId: 0,
                ActorRuntimeId: 0,
                ContainerType: "minecraft:item_frame",
                Slot: 0,
                ItemType: "minecraft:stone",
                Amount: 1,
                Action: ContainerTransactionAction.Added,
                Facing: "NORTH",
            }
        ]
            && frameEvents[0].Player.Name == "Alex"
            && frameEvents[0] is { World: "Overworld", X: 4, Y: 70, Z: 9 }
    );

    entityBus.Published.Clear();
    entityService.PublishItemFrameChange(
        new NamedPlayerView("Alex", "xuid-alex"),
        "Overworld",
        4,
        70,
        9,
        "minecraft:glow_item_frame",
        "EAST",
        new("minecraft:stone", 1),
        new("minecraft:dirt", 1)
    );
    var glowFrameEvents = entityBus.Published.OfType<EntityContainerTransactionEvent>().ToArray();
    Check(
        "an item frame swap publishes the removed then added stack",
        glowFrameEvents is
        [
            {
                ContainerType: "minecraft:glow_item_frame",
                Slot: 0,
                ItemType: "minecraft:stone",
                Amount: 1,
                Action: ContainerTransactionAction.Removed,
                Facing: "EAST",
            },
            {
                ContainerType: "minecraft:glow_item_frame",
                Slot: 0,
                ItemType: "minecraft:dirt",
                Amount: 1,
                Action: ContainerTransactionAction.Added,
                Facing: "EAST",
            },
        ]
    );

    entityBus.Published.Clear();
    entityService.PublishItemFrameChange(
        new NamedPlayerView("Alex", "xuid-alex"),
        "Overworld",
        4,
        70,
        9,
        "minecraft:item_frame",
        "NORTH",
        new("minecraft:stone", 1),
        new("minecraft:stone", 1)
    );
    Check(
        "an item frame rotation publishes nothing",
        entityBus.Published.Count == 0
    );

    entityBus.Published.Clear();
    entityService.PublishItemFrameChange(
        new NamedPlayerView("Alex", "xuid-alex"),
        "Overworld",
        4,
        70,
        9,
        "minecraft:item_frame",
        "NORTH",
        new("minecraft:stone", 1),
        EndstoneItemStackSnapshot.Empty
    );
    var takeEvents = entityBus.Published.OfType<EntityContainerTransactionEvent>().ToArray();
    Check(
        "an item frame punch take publishes the removed stack",
        takeEvents is
        [
            {
                ContainerType: "minecraft:item_frame",
                Slot: 0,
                ItemType: "minecraft:stone",
                Amount: 1,
                Action: ContainerTransactionAction.Removed,
                Facing: "NORTH",
            }
        ]
    );

    var deathSlots = new EndstoneItemStackSnapshot[]
    {
        new("minecraft:diamond_boots", 1),
        EndstoneItemStackSnapshot.Empty,
        EndstoneItemStackSnapshot.Empty,
        new("minecraft:iron_helmet", 1),
        EndstoneItemStackSnapshot.Empty,
        new("minecraft:dirt", 5),
    };
    var deathEquipment = EndstoneEntityContainerService.BuildEquipmentSnapshot(deathSlots);
    Check(
        "armor stand death equipment lists only occupied slots in order",
        deathEquipment is
        [
            { Slot: 0, ItemType: "minecraft:diamond_boots", Amount: 1 },
            { Slot: 3, ItemType: "minecraft:iron_helmet", Amount: 1 },
            { Slot: 5, ItemType: "minecraft:dirt", Amount: 5 },
        ]
    );
}

// Endstone inventory events: native record layout, decoding and contract publication.
{
    Check(
        "the Endstone inventory record is 152 bytes",
        Marshal.SizeOf<NativeInventoryEvent>() == 152
    );
    Check(
        "the Endstone inventory fields keep their offsets",
        Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.Player)).ToInt32() == 8
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.Kind)).ToInt32() == 16
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.X)).ToInt32() == 20
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.Y)).ToInt32() == 24
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.Z)).ToInt32() == 28
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.HasBlock)).ToInt32() == 32
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.ContainerTypeId)).ToInt32() == 36
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.Slot)).ToInt32() == 40
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.Amount)).ToInt32() == 44
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.Data)).ToInt32() == 48
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.PreviousAmount)).ToInt32() == 52
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.PreviousData)).ToInt32() == 56
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.IsQuantityChangedOnly)).ToInt32() == 60
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.EntityId)).ToInt32() == 64
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.PlayerName)).ToInt32() == 72
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.PlayerXuid)).ToInt32() == 88
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.World)).ToInt32() == 104
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.ItemType)).ToInt32() == 120
            && Marshal.OffsetOf<NativeInventoryEvent>(nameof(NativeInventoryEvent.PreviousItemType)).ToInt32() == 136
    );

    var inventoryNameBytes = System.Text.Encoding.UTF8.GetBytes("Alex");
    var inventoryXuidBytes = System.Text.Encoding.UTF8.GetBytes("12345");
    var inventoryWorldBytes = System.Text.Encoding.UTF8.GetBytes("Overworld");
    var inventoryItemBytes = System.Text.Encoding.UTF8.GetBytes("minecraft:diamond");
    var inventoryPreviousBytes = System.Text.Encoding.UTF8.GetBytes("minecraft:coal");
    unsafe
    {
        fixed (byte* namePointer = inventoryNameBytes)
        fixed (byte* xuidPointer = inventoryXuidBytes)
        fixed (byte* worldPointer = inventoryWorldBytes)
        fixed (byte* itemPointer = inventoryItemBytes)
        fixed (byte* previousPointer = inventoryPreviousBytes)
        {
            var nativeInventoryEvent = new NativeInventoryEvent
            {
                Size = (uint)sizeof(NativeInventoryEvent),
                Version = 1,
                Player = 0x9000,
                Kind = 2,
                X = 1,
                Y = 64,
                Z = 2,
                HasBlock = 1,
                ContainerTypeId = 8,
                Slot = 5,
                Amount = 1,
                Data = 7,
                PreviousAmount = 8,
                PreviousData = 3,
                IsQuantityChangedOnly = 1,
                EntityId = 4242,
                PlayerName = new NativeInventoryStringView
                {
                    Data = (nint)namePointer,
                    Size = (nuint)inventoryNameBytes.Length,
                },
                PlayerXuid = new NativeInventoryStringView
                {
                    Data = (nint)xuidPointer,
                    Size = (nuint)inventoryXuidBytes.Length,
                },
                World = new NativeInventoryStringView
                {
                    Data = (nint)worldPointer,
                    Size = (nuint)inventoryWorldBytes.Length,
                },
                ItemType = new NativeInventoryStringView
                {
                    Data = (nint)itemPointer,
                    Size = (nuint)inventoryItemBytes.Length,
                },
                PreviousItemType = new NativeInventoryStringView
                {
                    Data = (nint)previousPointer,
                    Size = (nuint)inventoryPreviousBytes.Length,
                },
            };
            var decodedInventory = EndstoneInventoryBridge.Decode(nativeInventoryEvent);
            Check(
                "the Endstone inventory record decodes its native layout",
                decodedInventory.Player == 0x9000
                    && decodedInventory.PlayerName == "Alex"
                    && decodedInventory.PlayerXuid == "12345"
                    && decodedInventory.World == "Overworld"
                    && decodedInventory.ItemType == "minecraft:diamond"
                    && decodedInventory.PreviousItemType == "minecraft:coal"
                    && decodedInventory is
                    {
                        Kind: 2,
                        X: 1,
                        Y: 64,
                        Z: 2,
                        ContainerTypeId: 8,
                        Slot: 5,
                        Amount: 1,
                        Data: 7,
                        PreviousAmount: 8,
                        PreviousData: 3,
                        EntityId: 4242,
                    }
                    && decodedInventory.HasBlock
                    && decodedInventory.IsQuantityChangedOnly
            );
        }
    }

    var inventoryBus = new FakeEventBus();
    var inventoryBridge = new FakeEndstoneInventoryBridge();
    var inventoryLogs = new List<string>();
    var inventoryLookup = (World: string.Empty, X: 0, Y: 0, Z: 0);
    var inventoryLookupCalls = 0;
    var inventoryService = new EndstoneInventoryService(
        inventoryBridge,
        inventoryBus,
        (name, xuid) =>
            name == "Boom"
                ? throw new InvalidOperationException("resolver exploded")
                : new NamedPlayerView(name, xuid),
        (world, x, y, z) =>
        {
            inventoryLookupCalls++;
            inventoryLookup = (world, x, y, z);
            return "minecraft:chest";
        },
        inventoryLogs.Add
    );
    inventoryService.Start();
    Check(
        "the Endstone inventory service attaches its bridge",
        inventoryBridge.AttachCount == 1
    );

    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            Player = 0x9000,
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            HasBlock = true,
            X = 1,
            Y = 64,
            Z = 2,
            EntityId = 99,
            Kind = 0,
        }
    );
    var inventoryOpenedBlock = inventoryBus.Published.OfType<InventoryOpenEvent>().Last();
    Check(
        "an Endstone block container open publishes the contract",
        inventoryOpenedBlock.Player.Name == "Alex"
            && inventoryOpenedBlock.Player.Xuid == "12345"
            && inventoryOpenedBlock is
            {
                World: "Overworld",
                X: 1,
                Y: 64,
                Z: 2,
                HasBlock: true,
                ContainerType: "minecraft:chest",
                EntityId: 0,
            }
            && inventoryLookup == ("Overworld", 1, 64, 2)
    );

    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            Kind = 2,
            Slot = 5,
            PreviousItemType = "minecraft:stone",
            PreviousAmount = 8,
            ItemType = "minecraft:diamond",
            Amount = 1,
            IsQuantityChangedOnly = true,
        }
    );
    var inventoryClicked = inventoryBus.Published.OfType<InventoryClickEvent>().Last();
    Check(
        "an Endstone inventory slot change publishes the contract",
        inventoryClicked.Player.Name == "Alex"
            && inventoryClicked is
            {
                World: "Overworld",
                Slot: 5,
                PreviousItemType: "minecraft:stone",
                PreviousAmount: 8,
                ItemType: "minecraft:diamond",
                Amount: 1,
                IsQuantityChangedOnly: true,
            }
    );

    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            Kind = 3,
            HasBlock = true,
            X = 3,
            Y = 70,
            Z = 4,
            ItemType = "minecraft:oak_planks",
            Amount = 4,
        }
    );
    var inventoryCrafted = inventoryBus.Published.OfType<CraftItemEvent>().Last();
    Check(
        "an Endstone craft publishes the contract",
        inventoryCrafted.Player.Name == "Alex"
            && inventoryCrafted is
            {
                World: "Overworld",
                X: 3,
                Y: 70,
                Z: 4,
                HasBlock: true,
                ItemType: "minecraft:oak_planks",
                Amount: 4,
            }
    );

    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            Kind = 3,
            HasBlock = false,
            X = 3,
            Y = 70,
            Z = 4,
            ItemType = "minecraft:stick",
            Amount = 4,
        }
    );
    var inventoryCraftedNoBlock = inventoryBus.Published.OfType<CraftItemEvent>().Last();
    Check(
        "an Endstone craft without a block zeroes its coordinates",
        inventoryCraftedNoBlock is { X: 0, Y: 0, Z: 0, HasBlock: false }
    );

    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            Kind = 1,
        }
    );
    var inventoryClosed = inventoryBus.Published.OfType<InventoryCloseEvent>().Last();
    Check(
        "an Endstone inventory close remembers the opened block container",
        inventoryClosed.Player.Name == "Alex"
            && inventoryClosed is
            {
                World: "Overworld",
                X: 1,
                Y: 64,
                Z: 2,
                HasBlock: true,
                ContainerType: "minecraft:chest",
                EntityId: 0,
            }
    );

    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            Kind = 1,
        }
    );
    var inventoryClosedWithoutOpen = inventoryBus.Published.OfType<InventoryCloseEvent>().Last();
    Check(
        "an Endstone inventory close without a remembered open uses defaults",
        inventoryClosedWithoutOpen is
        {
            World: "",
            X: 0,
            Y: 0,
            Z: 0,
            HasBlock: false,
            ContainerType: "",
            EntityId: 0,
        }
    );

    inventoryLookupCalls = 0;
    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Bob",
            PlayerXuid = "",
            World = "Overworld",
            Kind = 0,
            HasBlock = false,
            X = 30,
            Y = 31,
            Z = 32,
            ContainerTypeId = 10,
            EntityId = 4242,
        }
    );
    var inventoryOpenedEntity = inventoryBus.Published.OfType<InventoryOpenEvent>().Last();
    Check(
        "an Endstone entity container open uses zero coordinates and the entity id",
        inventoryOpenedEntity.Player.Name == "Bob"
            && inventoryOpenedEntity is
            {
                World: "Overworld",
                X: 0,
                Y: 0,
                Z: 0,
                HasBlock: false,
                ContainerType: "",
                EntityId: 4242,
            }
            && inventoryLookupCalls == 0
    );
    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Bob",
            PlayerXuid = "",
            Kind = 1,
        }
    );
    Check(
        "an Endstone inventory close remembers the opened entity container",
        inventoryBus.Published.OfType<InventoryCloseEvent>().Last() is
        {
            World: "Overworld",
            X: 0,
            Y: 0,
            Z: 0,
            HasBlock: false,
            ContainerType: "",
            EntityId: 4242,
        }
    );

    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            Kind = 0,
            HasBlock = false,
            ContainerTypeId = -1,
            EntityId = -923417968639,
        }
    );
    var inventoryOpenedInventoryScreen = inventoryBus
        .Published.OfType<InventoryOpenEvent>()
        .Last();
    Check(
        "an Endstone player inventory open publishes zero container fields",
        inventoryOpenedInventoryScreen is
        {
            World: "Overworld",
            X: 0,
            Y: 0,
            Z: 0,
            HasBlock: false,
            ContainerType: "",
            EntityId: 0,
        }
    );
    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            Kind = 1,
        }
    );
    Check(
        "an Endstone inventory close remembers the player inventory screen",
        inventoryBus.Published.OfType<InventoryCloseEvent>().Last() is
        {
            World: "Overworld",
            X: 0,
            Y: 0,
            Z: 0,
            HasBlock: false,
            ContainerType: "",
            EntityId: 0,
        }
    );

    var inventoryCount = inventoryBus.Published.Count;
    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            Kind = 2,
            Slot = -1,
        }
    );
    Check(
        "a negative Endstone inventory slot is ignored and logged",
        inventoryBus.Published.Count == inventoryCount
            && inventoryLogs.Any(line => line.Contains("negative slot -1", StringComparison.Ordinal))
    );
    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            Kind = 9,
        }
    );
    Check(
        "an unknown Endstone inventory kind is ignored and logged",
        inventoryBus.Published.Count == inventoryCount
            && inventoryLogs.Any(line => line.Contains("unknown kind 9", StringComparison.Ordinal))
    );
    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Boom",
            World = "Overworld",
            Kind = 2,
            Slot = 0,
        }
    );
    Check(
        "a throwing Endstone inventory callback is logged and swallowed",
        inventoryBus.Published.Count == inventoryCount
            && inventoryLogs.Any(line =>
                line.Contains("inventory event callback threw", StringComparison.Ordinal)
                && line.Contains("resolver exploded", StringComparison.Ordinal)
            )
    );

    inventoryService.Stop();
    Check(
        "the Endstone inventory service detaches once",
        inventoryBridge.DetachCount == 1
    );
    inventoryBridge.Emit(
        new EndstoneInventoryRecord
        {
            PlayerName = "Alex",
            PlayerXuid = "12345",
            World = "Overworld",
            Kind = 3,
            ItemType = "minecraft:stick",
            Amount = 1,
        }
    );
    Check(
        "a stopped Endstone inventory service publishes nothing",
        inventoryBus.Published.Count == inventoryCount
    );
    inventoryService.Stop();
    Check(
        "the Endstone inventory stop is idempotent",
        inventoryBridge.DetachCount == 1
    );

    var refusingInventoryBridge = new FakeEndstoneInventoryBridge
    {
        AttachResult = -3,
        LastErrorText = "the inventory hook could not be installed",
    };
    var refusingInventoryService = new EndstoneInventoryService(
        refusingInventoryBridge,
        new FakeEventBus(),
        (name, xuid) => new NamedPlayerView(name, xuid),
        (_, _, _, _) => string.Empty,
        _ => { }
    );
    string? refusedInventoryMessage = null;
    try
    {
        refusingInventoryService.Start();
    }
    catch (InvalidOperationException exception)
    {
        refusedInventoryMessage = exception.Message;
    }

    Check(
        "a refused Endstone inventory attach surfaces the shim error",
        refusedInventoryMessage is not null
            && refusedInventoryMessage.Contains(
                "the inventory hook could not be installed",
                StringComparison.Ordinal
            )
    );
}

_ = first;
_ = second;
_ = foreign;

Console.WriteLine(failures == 0 ? "OK" : $"{failures} failure(s)");
return failures == 0 ? 0 : 1;

sealed class FakePlayer : IPlayerView
{
    public string Name => "Steve";

    public string Xuid => "";

    public object? NativeView { get; set; }

    public string? LastMessage { get; private set; }

    public void SendMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        LastMessage = message;
    }
}

sealed class MinimalPlayerView : IPlayerView
{
    public string Name => "Alex";

    public string Xuid => "";

    public object? NativeView => null;
}

sealed class NamedPlayerView(string name, string xuid) : IPlayerView
{
    public string Name { get; } = name;

    public string Xuid { get; } = xuid;

    public object? NativeView => null;
}

sealed class FakeEventBridge : IBedrockEventBridge
{
    public int AttachResult { get; init; }

    public string? LastErrorText { get; init; }

    public int AttachCount { get; private set; }

    public int DetachCount { get; private set; }

    public Action<BedrockEvent>? Sink { get; private set; }

    public Action<BedrockEvent>? LastSink { get; private set; }

    public int Attach(Action<BedrockEvent> sink)
    {
        AttachCount++;
        LastSink = sink;
        if (AttachResult == 0)
        {
            Sink = sink;
        }

        return AttachResult;
    }

    public void Detach()
    {
        DetachCount++;
        Sink = null;
    }

    public string? LastError() => LastErrorText;

    public void Emit(BedrockEvent source) => Sink?.Invoke(source);
}

sealed class FakeEventBus : IEventBus
{
    private readonly List<(Type Type, Action<object?> Handler)> _handlers = [];

    public List<object> Published { get; } = [];

    public List<string> Errors { get; } = [];

    public IDisposable Subscribe<TEvent>(
        Action<TEvent> handler,
        EventPriority priority = EventPriority.Normal
    )
    {
        var entry = (
            typeof(TEvent),
            (Action<object?>)(value => handler((TEvent)value!))
        );
        _handlers.Add(entry);
        return new Registration(this, entry);
    }

    public void Publish<TEvent>(TEvent @event)
    {
        Published.Add(@event!);
        foreach (var (type, handler) in _handlers.ToArray())
        {
            if (type != typeof(TEvent))
            {
                continue;
            }

            try
            {
                handler(@event);
            }
            catch (Exception exception)
            {
                Errors.Add(exception.Message);
            }
        }
    }

    private sealed class Registration(
        FakeEventBus owner,
        (Type Type, Action<object?> Handler) entry
    ) : IDisposable
    {
        public void Dispose() => owner._handlers.Remove(entry);
    }
}

sealed class FakeAsyncService : IAsyncService
{
    public int PostCount { get; private set; }

    public bool IsAvailable => true;

    public bool HasSynchronizationContext => false;

    public void Post(Action work)
    {
        PostCount++;
        work();
    }

    public Task RunAsync(Action work)
    {
        PostCount++;
        try
        {
            work();
            return Task.CompletedTask;
        }
        catch (Exception exception)
        {
            return Task.FromException(exception);
        }
    }
}

sealed class FakeHookService : IHookService
{
    public nint Target { get; private set; }

    public nint Detour { get; private set; }

    public HookPriority Priority { get; private set; }

    public bool SuspendThreads { get; private set; }

    public bool IsAvailable => true;

    public IHook Attach(
        nint target,
        nint detour,
        HookPriority priority = HookPriority.Normal,
        bool suspendThreads = true
    )
    {
        Target = target;
        Detour = detour;
        Priority = priority;
        SuspendThreads = suspendThreads;
        return new FakeHook(target);
    }
}

unsafe class FakeAsyncBridge : Hosihikari.Extension.Async.Bedrock.IBedrockAsyncBridge
{
    public int AttachCount { get; private set; }

    public int DetachCount { get; private set; }

    public int AttachResult { get; init; }

    public string? LastErrorText { get; init; }

    public nint Callback { get; private set; }

    private nint _user;

    public bool IsAvailable { get; private set; } = true;

    public int AttachTick(nint callback, nint userData)
    {
        AttachCount++;
        Callback = callback;
        _user = userData;
        return AttachResult;
    }

    public void DetachTick()
    {
        DetachCount++;
        IsAvailable = false;
    }

    public nint TickAddress() => 0x5000;

    public string? LastError() => LastErrorText;

    public void Fire()
    {
        ((delegate* unmanaged[Cdecl]<nint, void>)Callback)(_user);
    }
}

sealed class FakeHookBridge : Hosihikari.Extension.Hook.Bedrock.IBedrockHookBridge
{
    public string Calls { get; private set; } = "";

    public int PrepareResult { get; init; }

    public int CommitResult { get; init; }

    public int UnhookResult { get; init; }

    public string? LastErrorText { get; init; }

    public nint Original { get; init; }

    public nint Handle { get; init; }

    public int CommitCount { get; private set; }

    public int Prepare(nint target, nint detour, int priority, int suspendThreads, out nint handle, out nint original)
    {
        Calls += (Calls.Length > 0 ? "," : "") + $"prepare({target:x},{detour:x},{priority},{suspendThreads})";
        handle = Handle;
        original = Original;
        return PrepareResult;
    }

    public int Commit(nint handle)
    {
        CommitCount++;
        Calls += (Calls.Length > 0 ? "," : "") + $"commit({handle:x})";
        return CommitResult;
    }

    public int Unhook(nint handle, int suspendThreads)
    {
        Calls += (Calls.Length > 0 ? "," : "") + $"unhook({handle:x},{suspendThreads})";
        return UnhookResult;
    }

    public string? LastError() => LastErrorText;

    public nint ModuleBase() => 0x5000;
}

sealed class FakeEndstoneHookBridge : IEndstoneHookBridge
{
    public string Calls { get; private set; } = "";

    public int PrepareResult { get; init; }

    public int CommitResult { get; init; }

    public int UnhookResult { get; init; }

    public string? LastErrorText { get; init; }

    public nint Original { get; init; }

    public nint Handle { get; init; }

    public int CommitCount { get; private set; }

    public int UnhookCount { get; private set; }

    public int Prepare(nint target, nint detour, int priority, int suspendThreads, out nint handle, out nint original)
    {
        Calls += (Calls.Length > 0 ? "," : "") + $"prepare({target:x},{detour:x},{priority},{suspendThreads})";
        handle = Handle;
        original = Original;
        return PrepareResult;
    }

    public int Commit(nint handle)
    {
        CommitCount++;
        Calls += (Calls.Length > 0 ? "," : "") + $"commit({handle:x})";
        return CommitResult;
    }

    public int Unhook(nint handle, int suspendThreads)
    {
        UnhookCount++;
        Calls += (Calls.Length > 0 ? "," : "") + $"unhook({handle:x},{suspendThreads})";
        return UnhookResult;
    }

    public string? LastError() => LastErrorText;

    public nint ModuleBase() => 0x5000;
}

sealed class FakeBedrockContainerBridge : IBedrockContainerBridge
{
    public int AttachResult { get; init; }

    public string? LastErrorText { get; init; }

    public int AttachCount { get; private set; }

    public int DetachCount { get; private set; }

    public Action<BedrockContainerRecord>? Sink { get; private set; }

    public Action<BedrockContainerTransactionRecord>? ChangingSink { get; private set; }

    public int Attach(
        Action<BedrockContainerRecord> sink,
        Action<BedrockContainerTransactionRecord>? changing = null
    )
    {
        AttachCount++;
        if (AttachResult == 0)
        {
            Sink = sink;
            ChangingSink = changing;
        }

        return AttachResult;
    }

    public void Detach()
    {
        DetachCount++;
        Sink = null;
        ChangingSink = null;
    }

    public string? LastError() => LastErrorText;

    public void Emit(BedrockContainerRecord record) => Sink?.Invoke(record);

    public void EmitTransaction(BedrockContainerTransactionRecord record) =>
        ChangingSink?.Invoke(record);
}

sealed class FakeLeviLaminaDropBridge : ILeviLaminaDropBridge
{
    public int AttachResult { get; init; }

    public string? LastErrorText { get; init; }

    public int AttachCount { get; private set; }

    public int DetachCount { get; private set; }

    public Action<LeviLaminaDropRecord>? Sink { get; private set; }

    public int Attach(Action<LeviLaminaDropRecord> sink)
    {
        AttachCount++;
        if (AttachResult == 0)
        {
            Sink = sink;
        }

        return AttachResult;
    }

    public void Detach()
    {
        DetachCount++;
        Sink = null;
    }

    public string? LastError() => LastErrorText;

    public void Emit(LeviLaminaDropRecord record) => Sink?.Invoke(record);
}

sealed class FakeLeviLaminaEntityBridge : ILeviLaminaEntityBridge
{
    public int AttachResult { get; init; }

    public string? LastErrorText { get; init; }

    public int AttachCount { get; private set; }

    public int DetachCount { get; private set; }

    public Action<LeviLaminaEntityRecord>? Sink { get; private set; }

    public int Attach(Action<LeviLaminaEntityRecord> sink)
    {
        AttachCount++;
        if (AttachResult == 0)
        {
            Sink = sink;
        }

        return AttachResult;
    }

    public void Detach()
    {
        DetachCount++;
        Sink = null;
    }

    public string? LastError() => LastErrorText;

    public void Emit(LeviLaminaEntityRecord record) => Sink?.Invoke(record);
}

sealed class ThrowingEventBus : IEventBus
{
    public void Publish<TEvent>(TEvent @event) =>
        throw new InvalidOperationException("publish failed");

    public IDisposable Subscribe<TEvent>(
        Action<TEvent> handler,
        EventPriority priority = EventPriority.Normal
    ) => new EmptyRegistration();

    private sealed class EmptyRegistration : IDisposable
    {
        public void Dispose() { }
    }
}

sealed class FakeEndstoneContainerBridge : IEndstoneContainerBridge
{
    public int AttachResult { get; init; }

    public string? LastErrorText { get; init; }

    public int AttachCount { get; private set; }

    public int DetachCount { get; private set; }

    public Action<EndstoneContainerRecord>? Sink { get; private set; }

    public Action<EndstoneContainerTransactionRecord>? ChangingSink { get; private set; }

    public int Attach(
        Action<EndstoneContainerRecord> sink,
        Action<EndstoneContainerTransactionRecord>? changing = null
    )
    {
        AttachCount++;
        if (AttachResult == 0)
        {
            Sink = sink;
            ChangingSink = changing;
        }

        return AttachResult;
    }

    public void Detach()
    {
        DetachCount++;
        Sink = null;
        ChangingSink = null;
    }

    public string? LastError() => LastErrorText;

    public void Emit(EndstoneContainerRecord record) => Sink?.Invoke(record);

    public void EmitTransaction(EndstoneContainerTransactionRecord record) =>
        ChangingSink?.Invoke(record);
}

sealed class FakeEndstoneInventoryBridge : IEndstoneInventoryBridge
{
    public int AttachResult { get; init; }

    public string? LastErrorText { get; init; }

    public int AttachCount { get; private set; }

    public int DetachCount { get; private set; }

    public Action<EndstoneInventoryRecord>? Sink { get; private set; }

    public int Attach(Action<EndstoneInventoryRecord> sink)
    {
        AttachCount++;
        if (AttachResult == 0)
        {
            Sink = sink;
        }

        return AttachResult;
    }

    public void Detach()
    {
        DetachCount++;
        Sink = null;
    }

    public string? LastError() => LastErrorText;

    public void Emit(EndstoneInventoryRecord record) => Sink?.Invoke(record);
}

sealed class FakeEndstoneEntityContainerBridge : IEndstoneEntityContainerBridge
{
    public EndstoneEntityContainerStatus NextItemFrameStatus { get; set; }
    public EndstoneItemStackSnapshot NextItemFrame { get; set; }
    public EndstoneEntityContainerStatus EquipmentStatus { get; set; }
    public EndstoneItemStackSnapshot[] NextEquipment { get; set; } =
        new EndstoneItemStackSnapshot[6];
    public string? LastErrorText { get; set; }
    public (string World, int X, int Y, int Z) LastFrameRead { get; private set; }
    public nint LastEquipmentActor { get; private set; }
    public List<int> EquipmentSlotsRead { get; } = [];
    public int LastErrorCalls { get; private set; }

    public EndstoneEntityContainerStatus ReadItemFrame(
        string world,
        int x,
        int y,
        int z,
        out EndstoneItemStackSnapshot item
    )
    {
        LastFrameRead = (world, x, y, z);
        item =
            NextItemFrameStatus == EndstoneEntityContainerStatus.Ok
                ? NextItemFrame
                : EndstoneItemStackSnapshot.Empty;
        return NextItemFrameStatus;
    }

    public EndstoneEntityContainerStatus ReadEquipment(
        nint actor,
        int slot,
        out EndstoneItemStackSnapshot item
    )
    {
        LastEquipmentActor = actor;
        EquipmentSlotsRead.Add(slot);
        item =
            EquipmentStatus == EndstoneEntityContainerStatus.Ok
            && slot >= 0
            && slot < NextEquipment.Length
                ? NextEquipment[slot]
                : EndstoneItemStackSnapshot.Empty;
        return EquipmentStatus;
    }

    public string? LastError()
    {
        LastErrorCalls++;
        return LastErrorText;
    }
}

sealed class FakeHook(nint target) : IHook
{
    public nint Target { get; } = target;

    public nint Detour => 0;

    public nint Original => 0;

    public bool IsInstalled { get; private set; } = true;

    public void Dispose() => IsInstalled = false;
}

sealed class FakeUiService : IUiService
{
    public IPlayerView? Player { get; private set; }

    public ActionFormDefinition? Form { get; private set; }

    public MessageFormDefinition? MessageForm { get; private set; }

    public ModalFormDefinition? ModalForm { get; private set; }

    public Action<ActionFormResponse>? Submit { get; private set; }

    public Action<MessageFormResponse>? MessageSubmit { get; private set; }

    public Action<ModalFormResponse>? ModalSubmit { get; private set; }

    public Action? Close { get; private set; }

    public List<FakeFormHandle> Handles { get; } = [];

    public FakeFormHandle Handle => Handles[^1];

    public bool UpdatesAccepted { get; set; } = true;

    public string? UpdatedContent { get; private set; }

    public string? UpdatedTitle { get; private set; }

    public bool IsAvailable => true;

    public IFormHandle ShowActionForm(
        IPlayerView player,
        ActionFormDefinition form,
        Action<ActionFormResponse>? onSubmit = null,
        Action? onClose = null
    )
    {
        Player = player;
        Form = form;
        Submit = onSubmit;
        Close = onClose;
        Handles.Add(new FakeFormHandle(this));
        return Handle;
    }

    public IFormHandle ShowMessageForm(
        IPlayerView player,
        MessageFormDefinition form,
        Action<MessageFormResponse>? onSubmit = null
    )
    {
        Player = player;
        MessageForm = form;
        MessageSubmit = onSubmit;
        Handles.Add(new FakeFormHandle(this));
        return Handle;
    }

    public IFormHandle ShowModalForm(
        IPlayerView player,
        ModalFormDefinition form,
        Action<ModalFormResponse>? onSubmit = null
    )
    {
        Player = player;
        ModalForm = form;
        ModalSubmit = onSubmit;
        Handles.Add(new FakeFormHandle(this));
        return Handle;
    }

    public sealed class FakeFormHandle(FakeUiService owner) : IFormHandle
    {
        public bool IsLive { get; private set; } = true;

        public bool SupportsUpdate => true;

        public bool Disposed { get; private set; }

        public bool TryUpdate(string? content = null, string? title = null)
        {
            if (!IsLive || !owner.UpdatesAccepted)
            {
                return false;
            }

            owner.UpdatedContent = content;
            owner.UpdatedTitle = title;
            return true;
        }

        public void Dispose()
        {
            Disposed = true;
            IsLive = false;
        }
    }
}

sealed class FakeCommandService : ICommandService
{
    public CommandDefinition? Definition { get; private set; }

    public Action<CommandContext>? Invoke { get; private set; }

    public bool Disposed { get; private set; }

    public bool IsAvailable => true;

    public CommandFlag SupportedFlags => CommandFlag.All;

    public ICommandRegistration Register(CommandDefinition definition, Action<CommandContext> handler)
    {
        Definition = definition;
        Invoke = handler;
        return new Registration(this, definition.Name);
    }

    private sealed class Registration(FakeCommandService owner, string name) : ICommandRegistration
    {
        public string Name => name;

        public void Dispose() => owner.Disposed = true;
    }
}

sealed class FakeSender(IPlayerView? player = null) : ICommandSender
{
    public string Name => player?.Name ?? "Console";

    public IPlayerView? Player => player;

    public bool IsActor => player is not null;

    public CommandPermission PermissionLevel =>
        player is null ? CommandPermission.Host : CommandPermission.Any;

    public bool HasPermission(string name) => PermissionLevel >= CommandPermission.Admin;
}

sealed class FakeDirector : IDirector
{
    public sealed record Call(
        nint Invoke,
        nint UserData,
        string Name,
        int Permission,
        ushort Flags,
        IReadOnlyList<CommandArgument> Arguments,
        int Optional
    );

    public nint CaptureCallback { get; private set; }

    public nint CaptureUserData { get; private set; }

    public List<Call> Registered { get; } = [];

    public List<string> Successes { get; } = [];

    public List<string> Errors { get; } = [];

    public int ProbeResult { get; set; }

    public nint SenderPlayerValue { get; set; }

    public int Capture(nint callback, nint userData)
    {
        CaptureCallback = callback;
        CaptureUserData = userData;
        return 0;
    }

    public int Probe(nint registry, string name) => ProbeResult;

    public int Register(
        nint registry,
        string name,
        string description,
        int permission,
        ushort flags,
        IReadOnlyList<CommandArgument> arguments,
        int optionalCount,
        nint invoke,
        nint userData
    )
    {
        Registered.Add(new Call(invoke, userData, name, permission, flags, arguments, optionalCount));
        return 0;
    }

    public string SenderName(nint origin) => "Server";

    public nint SenderPlayer(nint origin) => SenderPlayerValue;

    public CommandPermission SenderPermissionValue { get; set; } = CommandPermission.Host;

    public CommandPermission SenderPermission(nint origin) => SenderPermissionValue;

    public void Success(nint output, string line) => Successes.Add(line);

    public void Error(nint output, string line) => Errors.Add(line);

    public string? LastError() => null;

    public unsafe void FireCapture(nint registry) =>
        ((delegate* unmanaged[Cdecl]<nint, nint, void>)CaptureCallback)(registry, CaptureUserData);
}

sealed class FakeFormBridge : IFormBridge
{
    public nint AttachCallback { get; private set; }

    public int AttachResult { get; init; }

    public string? LastErrorText { get; init; }

    public int Attach(nint callback, nint userData)
    {
        AttachCallback = callback;
        return AttachResult;
    }

    public string? LastError() => LastErrorText;
}

sealed class FakeFormTransport : IFormTransport
{
    public sealed record SendCall(nint Player, uint Id, string Json);

    public List<SendCall> Sends { get; } = [];

    public void Send(nint player, uint formId, string json) =>
        Sends.Add(new SendCall(player, formId, json));
}

sealed class SyntheticArgumentList(CommandArgument[] items) : IReadOnlyList<CommandArgument>
{
    public CommandArgument this[int index] => items[index];

    public int Count => items.Length;

    public IEnumerator<CommandArgument> GetEnumerator() =>
        ((IEnumerable<CommandArgument>)items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();
}
