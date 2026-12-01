using Rogue.Server.Enemies;
using Rogue.Server.Visitor;

namespace Rogue.Server.Composite;

/// <summary>
/// Component (GoF Composite): a part of an enemy wave. It is either one enemy
/// (<see cref="EnemySpawnLeaf"/>) or a group of other parts (<see cref="SpawnGroup"/>).
/// The spawner treats both the same way: it only calls <see cref="Spawn"/> and <see cref="CountEnemies"/>.
///
/// Safe variant: Add/Remove exist only in <see cref="SpawnGroup"/>, so adding a child to a
/// single enemy is a compile error. (Transparent variant: move Add/Remove here as virtual
/// methods that throw, so every component has the same interface.)
/// </summary>
public abstract class SpawnComponent
{
    public string Name { get; }

    protected SpawnComponent(string name) => Name = name;

    /// <summary>Spawns every enemy of this part around (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public abstract void Spawn(EnemySpawner spawner, float x, float y);

    /// <summary>Number of enemies this part will spawn.</summary>
    public abstract int CountEnemies();

    /// <summary>Prints this part as a tree, indented by <paramref name="depth"/>.</summary>
    public abstract void Print(int depth = 0);

    /// <summary>
    /// Element.Accept (GoF Visitor): runs the visitor's operation on this part. It must be
    /// overridden in every subclass so that <c>this</c> has the concrete type and the right
    /// <c>Visit</c> overload is chosen (double dispatch). New operations on the wave tree are
    /// then added as new visitor classes, without changing the Composite classes again.
    /// </summary>
    public abstract void Accept(ISpawnVisitor visitor);
}
