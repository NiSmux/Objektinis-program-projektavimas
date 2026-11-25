namespace Rogue.Server.Interpreter;

/// <summary>
/// Interpreter (GoF) — AbstractExpression.
/// Every node of the syntax tree interprets itself against the context.
/// Terminal expressions return a value (a number, a target, an enemy type);
/// command expressions return a short result message.
/// </summary>
public interface IExpression<out T>
{
    T Interpret(InterpreterContext context);
}
