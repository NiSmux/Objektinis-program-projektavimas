using Rogue.Server.Game;
using Rogue.Shared.Models;

namespace Rogue.Server.Mediator;

/// <summary>
/// Console demo of the Mediator pattern: two players, kills and deaths; the components
/// never call each other, the mediator coordinates every reaction.
/// Run with: dotnet run --project Rogue.Server -- --mediator-demo
/// </summary>
public static class MediatorDemo
{
    public static void Run()
    {
        var p1 = new ConnectedClient(new PlayerState { Id = 1, Health = 100, MaxHealth = 100, Shield = 5, MaxShield = 20 });
        var p2 = new ConnectedClient(new PlayerState { Id = 2, Health = 100, MaxHealth = 100, Shield = 3, MaxShield = 20 });
        var clients = new List<ConnectedClient> { p1, p2 };

        var team = new TeamMediator(() => clients,
                                    new PlayerLifeMonitor(), new KillStreakTracker(),
                                    new SpawnPauseController(), new TeamAlertSystem());
        team.LifeMonitor.Update(clients);

        Console.WriteLine("=== 1. The team kills 10 enemies in a row ===\n");
        for (int i = 0; i < KillStreakTracker.StreakSize; i++)
            team.KillStreak.AddKill();
        Print(team, clients);

        Console.WriteLine("\n=== 2. Player 1 dies ===\n");
        p1.State.Health = 0;
        team.LifeMonitor.Update(clients);
        Print(team, clients);

        Console.WriteLine("\n=== 3. Player 2 dies too ===\n");
        p2.State.Health = 0;
        team.LifeMonitor.Update(clients);
        Print(team, clients);

        Console.WriteLine("\n=== 4. Player 1 respawns from a checkpoint ===\n");
        p1.State.Health = 100;
        team.LifeMonitor.Update(clients);
        Print(team, clients);

        Console.WriteLine("\n=== Who knows whom ===\n");
        Console.WriteLine("  PlayerLifeMonitor, KillStreakTracker, SpawnPauseController, TeamAlertSystem");
        Console.WriteLine("  each hold only an ITeamMediator reference; only TeamMediator knows all four.\n");
    }

    private static void Print(TeamMediator team, List<ConnectedClient> clients)
    {
        Console.WriteLine($"  streak {team.KillStreak.Streak}, alive {team.LifeMonitor.AliveCount}/{team.LifeMonitor.PlayerCount}, " +
                          $"spawning {(team.SpawnControl.IsPaused ? "PAUSED" : "on")}");
        foreach (var c in clients)
            Console.WriteLine($"  Player {c.State.Id}: HP {c.State.Health:0}, shield {c.State.Shield:0}, last alert \"{c.State.DefenseEventText}\"");
    }
}
