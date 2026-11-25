namespace Rogue.Server.ChainOfResponsibility;

/// <summary>
/// Chain of Responsibility (GoF) — Handler.
/// Each handler either deals with the damage request and stops,
/// or changes it and passes it to the next handler.
/// The sender (<c>GameServer</c>) only knows the first handler.
/// </summary>
public abstract class DamageHandler
{
    /// <summary>Seconds a player can't be hit again after a hit or a dodge.</summary>
    public const float InvulnerabilityDuration = 1.0f;

    private DamageHandler? _next;

    /// <summary>Links the next handler and returns it, so calls can be chained.</summary>
    public DamageHandler SetNext(DamageHandler next)
    {
        _next = next;
        return next;
    }

    public abstract void Handle(DamageRequest request);

    /// <summary>Passes the request on. Does nothing at the end of the chain.</summary>
    protected void PassToNext(DamageRequest request)
    {
        _next?.Handle(request);
    }
}
