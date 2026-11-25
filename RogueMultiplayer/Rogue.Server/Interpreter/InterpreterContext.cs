using Rogue.Server.Game;

namespace Rogue.Server.Interpreter;

/// <summary>
/// Interpreter (GoF) — Context: global information the expressions need while being interpreted
/// (the running game server and where to write results).
/// </summary>
public sealed class InterpreterContext
{
    public InterpreterContext(GameServer server, TextWriter output)
    {
        Server = server;
        Output = output;
    }

    public GameServer Server { get; }

    public TextWriter Output { get; }
}

/// <summary>Thrown by the parser or an expression when a command can't be understood or run.</summary>
public sealed class InterpreterException : Exception
{
    public InterpreterException(string message) : base(message) { }
}
