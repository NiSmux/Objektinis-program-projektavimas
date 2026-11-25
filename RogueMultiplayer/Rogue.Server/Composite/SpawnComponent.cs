using Rogue.Server.Enemies;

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
}
