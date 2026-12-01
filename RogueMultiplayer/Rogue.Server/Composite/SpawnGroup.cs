using Rogue.Server.Enemies;
using Rogue.Server.Visitor;

namespace Rogue.Server.Composite;

/// <summary>
/// Composite (GoF Composite): a group of spawn parts - single enemies or other groups.
/// Every operation is passed on to all children, so a whole wave is spawned with one call.
/// </summary>
public class SpawnGroup : SpawnComponent
{
    private readonly List<SpawnComponent> _children = new();

    /// <summary>
    /// When true, the group's members appear together around one spot (a pack);
    /// when false, each member picks its own random free spot on the map.
    /// </summary>
    public bool Together { get; }

    public SpawnGroup(string name, bool together = true) : base(name) => Together = together;

    public IReadOnlyList<SpawnComponent> Children => _children;

    public SpawnGroup Add(SpawnComponent child)
    {
        _children.Add(child);
        return this;
    }

    public bool Remove(SpawnComponent child) => _children.Remove(child);

    public override void Spawn(EnemySpawner spawner, float x, float y)
    {
        foreach (var child in _children)
        {
            if (Together)
            {
                child.Spawn(spawner, x, y);
            }
            else
            {
                var (freeX, freeY) = spawner.RandomFreePosition();
                child.Spawn(spawner, freeX, freeY);
            }
        }
    }

    // Here 'this' is a SpawnGroup, so visitor.Visit(SpawnGroup) is called.
    public override void Accept(ISpawnVisitor visitor) => visitor.Visit(this);

    public override int CountEnemies() => _children.Sum(c => c.CountEnemies());

    public override void Print(int depth = 0)
    {
        Console.WriteLine($"{new string(' ', depth * 2)}+ {Name} ({CountEnemies()} enemies)");
        foreach (var child in _children)
            child.Print(depth + 1);
    }
}
