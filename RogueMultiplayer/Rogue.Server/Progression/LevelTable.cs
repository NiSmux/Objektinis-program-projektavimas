namespace Rogue.Server.Progression;

/// <summary>Experience needed for each team level and what a level gives. Total XP is never reset, so thresholds are cumulative.</summary>
public static class LevelTable
{
    public const int MaxLevel = 5;

    /// <summary>Max health every player gains per team level.</summary>
    public const float HealthPerLevel = 10f;

    /// <summary>Max shield every player gains per team level.</summary>
    public const float ShieldPerLevel = 5f;

    // Index = level. Level 1 needs 0 XP, level 2 needs 50, and so on.
    private static readonly int[] Thresholds = { 0, 0, 50, 150, 300, 500 };

    /// <summary>Total XP at which the team reaches the level after <paramref name="level"/>, or 0 at the max level.</summary>
    public static int NextLevelExperience(int level) =>
        level >= MaxLevel ? 0 : Thresholds[Math.Max(level, 1) + 1];

    /// <summary>True when the team has enough XP to reach the next level.</summary>
    public static bool ReadyToLevelUp(int level, int experience) =>
        level < MaxLevel && experience >= NextLevelExperience(level);
}
