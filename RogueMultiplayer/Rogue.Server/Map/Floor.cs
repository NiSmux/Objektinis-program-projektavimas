using Rogue.Shared.Models;

namespace Rogue.Server.Map;

/// <summary>Abstract product B: a walkable decorative tile.</summary>
public abstract class Floor : Tile
{
    protected Floor(TileType type) : base(type) { }
}