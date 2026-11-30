namespace Rogue.Server.Progression;

/// <summary>Concrete state: the team reached the level cap. No more experience, no more upgrades.</summary>
public sealed class MaxLevelState : TeamProgressState
{
    public override string Name => "MaxLevel";

    public override void OnExperienceGained(TeamProgress team, int amount)
    {
        // Nothing to earn any more.
    }
}
