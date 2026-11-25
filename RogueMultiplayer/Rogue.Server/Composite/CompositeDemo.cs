using Rogue.Server.Enemies;
using Rogue.Shared.Models;

namespace Rogue.Server.Composite;

/// <summary>
/// Console demo of the Composite pattern: a single enemy and whole wave trees
/// are spawned through the same <see cref="SpawnComponent"/> methods.
/// Run with: dotnet run --project Rogue.Server -- --composite-demo
/// </summary>
public static class CompositeDemo
{
    public static void Run()
    {
        var spawner = new EnemySpawner(new EnemyPrototypeRegistry(new EnemyFactory())) { AutoSpawnEnabled = false };

        Console.WriteLine("=== 1. Leaf: one enemy ===\n");
        SpawnComponent single = new EnemySpawnLeaf(EnemyType.Tank);
        SpawnAndReport(single, spawner);

        Console.WriteLine("=== 2. Composite: wave 1 ===\n");
        SpawnAndReport(EnemyWaves.Create(1), spawner);

        Console.WriteLine("=== 3. Composite inside composite: wave 3 ===\n");
        SpawnAndReport(EnemyWaves.Create(3), spawner);

        Console.WriteLine("=== 4. Changing the tree: remove the tank squad from wave 3 ===\n");
        var wave = EnemyWaves.Create(3);
        var squad = wave.Children.First(c => c.Name == "Tank squad");
        wave.Remove(squad);
        wave.Print();
        Console.WriteLine();
        // Safe variant: new EnemySpawnLeaf(EnemyType.Fast).Add(...) does not compile - a leaf has no Add.
    }

    private static void SpawnAndReport(SpawnComponent part, EnemySpawner spawner)
    {
        // The client code is the same for a leaf and a composite.
        part.Print();
        int before = spawner.Enemies.Count;
        part.Spawn(spawner, 4f, 4f);
        Console.WriteLine($"  CountEnemies() = {part.CountEnemies()}, actually spawned: {spawner.Enemies.Count - before}\n");
    }
}
