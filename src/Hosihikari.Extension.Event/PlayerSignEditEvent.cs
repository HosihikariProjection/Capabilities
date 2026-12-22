using System.Collections.ObjectModel;
using Hosihikari.Extension.Abstractions;

namespace Hosihikari.Extension.Event;

/// <summary>A player edited a sign's text.</summary>
/// <remarks>
/// Published when the carrier receives a sign edit request; the event is observation-only and
/// cannot cancel or change the text. <see cref="Lines"/> is a snapshot copied at construction
/// with exactly four entries in row order; blank rows are empty strings.
/// </remarks>
public sealed class PlayerSignEditEvent : ExtensionEvent
{
    private const int LineCount = 4;

    /// <summary>Creates the event for an edited sign face.</summary>
    public PlayerSignEditEvent(
        IPlayerView player,
        string world,
        int x,
        int y,
        int z,
        SignFace face,
        IReadOnlyList<string> lines
    )
    {
        if (!Enum.IsDefined(face))
        {
            throw new ArgumentOutOfRangeException(nameof(face), face, "Unknown sign face.");
        }

        Player = player ?? throw new ArgumentNullException(nameof(player));
        World = world ?? throw new ArgumentNullException(nameof(world));
        X = x;
        Y = y;
        Z = z;
        Face = face;
        Lines = CopyLines(lines);
    }

    /// <summary>The player that edited the sign.</summary>
    public IPlayerView Player { get; }

    /// <summary>The world (dimension) name the sign is in.</summary>
    public string World { get; }

    /// <summary>The sign block's x coordinate.</summary>
    public int X { get; }

    /// <summary>The sign block's y coordinate.</summary>
    public int Y { get; }

    /// <summary>The sign block's z coordinate.</summary>
    public int Z { get; }

    /// <summary>The face whose text was edited.</summary>
    public SignFace Face { get; }

    /// <summary>
    /// The edited face's text lines in row order, exactly four entries; blank rows are empty
    /// strings. The list is a read-only snapshot copied at construction.
    /// </summary>
    public IReadOnlyList<string> Lines { get; }

    private static IReadOnlyList<string> CopyLines(IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (lines.Count != LineCount)
        {
            throw new ArgumentException("A sign has exactly four text lines.", nameof(lines));
        }

        var copy = new string[LineCount];
        for (var index = 0; index < copy.Length; index++)
        {
            copy[index] =
                lines[index]
                ?? throw new ArgumentException("Sign lines cannot be null.", nameof(lines));
        }

        return new ReadOnlyCollection<string>(copy);
    }
}
