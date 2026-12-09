namespace Rogue.Server.Mediator;

/// <summary>Events the team components report to the mediator.</summary>
public enum TeamEvent
{
    PlayerDowned,
    PlayerRespawned,
    StreakReached
}

/// <summary>
/// Mediator (GoF): the only thing a <see cref="TeamComponent"/> talks to.
/// Components report what happened; the mediator decides who else has to react.
/// </summary>
public interface ITeamMediator
{
    void Notify(TeamComponent sender, TeamEvent teamEvent, int playerId = 0);
}
