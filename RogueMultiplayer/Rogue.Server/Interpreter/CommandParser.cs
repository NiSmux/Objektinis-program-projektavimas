using Rogue.Shared.Models;

namespace Rogue.Server.Interpreter;

/// <summary>
/// Turns a line of text into a syntax tree of expressions (the "client" of the Interpreter pattern).
///
/// Grammar:
///   script    := command { ";" command }
///   command   := spawn | kill | heal | hit | coins | autospawn | status | help | repeat
///   spawn     := "spawn" enemyType [number]
///   kill      := "kill" ("all" | enemyType)
///   heal      := "heal" target number
///   hit       := "hit" target number
///   coins     := "coins" target number
///   autospawn := "autospawn" [switch]
///   repeat    := "repeat" number command
///   switch    := "on" | "off"
///   target    := "all" | number
///   enemyType := "basic" | "fast" | "tank"
/// </summary>
public sealed class CommandParser
{
    private List<string> _tokens = new();
    private int _position;

    public IExpression<string> Parse(string input)
    {
        _tokens = Tokenize(input);
        _position = 0;

        var commands = new List<IExpression<string>> { ParseCommand() };
        while (TryConsume(";"))
        {
            if (AtEnd) break; // allow a trailing ';'
            commands.Add(ParseCommand());
        }

        if (!AtEnd)
            throw new InterpreterException($"Unexpected '{Peek()}'.");

        return commands.Count == 1 ? commands[0] : new SequenceExpression(commands);
    }

    private IExpression<string> ParseCommand()
    {
        string word = Next("a command");

        return word switch
        {
            "spawn"  => new SpawnExpression(ParseEnemyType(),
                                            IsNumberNext() ? ParseNumber() : new NumberExpression(1)),
            "kill"   => new KillExpression(TryConsume("all") ? null : ParseEnemyType()),
            "heal"   => new HealExpression(ParseTarget(), ParseNumber()),
            "hit"    => new HitExpression(ParseTarget(), ParseNumber()),
            "coins"  => new CoinsExpression(ParseTarget(), ParseNumber()),
            "autospawn" => new AutoSpawnExpression(ParseOptionalSwitch()),
            "status" => new StatusExpression(),
            "help"   => new HelpExpression(),
            "repeat" => new RepeatExpression(ParseNumber(), ParseCommand()),
            _ => throw new InterpreterException($"Unknown command '{word}'. Type 'help'.")
        };
    }

    private EnemyTypeExpression ParseEnemyType()
    {
        string word = Next("an enemy type");
        return word switch
        {
            "basic" => new EnemyTypeExpression(EnemyType.Basic),
            "fast"  => new EnemyTypeExpression(EnemyType.Fast),
            "tank"  => new EnemyTypeExpression(EnemyType.Tank),
            _ => throw new InterpreterException($"Unknown enemy type '{word}' (basic, fast, tank).")
        };
    }

    private TargetExpression ParseTarget()
    {
        if (TryConsume("all"))
            return TargetExpression.All();

        string word = Next("'all' or a player id");
        if (!int.TryParse(word, out int id))
            throw new InterpreterException($"Expected 'all' or a player id, got '{word}'.");

        return TargetExpression.Player(id);
    }

    private SwitchExpression? ParseOptionalSwitch()
    {
        if (TryConsume("on")) return new SwitchExpression(true);
        if (TryConsume("off")) return new SwitchExpression(false);

        if (!AtEnd && Peek() != ";")
            throw new InterpreterException($"Expected 'on' or 'off', got '{Peek()}'.");

        return null;
    }

    private NumberExpression ParseNumber()
    {
        string word = Next("a number");
        if (!int.TryParse(word, out int value) || value < 0)
            throw new InterpreterException($"Expected a positive number, got '{word}'.");

        return new NumberExpression(value);
    }

    // ── Token helpers ───────────────────────────────────────────────────────────

    private static List<string> Tokenize(string input) =>
        input.ToLowerInvariant()
             .Replace(";", " ; ")
             .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
             .ToList();

    private bool AtEnd => _position >= _tokens.Count;

    private string? Peek() => AtEnd ? null : _tokens[_position];

    private bool IsNumberNext() => int.TryParse(Peek(), out _);

    private string Next(string expected)
    {
        if (AtEnd)
            throw new InterpreterException($"Expected {expected}, but the command ended.");

        return _tokens[_position++];
    }

    private bool TryConsume(string token)
    {
        if (Peek() != token)
            return false;

        _position++;
        return true;
    }
}
