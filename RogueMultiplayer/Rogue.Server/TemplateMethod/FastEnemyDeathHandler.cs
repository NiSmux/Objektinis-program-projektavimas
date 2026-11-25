using Rogue.Server.Enemies;
using Rogue.Shared.Models;

namespace Rogue.Server.TemplateMethod;

/// <summary>
/// Template Method — Concrete class: a Fast enemy drops a coin and,
/// with a 30% chance, a health orb. Also overrides the death message hook.
/// </summary>
public sealed class FastEnemyDeathHandler : EnemyDeathHandler
{
    private const double HealthOrbChance = 0.3;

    protected override int ExperienceReward => 15;

    protected override IEnumerable<LootItem> GenerateLoot(Enemy enemy)
    {
        yield return new LootItem(LootType.Coin);

        if (Random.Shared.NextDouble() < HealthOrbChance)
            yield return new LootItem(LootType.HealthOrb, amount: 20);
    }

    protected override void AnnounceDeath(Enemy enemy)
    {
        Console.WriteLine($"[Death] Fast enemy #{enemy.Id} was caught!");
    }
}
