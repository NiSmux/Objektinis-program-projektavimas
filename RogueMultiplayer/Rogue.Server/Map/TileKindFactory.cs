using Rogue.Shared.Models;

namespace Rogue.Server.Map;

/// <summary>
/// FlyweightFactory (GoF): hands out the shared <see cref="TileKind"/> for a tile type.
/// The first request for a type creates the flyweight and stores it in the pool;
/// every later request returns the same object.
/// </summary>
public class TileKindFactory
{
    private readonly Dictionary<TileType, TileKind> _pool = new();
    private readonly object _lock = new();

    /// <summary>Pool used by the game's tiles.</summary>
    public static TileKindFactory Shared { get; } = new();

    /// <summary>How many flyweights this factory has created so far.</summary>
    public int CreatedCount
    {
        get { lock (_lock) return _pool.Count; }
    }

    /// <summary>Returns the shared flyweight for <paramref name="type"/>, creating it on first use.</summary>
    public TileKind Get(TileType type)
    {
        // Lock so two map builders on different threads never create the same kind twice.
        lock (_lock)
        {
            if (!_pool.TryGetValue(type, out var kind))
            {
                kind = Create(type);
                _pool[type] = kind;
            }
            return kind;
        }
    }

    private static TileKind Create(TileType type) => type switch
    {
        TileType.WaterWall  => new TileKind(type, isBlocking: true,  name: "Water wall",  glyph: '#'),
        TileType.LavaWall   => new TileKind(type, isBlocking: true,  name: "Lava wall",   glyph: '#'),
        TileType.WaterFloor => new TileKind(type, isBlocking: false, name: "Water floor", glyph: '~'),
        TileType.LavaFloor  => new TileKind(type, isBlocking: false, name: "Lava floor",  glyph: '~'),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown tile type.")
    };
}
