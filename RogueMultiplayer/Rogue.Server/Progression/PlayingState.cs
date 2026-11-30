namespace Rogue.Server.Progression;

/// <summary>Concrete state: normal play. Experience is collected; reaching the next threshold starts a team level-up.</summary>
public sealed class PlayingState : TeamProgressState
{
    public override string Name => "Playing";

    public override void OnExperienceGained(TeamProgress team, int amount)
    {
        base.OnExperienceGained(team, amount);

        if (team.ReadyToLevelUp)
            team.ChangeState(new LevelUpState());
    }
}
