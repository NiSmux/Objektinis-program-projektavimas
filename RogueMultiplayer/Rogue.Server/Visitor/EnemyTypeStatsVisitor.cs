using Rogue.Server.Composite;
using Rogue.Shared.Models;

namespace Rogue.Server.Visitor;

/// <summary>
/// Concrete visitor 3: counts enemies of each <see cref="EnemyType"/> and the number of
/// groups and the deepest nesting level in a wave.
/// </summary>
public sealed class EnemyTypeStatsVisitor : ISpawnVisitor
{
    private readonly Dictionary<EnemyType, int> _byType = new();
    private int _depth;

    public IReadOnlyDictionary<EnemyType, int> ByType => _byType;
    public int GroupCount { get; private set; }
    public int MaxDepth { get; private set; }

    public void Visit(EnemySpawnLeaf leaf)
    {
        _byType[leaf.Type] = _byType.GetValueOrDefault(leaf.Type) + 1;
        MaxDepth = Math.Max(MaxDepth, _depth);
    }

    public void Visit(SpawnGroup group)
    {
        GroupCount++;
        _depth++;
        foreach (var child in group.Children)
            child.Accept(this);
        _depth--;
    }

    public override string ToString() =>
        string.Join(", ", Enum.GetValues<EnemyType>().Select(t => $"{t}: {_byType.GetValueOrDefault(t)}"))
        + $" | groups: {GroupCount}, max depth: {MaxDepth}";
}
