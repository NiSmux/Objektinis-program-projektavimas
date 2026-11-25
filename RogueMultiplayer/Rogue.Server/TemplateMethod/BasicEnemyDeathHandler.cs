using Rogue.Server.Enemies;
using Rogue.Shared.Models;

namespace Rogue.Server.TemplateMethod;

/// <summary>Template Method — Concrete class: a Basic enemy drops one coin.</summary>
public sealed class BasicEnemyDeathHandler : EnemyDeathHandler
{
    protected override int ExperienceReward => 10;

    protected override IEnumerable<LootItem> GenerateLoot(Enemy enemy)
    {
        yield return new LootItem(LootType.Coin);
    }
}
