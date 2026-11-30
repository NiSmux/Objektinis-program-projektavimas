using Rogue.Server.Game;
using Rogue.Server.Iterators;
using Rogue.Shared.Models;

namespace Rogue.Server.Progression;

/// <summary>
/// Console demo of the State pattern (shared experience): two players share one level.
/// Playing -> LevelUp -> ChoosingUpgrade -> Playing, a late joiner, a timeout, and finally MaxLevel.
/// Run with: dotnet run --project Rogue.Server -- --state-demo
/// </summary>
public static class ProgressionDemo
{
    public static void Run()
    {
        var players = new DemoPlayers();
        var team = new TeamProgress(players);

        var anna = Join(players, team, 1);
        var ben = Join(players, team, 2);

        Console.WriteLine("=== 1. Playing: Anna kills enemies, the whole team gets the experience ===");
        team.GainExperience(30);
        Print(team, players);

        Console.WriteLine("\n=== 2. Upgrade requests are ignored while Playing ===");
        Choose(team, anna, "damage");

        Console.WriteLine("\n=== 3. Ben earns 25 more: 55 XP reaches level 2 for EVERYONE (Playing -> LevelUp) ===");
        team.GainExperience(25);
        Print(team, players);

        Console.WriteLine("\n=== 4. LevelUp: experience is banked, upgrades still ignored ===");
        team.GainExperience(10);
        Choose(team, ben, "damage");

        Console.WriteLine("\n=== 5. After 1.5 s: LevelUp -> ChoosingUpgrade (both players must pick) ===");
        Pass(team, LevelUpState.Duration);
        Print(team, players);

        Console.WriteLine("\n=== 6. Each player picks once; the round ends when everybody has chosen ===");
        Choose(team, anna, "reset");
        Choose(team, anna, "damage");
        Choose(team, anna, "speed");
        Choose(team, ben, "range");
        Print(team, players);

        Console.WriteLine("\n=== 7. A player joining later starts at the team level ===");
        var cleo = Join(players, team, 3);
        Print(team, players);

        Console.WriteLine("\n=== 8. Nobody chooses: the round times out and the game goes on ===");
        team.GainExperience(100);
        Pass(team, LevelUpState.Duration);
        Pass(team, ChoosingUpgradeState.Timeout);
        Print(team, players);

        Console.WriteLine("\n=== 9. A big experience reward: level-ups in a row, down to MaxLevel ===");
        team.GainExperience(600);
        while (team.State.Name != "MaxLevel")
        {
            Pass(team, LevelUpState.Duration);
            foreach (var player in players.All)
                Choose(team, player, "speed");
        }
        Print(team, players);

        Console.WriteLine("\n=== 10. MaxLevel: experience and upgrades are ignored ===");
        team.GainExperience(100);
        Choose(team, cleo, "range");
        Print(team, players);
        Console.WriteLine();
    }

    private static ConnectedClient Join(DemoPlayers players, TeamProgress team, int id)
    {
        var client = new ConnectedClient(new PlayerState
        {
            Id = id, Health = 100, MaxHealth = 100, Shield = 20, MaxShield = 20
        });
        players.Add(client);
        team.PlayerJoined(client);
        Console.WriteLine($"  player {id} joined");
        return client;
    }

    private static void Choose(TeamProgress team, ConnectedClient player, string type)
    {
        // The lambda stands in for the real upgrade service (the Proxy chain).
        bool applied = team.ChooseUpgrade(player, type, () => true);
        Console.WriteLine($"  player {player.State.Id} chooses '{type}' -> {(applied ? "applied" : "refused")}");
    }

    private static void Pass(TeamProgress team, float seconds)
    {
        Console.WriteLine($"  ... {seconds:0.0} s pass");
        team.Update(seconds);
    }

    private static void Print(TeamProgress team, DemoPlayers players)
    {
        Console.WriteLine($"  Team: state {team.State.Name,-15} level {team.Level}  XP {team.Experience}/{team.NextLevelExperience}");
        foreach (var p in players.All)
            Console.WriteLine($"    player {p.State.Id}: level {p.State.Level}  XP {p.State.Experience}  " +
                              $"max HP {p.State.MaxHealth:0}  must choose upgrade: {p.State.UpgradePending}");
    }

    /// <summary>A tiny stand-in for the server's client list (Iterator pattern: IIterableCollection).</summary>
    private sealed class DemoPlayers : IIterableCollection<ConnectedClient>
    {
        private readonly List<ConnectedClient> _clients = new();

        public IReadOnlyList<ConnectedClient> All => _clients;

        public void Add(ConnectedClient client) => _clients.Add(client);

        public IGameIterator<ConnectedClient> CreateIterator() => new ListIterator(_clients.ToArray());

        private sealed class ListIterator : IGameIterator<ConnectedClient>
        {
            private readonly ConnectedClient[] _items;
            private int _position;

            public ListIterator(ConnectedClient[] items) => _items = items;

            public bool HasNext() => _position < _items.Length;

            public ConnectedClient Next() => _items[_position++];
        }
    }
}
