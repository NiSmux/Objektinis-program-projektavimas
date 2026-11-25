using Rogue.Shared.Models;

namespace Rogue.Server.Interpreter;

// Interpreter (GoF) — NonterminalExpressions: one class per grammar rule.
// Each holds its sub-expressions and interprets them to do its job.

/// <summary>spawn := "spawn" enemyType [number]</summary>
public sealed class SpawnExpression : IExpression<string>
{
    private readonly IExpression<EnemyType> _type;
    private readonly IExpression<int> _count;

    public SpawnExpression(IExpression<EnemyType> type, IExpression<int> count)
    {
        _type = type;
        _count = count;
    }

    public string Interpret(InterpreterContext context)
    {
        EnemyType type = _type.Interpret(context);
        int count = _count.Interpret(context);

        for (int i = 0; i < count; i++)
            context.Server.Spawner.SpawnRandom(type);

        return $"Spawned {count} {type} enemy(s).";
    }
}

/// <summary>kill := "kill" ("all" | enemyType)</summary>
public sealed class KillExpression : IExpression<string>
{
    private readonly IExpression<EnemyType>? _type; // null means every enemy

    public KillExpression(IExpression<EnemyType>? type) => _type = type;

    public string Interpret(InterpreterContext context)
    {
        EnemyType? type = _type?.Interpret(context);

        // Setting health to 0 lets the normal death handling (loot, XP, tank split) run on the next tick.
        var victims = context.Server.Spawner.Enemies
            .Where(e => e.Health > 0 && (type is null || e.EnemyType == type))
            .ToList();

        foreach (var enemy in victims)
            enemy.Health = 0f;

        return type is null
            ? $"Killed {victims.Count} enemy(s)."
            : $"Killed {victims.Count} {type} enemy(s).";
    }
}

/// <summary>heal := "heal" target number</summary>
public sealed class HealExpression : IExpression<string>
{
    private readonly TargetExpression _target;
    private readonly IExpression<int> _amount;

    public HealExpression(TargetExpression target, IExpression<int> amount)
    {
        _target = target;
        _amount = amount;
    }

    public string Interpret(InterpreterContext context)
    {
        int amount = _amount.Interpret(context);
        var clients = _target.Interpret(context);

        foreach (var client in clients)
            client.State.Health = MathF.Min(client.State.MaxHealth, client.State.Health + amount);

        return $"Healed {_target} by {amount} HP.";
    }
}

/// <summary>hit := "hit" target number — the damage goes through the damage chain.</summary>
public sealed class HitExpression : IExpression<string>
{
    private readonly TargetExpression _target;
    private readonly IExpression<int> _amount;

    public HitExpression(TargetExpression target, IExpression<int> amount)
    {
        _target = target;
        _amount = amount;
    }

    public string Interpret(InterpreterContext context)
    {
        int amount = _amount.Interpret(context);
        var results = _target.Interpret(context)
            .Select(c => $"player {c.State.Id}: {context.Server.ApplyDamage(c, amount)}");

        return $"Hit {_target} for {amount} -> " + string.Join(", ", results);
    }
}

/// <summary>coins := "coins" target number</summary>
public sealed class CoinsExpression : IExpression<string>
{
    private readonly TargetExpression _target;
    private readonly IExpression<int> _amount;

    public CoinsExpression(TargetExpression target, IExpression<int> amount)
    {
        _target = target;
        _amount = amount;
    }

    public string Interpret(InterpreterContext context)
    {
        int amount = _amount.Interpret(context);
        foreach (var client in _target.Interpret(context))
            client.State.Coins += amount;

        return $"Gave {amount} coin(s) to {_target}.";
    }
}

/// <summary>autospawn := "autospawn" [switch] — without a switch it only shows the current setting.</summary>
public sealed class AutoSpawnExpression : IExpression<string>
{
    private readonly IExpression<bool>? _switch;

    public AutoSpawnExpression(IExpression<bool>? @switch) => _switch = @switch;

    public string Interpret(InterpreterContext context)
    {
        var spawner = context.Server.Spawner;

        if (_switch is not null)
            spawner.AutoSpawnEnabled = _switch.Interpret(context);

        return $"Automatic enemy spawning is {(spawner.AutoSpawnEnabled ? "ON" : "OFF")}.";
    }
}

/// <summary>status := "status"</summary>
public sealed class StatusExpression : IExpression<string>
{
    public string Interpret(InterpreterContext context)
    {
        var server = context.Server;
        var lines = new List<string>
        {
            $"Enemies: {server.Spawner.Enemies.Count} | Loot on ground: {server.GetLootSnapshot().Count} | " +
            $"Auto spawn: {(server.Spawner.AutoSpawnEnabled ? "ON" : "OFF")}"
        };

        lines.AddRange(server.GetSnapshot().Select(p =>
            $"  Player {p.Id}: HP {p.Health:0}/{p.MaxHealth:0}, Shield {p.Shield:0}, " +
            $"Coins {p.Coins}, XP {p.Experience}, Pos ({p.X:0.0}, {p.Y:0.0})"));

        return string.Join(Environment.NewLine, lines);
    }
}

/// <summary>help := "help"</summary>
public sealed class HelpExpression : IExpression<string>
{
    public string Interpret(InterpreterContext context) =>
        """
        Commands (separate several with ';'):
          spawn <basic|fast|tank> [count]   spawn enemies
          kill <all|basic|fast|tank>        kill enemies (they drop loot)
          heal <all|playerId> <amount>      restore HP
          hit <all|playerId> <amount>       damage through the damage chain
          coins <all|playerId> <amount>     give coins
          autospawn [on|off]                turn automatic enemy spawning on/off
          status                            show players and enemies
          repeat <count> <command>          run a command several times
          help                              show this list
        Example: spawn tank 2; repeat 3 hit all 5; status
        """;
}
