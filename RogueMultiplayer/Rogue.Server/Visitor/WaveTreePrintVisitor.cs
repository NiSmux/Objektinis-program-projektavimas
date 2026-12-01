using System.Text;
using Rogue.Server.Composite;

namespace Rogue.Server.Visitor;

/// <summary>
/// Concrete visitor 2: builds a text tree of a wave. Groups and single enemies are
/// drawn differently, which is exactly what the two Visit overloads are for.
/// </summary>
public sealed class WaveTreePrintVisitor : ISpawnVisitor
{
    private readonly StringBuilder _text = new();
    private int _depth;

    public string Result => _text.ToString();

    public void Visit(EnemySpawnLeaf leaf) =>
        _text.AppendLine($"{Indent()}- {leaf.Type}");

    public void Visit(SpawnGroup group)
    {
        // Another visitor is reused to get the size of this group.
        var counter = new EnemyCountVisitor();
        group.Accept(counter);

        string placement = group.Together ? "pack" : "spread out";
        _text.AppendLine($"{Indent()}+ {group.Name} ({counter.Count} enemies, {placement})");

        _depth++;
        foreach (var child in group.Children)
            child.Accept(this);
        _depth--;
    }

    private string Indent() => new(' ', _depth * 2);
}
