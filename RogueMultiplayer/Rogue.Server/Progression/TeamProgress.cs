using Rogue.Server.Game;
using Rogue.Server.Iterators;

namespace Rogue.Server.Progression;

/// <summary>
/// State pattern — Context. ONE instance per game server: every player shares the same
/// experience and level. It holds the current <see cref="TeamProgressState"/> and delegates to it;
/// the state objects switch it by calling <see cref="ChangeState"/>.
/// The players are reached through the Iterator pattern (<see cref="IIterableCollection{T}"/>).
/// </summary>
public sealed class TeamProgress
{
    private readonly IIterableCollection<ConnectedClient> _players;

    // Experience arrives from the game loop; players join and leave on connection threads.
    private readonly object _lock = new();
    private readonly HashSet<int> _pendingUpgrades = new();
    private volatile TeamProgressState _state = new PlayingState();

    public TeamProgress(IIterableCollection<ConnectedClient> players) => _players = players;

    /// <summary>The current stage of the team's experience system.</summary>
    public TeamProgressState State => _state;

    public int Level { get; private set; } = 1;

    /// <summary>Total team experience.</summary>
    public int Experience { get; private set; }

    public int NextLevelExperience => LevelTable.NextLevelExperience(Level);

    public bool ReadyToLevelUp => LevelTable.ReadyToLevelUp(Level, Experience);

    /// <summary>How many players still have to pick an upgrade in the current round.</summary>
    public int PendingUpgradeCount => _pendingUpgrades.Count;

    // ── Events from the game: the current state decides what they mean ─────────

    /// <summary>The team earned experience.</summary>
    public void GainExperience(int amount)
    {
        if (amount <= 0)
            return;

        lock (_lock)
        {
            _state.OnExperienceGained(this, amount);
            SyncPlayers();
        }
    }

    /// <summary>Advances time-driven transitions (called once per game tick).</summary>
    public void Update(float deltaTime)
    {
        lock (_lock)
        {
            _state.Update(this, deltaTime);
            SyncPlayers();
        }
    }

    /// <summary>A player asked for a level-up upgrade. Only one state accepts it.</summary>
    public bool ChooseUpgrade(ConnectedClient player, string upgradeType, Func<bool> applyUpgrade)
    {
        lock (_lock)
        {
            bool applied = _state.OnUpgradeChosen(this, player, upgradeType, applyUpgrade);
            SyncPlayers();
            return applied;
        }
    }

    /// <summary>A player connected: they start at the team's level and see the shared experience.</summary>
    public void PlayerJoined(ConnectedClient player)
    {
        lock (_lock)
        {
            ApplyLevelBonuses(player, Level - 1);
            SyncPlayers();
        }
    }

    /// <summary>A player disconnected.</summary>
    public void PlayerLeft(ConnectedClient player)
    {
        lock (_lock)
            _state.OnPlayerLeft(this, player);
    }

    // ── Operations the state objects use ────────────────────────────────────────

    /// <summary>Switches to <paramref name="next"/>. Called by the state objects themselves.</summary>
    public void ChangeState(TeamProgressState next)
    {
        lock (_lock)
        {
            var previous = _state;
            _state = next;
            _pendingUpgrades.Clear();
            Console.WriteLine($"[Progression] Team: {previous.Name} -> {next.Name}");

            next.Enter(this);
            SyncPlayers();
        }
    }

    public void AddExperience(int amount) => Experience += amount;

    /// <summary>The team reaches the next level: every connected player gets the level's bonuses.</summary>
    public void RaiseLevel()
    {
        Level++;

        var it = _players.CreateIterator();
        while (it.HasNext())
            ApplyLevelBonuses(it.Next(), 1);

        Console.WriteLine($"[Progression] Team reached level {Level}.");
    }

    /// <summary>Every player connected right now has to pick one upgrade.</summary>
    public void BeginUpgradeRound()
    {
        var it = _players.CreateIterator();
        while (it.HasNext())
            _pendingUpgrades.Add(it.Next().State.Id);
    }

    public bool IsUpgradePending(int playerId) => _pendingUpgrades.Contains(playerId);

    public void CompleteUpgrade(int playerId) => _pendingUpgrades.Remove(playerId);

    /// <summary>Copies the shared values into every player's data, so clients can show them.</summary>
    public void SyncPlayers()
    {
        var it = _players.CreateIterator();
        while (it.HasNext())
        {
            var state = it.Next().State;
            state.Level = Level;
            state.Experience = Experience;
            state.NextLevelExperience = NextLevelExperience;
            state.ProgressStateName = _state.Name;
            state.UpgradePending = _pendingUpgrades.Contains(state.Id);
        }
    }

    private static void ApplyLevelBonuses(ConnectedClient player, int levels)
    {
        if (levels <= 0)
            return;

        var state = player.State;

        state.MaxHealth += levels * LevelTable.HealthPerLevel;
        if (state.Health > 0f)
            state.Health = state.MaxHealth; // a level-up heals fully

        state.MaxShield += levels * LevelTable.ShieldPerLevel;
        state.Shield = state.MaxShield;
    }
}
