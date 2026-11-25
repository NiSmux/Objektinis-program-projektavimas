using Rogue.Shared.Models;

namespace Rogue.Server.Map;

/// <summary>
/// Flyweight (GoF): the data every tile of one type has in common (intrinsic state).
/// There is exactly one <see cref="TileKind"/> per <see cref="TileType"/>, shared by all
/// tiles of that type and obtained only through <see cref="TileKindFactory"/>.
/// It is immutable, so sharing it between tiles and threads is safe.
/// The position of a tile is extrinsic state: it stays in <see cref="Tile"/> and is
/// passed in to the operations below.
/// </summary>
public sealed class TileKind
{
    internal TileKind(TileType type, bool isBlocking, string name, char glyph)
    {
        Type = type;
        IsBlocking = isBlocking;
        Name = name;
        Glyph = glyph;
    }

    public TileType Type { get; }

    public bool IsBlocking { get; }

    /// <summary>Readable name, e.g. "Lava wall".</summary>
    public string Name { get; }

    /// <summary>Character used for this tile in text output.</summary>
    public char Glyph { get; }

    /// <summary>Operation with extrinsic state: builds the network snapshot for a tile at (x, y).</summary>
    public TileState ToState(int x, int y) => new()
    {
        X = x,
        Y = y,
        Type = Type
    };

    /// <summary>Operation with extrinsic state: describes a tile at (x, y).</summary>
    public string Describe(int x, int y) =>
        $"{Name} at ({x}, {y}){(IsBlocking ? ", blocks movement" : "")}";
}
