using Rogue.Server.Game;

namespace Rogue.Server.Progression;

/// <summary>
/// Concrete state: every player has earned an upgrade and picks one for themselves. This is the only
/// state that accepts upgrade requests. The game keeps running while the team decides, and experience
/// earned meanwhile is banked. The state ends when everybody has chosen (or left), or when
/// <see cref="Timeout"/> runs out, so one idle player cannot block the team.
/// </summary>
public sealed class ChoosingUpgradeState : TeamProgressState
{
    /// <summary>Seconds the team has to choose before the round ends anyway.</summary>
    public const float Timeout = 15f;

    private static readonly HashSet<string> Choices = new(StringComparer.OrdinalIgnoreCase) { "damage", "speed", "range" };

    private float _remaining = Timeout;

    public override string Name => "ChoosingUpgrade";

    public override void Enter(TeamProgress team)
    {
        team.BeginUpgradeRound();

        if (team.PendingUpgradeCount == 0)
            team.ChangeState(NextState(team));
    }

    public override void Update(TeamProgress team, float deltaTime)
    {
        _remaining -= deltaTime;
        if (_remaining > 0f)
            return;

        Console.WriteLine($"[Progression] Upgrade round timed out; {team.PendingUpgradeCount} player(s) did not choose.");
        team.ChangeState(NextState(team));
    }

    public override bool OnUpgradeChosen(TeamProgress team, ConnectedClient player, string upgradeType, Func<bool> applyUpgrade)
    {
        int id = player.State.Id;

        if (!team.IsUpgradePending(id))
        {
            Console.WriteLine($"[Progression] Player {id}: already chose an upgrade this round.");
            return false;
        }

        if (!Choices.Contains(upgradeType))
        {
            Console.WriteLine($"[Progression] Player {id}: '{upgradeType}' is not a level-up choice.");
            return false;
        }

        // Refused upgrades (e.g. the stat is already at its maximum) let the player pick another one.
        if (!applyUpgrade())
            return false;

        team.CompleteUpgrade(id);
        FinishIfEveryoneChose(team);
        return true;
    }

    public override void OnPlayerLeft(TeamProgress team, ConnectedClient player)
    {
        team.CompleteUpgrade(player.State.Id);
        FinishIfEveryoneChose(team);
    }

    private static void FinishIfEveryoneChose(TeamProgress team)
    {
        if (team.PendingUpgradeCount == 0)
            team.ChangeState(NextState(team));
    }

    private static TeamProgressState NextState(TeamProgress team)
    {
        if (team.Level >= LevelTable.MaxLevel)
            return new MaxLevelState();

        // Enough banked experience for yet another level: go straight to the next level-up.
        return team.ReadyToLevelUp ? new LevelUpState() : new PlayingState();
    }
}
