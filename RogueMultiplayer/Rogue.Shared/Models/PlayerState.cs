namespace Rogue.Shared.Models;

public class PlayerState
{
    public int Id { get; set; }

    public float X { get; set; }

    public float Y { get; set; }

    public float Health { get; set; } = 1000f;

    public float MaxHealth { get; set; } = 1000f;

    public float FacingDx { get; set; } = 1f;

    public float FacingDy { get; set; } = 0f;

    public float AttackAnimTimer { get; set; } = 0f;

    public float WeaponDamage { get; set; } = 25f;

    public float WeaponInterval { get; set; } = 1.0f;

    public float WeaponReach { get; set; } = 1.6f;

    public float WeaponHalfWidth { get; set; } = 1.0f;

    public string WeaponName { get; set; } = "Whip";

    public string BaseWeaponName { get; set; } = "Whip";

    public int Coins { get; set; }

    public int Experience { get; set; }

    /// <summary>Team level of the experience system (shared by every player, starts at 1).</summary>
    public int Level { get; set; } = 1;

    /// <summary>Total team experience needed for the next level; 0 once the max level is reached.</summary>
    public int NextLevelExperience { get; set; }

    /// <summary>Current state of the team's experience system: Playing, LevelUp, ChoosingUpgrade or MaxLevel.</summary>
    public string ProgressStateName { get; set; } = "Playing";

    /// <summary>True while this player still has to pick a level-up upgrade.</summary>
    public bool UpgradePending { get; set; }

    public float Shield { get; set; }

    public float MaxShield { get; set; }

    /// <summary>Increases every time the damage chain produces a message, so clients notice new ones.</summary>
    public int DefenseEventId { get; set; }

    /// <summary>Latest damage chain message, e.g. "DODGED!" or "BLOCKED".</summary>
    public string DefenseEventText { get; set; } = "";
}
