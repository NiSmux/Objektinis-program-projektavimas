using Rogue.Server.Enemies;
using Rogue.Server.Visitor;
using Rogue.Shared.Models;

namespace Rogue.Server.Composite;

/// <summary>
/// Leaf (GoF Composite): a single enemy of one type. It has no children.
/// </summary>
public class EnemySpawnLeaf : SpawnComponent
{
    public EnemyType Type { get; }

    public EnemySpawnLeaf(EnemyType type) : base(type.ToString()) => Type = type;

    public override void Spawn(EnemySpawner spawner, float x, float y) => spawner.SpawnNear(Type, x, y);

    // Here 'this' is an EnemySpawnLeaf, so visitor.Visit(EnemySpawnLeaf) is called.
    public override void Accept(ISpawnVisitor visitor) => visitor.Visit(this);

    public override int CountEnemies() => 1;

    public override void Print(int depth = 0) =>
        Console.WriteLine($"{new string(' ', depth * 2)}- {Name}");
}
