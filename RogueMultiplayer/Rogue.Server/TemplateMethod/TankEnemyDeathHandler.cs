using Rogue.Server.Enemies;
using Rogue.Server.Game;
using Rogue.Shared.Models;

namespace Rogue.Server.TemplateMethod;

/// <summary>
/// Template Method — Concrete class: a Tank drops 3 coins and a health orb,
/// and uses the split hooks to break into two Basic enemies.
/// </summary>
public sealed class TankEnemyDeathHandler : EnemyDeathHandler
{
    private const int ChildCount = 2;

    protected override int ExperienceReward => 10;

    protected override IEnumerable<LootItem> GenerateLoot(Enemy enemy)
    {
        yield return new LootItem(LootType.Coin, amount: 3);
        yield return new LootItem(LootType.HealthOrb, amount: 30);
    }

    protected override bool ShouldSplit(Enemy enemy) => true;

    protected override void SpawnChildren(Enemy enemy, GameServer server)
    {
        int maxCoord = GameSettings.Instance.GridSize - 1;

        for (int i = 0; i < ChildCount; i++)
        {
            float offset = i == 0 ? -0.5f : 0.5f;
            float x = Math.Clamp(enemy.X + offset, 0, maxCoord);
            server.Spawner.Spawn(EnemyType.Basic, x, enemy.Y);
        }

        Console.WriteLine($"[Death] Tank #{enemy.Id} split into {ChildCount} Basic enemies!");
    }
}
