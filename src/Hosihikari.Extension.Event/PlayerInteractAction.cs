namespace Hosihikari.Extension.Event;

/// <summary>Which click triggered a player interaction, mirroring the carriers' native actions.</summary>
/// <remarks>
/// The values match Endstone's <c>PlayerInteractEvent::Action</c> one to one. Air clicks carry no
/// block; check <see cref="PlayerInteractEvent.HasBlock"/> before reading block fields.
/// </remarks>
public enum PlayerInteractAction
{
    /// <summary>The player left-clicked a block.</summary>
    LeftClickBlock = 0,

    /// <summary>The player right-clicked a block.</summary>
    RightClickBlock = 1,

    /// <summary>The player left-clicked into the air.</summary>
    LeftClickAir = 2,

    /// <summary>The player right-clicked into the air.</summary>
    RightClickAir = 3,
}
