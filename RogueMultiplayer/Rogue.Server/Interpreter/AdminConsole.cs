using Rogue.Server.Game;

namespace Rogue.Server.Interpreter;

/// <summary>
/// Reads admin commands typed into the server console window, parses them into
/// an expression tree and interprets it on the game loop thread.
/// </summary>
public sealed class AdminConsole
{
    private readonly GameServer _server;
    private readonly CommandParser _parser = new();

    public AdminConsole(GameServer server) => _server = server;

    /// <summary>Starts reading console input on a background thread.</summary>
    public void Start()
    {
        Console.WriteLine("Admin console ready. Type 'help' for commands.");
        _ = Task.Run(ReadLoop);
    }

    private void ReadLoop()
    {
        while (true)
        {
            string? line = Console.ReadLine();
            if (line is null)
                return; // no console attached (input closed)

            if (string.IsNullOrWhiteSpace(line))
                continue;

            Execute(line);
        }
    }

    /// <summary>Parses one line now; interprets it on the next game tick so it never races the game loop.</summary>
    public void Execute(string line)
    {
        IExpression<string> expression;
        try
        {
            expression = _parser.Parse(line);
        }
        catch (InterpreterException ex)
        {
            Console.WriteLine($"[Console] Error: {ex.Message}");
            return;
        }

        _server.EnqueueAction(() =>
        {
            try
            {
                var context = new InterpreterContext(_server, Console.Out);
                context.Output.WriteLine($"[Console] {expression.Interpret(context)}");
            }
            catch (InterpreterException ex)
            {
                Console.WriteLine($"[Console] Error: {ex.Message}");
            }
        });
    }
}
