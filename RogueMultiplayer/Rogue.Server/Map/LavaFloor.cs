using Rogue.Shared.Models;

namespace Rogue.Server.Map;

/// <summary>Cooled magma rock you can walk on.</summary>
public class LavaFloor : Floor
{
    public LavaFloor() : base(TileType.LavaFloor) { }
}