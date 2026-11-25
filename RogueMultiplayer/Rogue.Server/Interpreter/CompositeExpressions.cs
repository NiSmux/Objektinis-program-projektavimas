namespace Rogue.Server.Interpreter;

// Interpreter (GoF) — NonterminalExpressions that contain other commands,
// which is what makes the syntax tree recursive.

/// <summary>repeat := "repeat" number command</summary>
public sealed class RepeatExpression : IExpression<string>
{
    private const int MaxRepeats = 50;

    private readonly IExpression<int> _times;
    private readonly IExpression<string> _body;

    public RepeatExpression(IExpression<int> times, IExpression<string> body)
    {
        _times = times;
        _body = body;
    }

    public string Interpret(InterpreterContext context)
    {
        int times = _times.Interpret(context);
        if (times > MaxRepeats)
            throw new InterpreterException($"repeat is limited to {MaxRepeats} times.");

        var results = new List<string>();
        for (int i = 0; i < times; i++)
            results.Add(_body.Interpret(context));

        return string.Join(Environment.NewLine, results);
    }
}

/// <summary>script := command { ";" command }</summary>
public sealed class SequenceExpression : IExpression<string>
{
    private readonly IReadOnlyList<IExpression<string>> _commands;

    public SequenceExpression(IReadOnlyList<IExpression<string>> commands) => _commands = commands;

    public string Interpret(InterpreterContext context) =>
        string.Join(Environment.NewLine, _commands.Select(c => c.Interpret(context)));
}
