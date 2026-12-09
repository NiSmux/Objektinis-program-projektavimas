namespace Rogue.Server.Mediator;

/// <summary>
/// Colleague: counts enemies the team kills in a row without anyone dying.
/// Every <see cref="StreakSize"/> kills it reports a streak.
/// </summary>
public class KillStreakTracker : TeamComponent
{
    public const int StreakSize = 10;

    public int Streak { get; private set; }

    public void AddKill()
    {
        Streak++;
        if (Streak % StreakSize == 0)
            Mediator?.Notify(this, TeamEvent.StreakReached);
    }

    public void Reset() => Streak = 0;
}
