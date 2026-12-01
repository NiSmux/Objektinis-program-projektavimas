using Rogue.Server.Composite;

namespace Rogue.Server.Visitor;

/// <summary>
/// Visitor (GoF): one operation over the enemy wave tree (Composite pattern).
/// There is one <c>Visit</c> overload per element class: <see cref="EnemySpawnLeaf"/> and
/// <see cref="SpawnGroup"/>. The element picks the overload in its <c>Accept</c> method
/// (double dispatch), so the visitor never needs <c>if (x is SpawnGroup)</c> checks.
///
/// Adding a new operation = adding a new visitor class (Open/Closed).
/// Adding a new element class = adding a new Visit overload to every visitor (the cost of Visitor).
/// </summary>
public interface ISpawnVisitor
{
    void Visit(EnemySpawnLeaf leaf);

    void Visit(SpawnGroup group);
}
