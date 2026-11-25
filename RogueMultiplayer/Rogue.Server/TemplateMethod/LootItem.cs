using Rogue.Shared.Models;

namespace Rogue.Server.TemplateMethod;

/// <summary>An item lying on the map after an enemy died. Picked up by walking over it.</summary>
public class LootItem
{
    public LootItem(LootType type, int amount = 1)
    {
        Type = type;
        Amount = amount;
    }

    public int Id { get; set; }

    public float X { get; set; }

    public float Y { get; set; }

    public LootType Type { get; }

    /// <summary>Coins for <see cref="LootType.Coin"/>, HP for <see cref="LootType.HealthOrb"/>.</summary>
    public int Amount { get; }

    /// <summary>Seconds the item has been on the ground.</summary>
    public float Age { get; set; }

    public LootState ToState() => new() { Id = Id, X = X, Y = Y, Type = Type };
}
