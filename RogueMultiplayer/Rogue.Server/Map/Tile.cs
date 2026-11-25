using Rogue.Shared.Models;

namespace Rogue.Server.Map;

/// <summary>
/// Base class for every map tile (abstract product).
/// Flyweight client: the tile keeps only its own position (extrinsic state);
/// everything shared by its type lives in the flyweight <see cref="Kind"/>.
/// </summary>
public abstract class Tile
{
    protected Tile(TileType type) => Kind = TileKindFactory.Shared.Get(type);

    public int X { get; set; }

    public int Y { get; set; }

    /// <summary>Shared data of this tile's type (one object per type, not per tile).</summary>
    public TileKind Kind { get; }

    public TileType Type => Kind.Type;

    public bool IsBlocking => Kind.IsBlocking;

    public TileState ToState() => Kind.ToState(X, Y);
}