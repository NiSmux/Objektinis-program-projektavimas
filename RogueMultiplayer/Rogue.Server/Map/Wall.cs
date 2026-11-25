using Rogue.Shared.Models;

namespace Rogue.Server.Map;

/// <summary>Abstract product A: a solid tile that blocks movement.</summary>
public abstract class Wall : Tile
{
    protected Wall(TileType type) : base(type) { }
}