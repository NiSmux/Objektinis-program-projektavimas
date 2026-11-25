using Rogue.Shared.Models;

namespace Rogue.Server.Composite;

/// <summary>
/// Builds the enemy wave tree for a given wave number. Later waves get more and bigger packs.
/// </summary>
public static class EnemyWaves
{
    public static SpawnGroup Create(int waveNumber)
    {
        // Spread out: each pack appears in a different place on the map.
        var wave = new SpawnGroup($"Wave {waveNumber}", together: false);

        // Runners: a pack of fast enemies (grows with the wave number, max 4).
        var runners = new SpawnGroup("Runner pack");
        for (int i = 0; i < Math.Min(1 + waveNumber, 4); i++)
            runners.Add(new EnemySpawnLeaf(EnemyType.Fast));
        wave.Add(runners);

        // From wave 2: a tank guarded by basic enemies (a group inside the group).
        if (waveNumber >= 2)
        {
            var guards = new SpawnGroup("Guards")
                .Add(new EnemySpawnLeaf(EnemyType.Basic))
                .Add(new EnemySpawnLeaf(EnemyType.Basic));

            wave.Add(new SpawnGroup("Tank squad")
                .Add(new EnemySpawnLeaf(EnemyType.Tank))
                .Add(guards));
        }

        // A single enemy is also a valid part of a wave - the leaf and the group are used the same way.
        wave.Add(new EnemySpawnLeaf(EnemyType.Basic));

        return wave;
    }
}
