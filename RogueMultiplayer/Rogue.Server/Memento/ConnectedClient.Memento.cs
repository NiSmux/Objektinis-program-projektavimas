using Rogue.Server.Combat;
using Rogue.Server.Memento;

namespace Rogue.Server.Game;

/// <summary>
/// Originator of the Memento pattern (second part of <see cref="ConnectedClient"/>).
/// Only this class can create a memento and read it back, because the concrete
/// memento is a private nested class: other classes only ever get an <see cref="IPlayerMemento"/>.
/// </summary>
public partial class ConnectedClient
{
    /// <summary>Invulnerability right after respawning, in seconds.</summary>
    private const float RespawnInvulnerability = 2f;

    /// <summary>Saves the current player state into a new memento.</summary>
    public IPlayerMemento SaveCheckpoint() => new PlayerMemento(this);

    /// <summary>Restores the player state from a memento created by this same player.</summary>
    public void RestoreCheckpoint(IPlayerMemento memento)
    {
        if (memento is not PlayerMemento saved || saved.Owner != this)
            throw new ArgumentException("This checkpoint does not belong to this player.", nameof(memento));

        State.X = saved.X;
        State.Y = saved.Y;
        State.Health = saved.Health;
        State.FacingDx = saved.FacingDx;
        State.FacingDy = saved.FacingDy;
        Weapon = saved.Weapon;
        GameServer.UpdatePlayerWeaponState(this);

        AttackCooldown = 0f;
        DamageCooldown = RespawnInvulnerability;
        RespawnGrace = 0.3f;
    }

    /// <summary>
    /// Concrete memento. Private: no class except <see cref="ConnectedClient"/> can
    /// access its fields, and they are read-only, so a checkpoint cannot be altered.
    /// </summary>
    private sealed class PlayerMemento : IPlayerMemento
    {
        public PlayerMemento(ConnectedClient owner)
        {
            Owner = owner;
            X = owner.State.X;
            Y = owner.State.Y;
            Health = owner.State.Health;
            FacingDx = owner.State.FacingDx;
            FacingDy = owner.State.FacingDy;
            // Weapons (and their decorators) are immutable, so keeping the reference is safe.
            Weapon = owner.Weapon;
            SavedAt = DateTime.Now;
        }

        public ConnectedClient Owner { get; }
        public float X { get; }
        public float Y { get; }
        public float Health { get; }
        public float FacingDx { get; }
        public float FacingDy { get; }
        public IWeapon Weapon { get; }
        public DateTime SavedAt { get; }
    }
}
