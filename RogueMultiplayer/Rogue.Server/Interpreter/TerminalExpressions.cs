using Rogue.Server.Game;
using Rogue.Shared.Models;

namespace Rogue.Server.Interpreter;

// Interpreter (GoF) — TerminalExpressions: the leaves of the syntax tree.
// Each one stands for a single word of the command language.

/// <summary>number := digits</summary>
public sealed class NumberExpression : IExpression<int>
{
    private readonly int _value;

    public NumberExpression(int value) => _value = value;

    public int Interpret(InterpreterContext context) => _value;
}

/// <summary>enemyType := "basic" | "fast" | "tank"</summary>
public sealed class EnemyTypeExpression : IExpression<EnemyType>
{
    private readonly EnemyType _type;

    public EnemyTypeExpression(EnemyType type) => _type = type;

    public EnemyType Interpret(InterpreterContext context) => _type;
}

/// <summary>switch := "on" | "off"</summary>
public sealed class SwitchExpression : IExpression<bool>
{
    private readonly bool _on;

    public SwitchExpression(bool on) => _on = on;

    public bool Interpret(InterpreterContext context) => _on;
}

/// <summary>target := "all" | playerId — resolves to the matching connected players.</summary>
public sealed class TargetExpression : IExpression<IReadOnlyList<ConnectedClient>>
{
    private readonly int? _playerId; // null means "all"

    private TargetExpression(int? playerId) => _playerId = playerId;

    public static TargetExpression All() => new(null);

    public static TargetExpression Player(int id) => new(id);

    public IReadOnlyList<ConnectedClient> Interpret(InterpreterContext context)
    {
        var clients = context.Server.Clients.Values;

        if (_playerId is null)
            return clients.ToList();

        var match = clients.Where(c => c.State.Id == _playerId).ToList();
        if (match.Count == 0)
            throw new InterpreterException($"No connected player with id {_playerId}.");

        return match;
    }

    public override string ToString() => _playerId is null ? "all players" : $"player {_playerId}";
}
