using Rogue.Server.Enemies;
using Rogue.Server.Game;

namespace Rogue.Server.TemplateMethod;

/// <summary>
/// Template Method (GoF) — Abstract class.
/// <see cref="HandleDeath"/> fixes the order of the steps every enemy death goes through.
/// Subclasses fill in the steps that differ per enemy type (loot, experience)
/// and may override the optional hooks (death message, splitting).
/// </summary>
public abstract class EnemyDeathHandler
{
    /// <summary>
    /// The template method. Not virtual, so subclasses cannot change the order of the steps.
    /// </summary>
    public void HandleDeath(Enemy enemy, GameServer server)
    {
        AnnounceDeath(enemy);                      // hook

        foreach (LootItem item in GenerateLoot(enemy)) // primitive operation (abstract)
            server.DropLoot(item, enemy.X, enemy.Y);

        AwardExperience(enemy, server);            // common step

        if (ShouldSplit(enemy))                    // hook
            SpawnChildren(enemy, server);          // hook
    }

    // ── Primitive operations: every subclass must implement these ───────────────

    /// <summary>Items this enemy type drops.</summary>
    protected abstract IEnumerable<LootItem> GenerateLoot(Enemy enemy);

    /// <summary>Experience this enemy adds to the team's shared pool.</summary>
    protected abstract int ExperienceReward { get; }

    // ── Hooks: default behaviour that subclasses may override ───────────────────

    protected virtual void AnnounceDeath(Enemy enemy)
    {
        Console.WriteLine($"[Death] {enemy.EnemyType} enemy #{enemy.Id} died.");
    }

    protected virtual bool ShouldSplit(Enemy enemy) => false;

    protected virtual void SpawnChildren(Enemy enemy, GameServer server) { }

    // ── Common step: same for every enemy type ──────────────────────────────────

    private void AwardExperience(Enemy enemy, GameServer server)
    {
        // The experience belongs to the whole team (State pattern: the team's progress state decides what it does).
        server.Progress.GainExperience(ExperienceReward);
    }
}
