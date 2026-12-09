using Rogue.Server.Game;

namespace Rogue.Server.Mediator;

/// <summary>
/// Concrete mediator: holds the team components and all the rules about how they
/// affect each other. Without it the life monitor would have to know the streak
/// tracker, the spawn controller and the alert system directly.
/// </summary>
public class TeamMediator : ITeamMediator
{
    private readonly Func<IReadOnlyCollection<ConnectedClient>> _getClients;

    public PlayerLifeMonitor LifeMonitor { get; }
    public KillStreakTracker KillStreak { get; }
    public SpawnPauseController SpawnControl { get; }
    public TeamAlertSystem Alerts { get; }

    public TeamMediator(Func<IReadOnlyCollection<ConnectedClient>> getClients,
                        PlayerLifeMonitor lifeMonitor,
                        KillStreakTracker killStreak,
                        SpawnPauseController spawnControl,
                        TeamAlertSystem alerts)
    {
        _getClients = getClients;
        LifeMonitor = lifeMonitor;
        KillStreak = killStreak;
        SpawnControl = spawnControl;
        Alerts = alerts;

        foreach (TeamComponent component in new TeamComponent[] { lifeMonitor, killStreak, spawnControl, alerts })
            component.SetMediator(this);
    }

    public void Notify(TeamComponent sender, TeamEvent teamEvent, int playerId = 0)
    {
        var clients = _getClients();

        switch (teamEvent)
        {
            case TeamEvent.PlayerDowned:
                KillStreak.Reset();
                Alerts.Send(clients.Where(c => c.State.Id != playerId), $"Player {playerId} is down!");

                if (LifeMonitor.AliveCount == 0)
                {
                    SpawnControl.Pause();
                    Alerts.Send(clients, "Team down - enemy spawning paused");
                }
                break;

            case TeamEvent.PlayerRespawned:
                if (SpawnControl.IsPaused)
                {
                    SpawnControl.Resume();
                    Alerts.Send(clients, "Spawning resumed");
                }
                Alerts.Send(clients.Where(c => c.State.Id != playerId), $"Player {playerId} is back!");
                break;

            case TeamEvent.StreakReached:
                var living = clients.Where(c => c.State.Health > 0f).ToList();
                foreach (var client in living)
                    client.State.Shield = client.State.MaxShield;
                Alerts.Send(living, $"{KillStreak.Streak} kill streak! Shields restored");
                break;
        }
    }
}
