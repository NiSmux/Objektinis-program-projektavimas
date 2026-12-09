namespace Rogue.Server.Mediator;

/// <summary>
/// Colleague base class (GoF Mediator). A component knows only its mediator,
/// never the other components.
/// </summary>
public abstract class TeamComponent
{
    protected ITeamMediator? Mediator { get; private set; }

    public void SetMediator(ITeamMediator mediator) => Mediator = mediator;
}
