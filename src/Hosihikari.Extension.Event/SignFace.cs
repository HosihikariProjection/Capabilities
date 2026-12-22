namespace Hosihikari.Extension.Event;

/// <summary>Which face of a sign's text was edited.</summary>
/// <remarks>
/// Signs carry two independent text faces: the front seen from the placed side and the back seen
/// from behind it. The values follow the carrier's sign text faces one to one.
/// </remarks>
public enum SignFace
{
    /// <summary>The front face of the sign.</summary>
    Front = 0,

    /// <summary>The back face of the sign.</summary>
    Back = 1,
}
