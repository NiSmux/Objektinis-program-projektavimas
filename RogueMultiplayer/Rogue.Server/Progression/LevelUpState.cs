namespace Rogue.Server.Progression;

/// <summary>
/// Concrete state: the team just reached a new level. Entering the state raises the level and gives
/// every player the level's bonuses; after a short celebration it moves on to the upgrade choice.
/// Experience earned meanwhile is banked, not lost.
/// </summary>
public sealed class LevelUpState : TeamProgressState
{
    public const float Duration = 1.5f;

    private float _remaining = Duration;

    public override string Name => "LevelUp";

    public override void Enter(TeamProgress team) => team.RaiseLevel();

    public override void Update(TeamProgress team, float deltaTime)
    {
        _remaining -= deltaTime;
        if (_remaining <= 0f)
            team.ChangeState(new ChoosingUpgradeState());
    }
}
