using Rogue.Server.Composite;
using Rogue.Shared.Models;

namespace Rogue.Server.Visitor;

/// <summary>
/// Concrete visitor 4: rates how dangerous a wave is. Each enemy type has a threat value,
/// and a pack (group that spawns together) is worth 25% more, because its enemies
/// attack the player at the same time. Used by the spawner to log every wave.
/// </summary>
public sealed class ThreatScoreVisitor : ISpawnVisitor
{
    private const float PackBonus = 1.25f;

    private float _multiplier = 1f;

    public float Score { get; private set; }

    public string Rating => Score switch
    {
        < 8f => "Easy",
        < 16f => "Medium",
        _ => "Hard"
    };

    public void Visit(EnemySpawnLeaf leaf) => Score += ThreatOf(leaf.Type) * _multiplier;

    public void Visit(SpawnGroup group)
    {
        float previous = _multiplier;
        if (group.Together)
            _multiplier *= PackBonus;

        foreach (var child in group.Children)
            child.Accept(this);

        _multiplier = previous;
    }

    private static float ThreatOf(EnemyType type) => type switch
    {
        EnemyType.Tank => 3f,
        EnemyType.Fast => 2f,
        _ => 1f
    };
}
