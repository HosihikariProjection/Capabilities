namespace Hosihikari.Extension.Event;

/// <summary>The face of a block involved in an interaction.</summary>
/// <remarks>
/// The values match Endstone's <c>BlockFace</c> and the carriers' <c>FacingID</c> values. An air
/// interaction, or a carrier that did not report a face, uses <see cref="Unknown"/>.
/// </remarks>
public enum BlockFace
{
    /// <summary>The block's bottom face.</summary>
    Down = 0,

    /// <summary>The block's top face.</summary>
    Up = 1,

    /// <summary>The block's north face.</summary>
    North = 2,

    /// <summary>The block's south face.</summary>
    South = 3,

    /// <summary>The block's west face.</summary>
    West = 4,

    /// <summary>The block's east face.</summary>
    East = 5,

    /// <summary>The carrier did not report a face, or the interaction targeted the air.</summary>
    Unknown = -1,
}
