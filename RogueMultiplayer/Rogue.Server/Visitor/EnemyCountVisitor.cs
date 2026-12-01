using Rogue.Server.Composite;

namespace Rogue.Server.Visitor;

/// <summary>
/// Concrete visitor 1: counts how many enemies a wave (or any part of it) will spawn.
/// The count is accumulated in the visitor while it walks the tree.
/// </summary>
public sealed class EnemyCountVisitor : ISpawnVisitor
{
    public int Count { get; private set; }

    public void Visit(EnemySpawnLeaf leaf) => Count++;

    public void Visit(SpawnGroup group)
    {
        foreach (var child in group.Children)
            child.Accept(this);
    }
}
