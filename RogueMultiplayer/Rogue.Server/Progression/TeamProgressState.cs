using Rogue.Server.Game;

namespace Rogue.Server.Progression;

/// <summary>
/// State (GoF) — State. One class per stage of the TEAM's experience system: all players
/// share one experience pool and one level. The Context (<see cref="TeamProgress"/>) forwards
/// experience, upgrade choices, players leaving and game ticks to its current state; the same
/// call does something different in every state, and the states decide which state comes next.
/// </summary>
public abstract class TeamProgressState
{
    /// <summary>Short name sent to clients and used in log messages.</summary>
    public abstract string Name { get; }

    /// <summary>Called once, right after the state became the current one.</summary>
    public virtual void Enter(TeamProgress team) { }

    /// <summary>Called once per game tick. Time-driven transitions happen here.</summary>
    public virtual void Update(TeamProgress team, float deltaTime) { }

    /// <summary>The team earned experience (an enemy died). By default it is simply banked.</summary>
    public virtual void OnExperienceGained(TeamProgress team, int amount) => team.AddExperience(amount);

    /// <summary>
    /// A player asked for a weapon upgrade. <paramref name="applyUpgrade"/> runs the real upgrade
    /// (through the Proxy chain). By default upgrades are refused: only one state accepts them.
    /// </summary>
    /// <returns>True if the upgrade was applied.</returns>
    public virtual bool OnUpgradeChosen(TeamProgress team, ConnectedClient player, string upgradeType, Func<bool> applyUpgrade)
    {
        Console.WriteLine($"[Progression] Player {player.State.Id}: upgrade '{upgradeType}' ignored in {Name} state.");
        return false;
    }

    /// <summary>A player disconnected.</summary>
    public virtual void OnPlayerLeft(TeamProgress team, ConnectedClient player) { }
}
