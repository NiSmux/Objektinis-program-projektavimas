using Rogue.Server.Combat;
using Rogue.Server.Memento;

namespace Rogue.Server.Game;

/// <summary>
/// Originator part of <see cref="ConnectedClient"/> (Memento pattern): the player saves its
/// own state into a memento and is the only class that can read it back.
/// </summary>
public partial class ConnectedClient
{
    /// <summary>Seconds since the last automatic checkpoint.</summary>
    public float CheckpointTimer { get; set; }

    /// <summary>Seconds the player has been dead; respawn happens after a short delay.</summary>
    public float RespawnTimer { get; set; }

    /// <summary>Saves position, health, shield and weapon into a memento.</summary>
    public IPlayerMemento SaveCheckpoint() =>
        new PlayerSnapshot(State.Id, State.X, State.Y, State.Health, State.Shield, Weapon);

    /// <summary>
    /// Puts the player back into the state saved in <paramref name="memento"/>.
    /// Only mementos made by <see cref="SaveCheckpoint"/> for this same player are accepted.
    /// </summary>
    public void RestoreCheckpoint(IPlayerMemento memento)
    {
        if (memento is not PlayerSnapshot snapshot)
            throw new ArgumentException("This memento was not created by a player.", nameof(memento));
        if (snapshot.PlayerId != State.Id)
            throw new ArgumentException($"Memento belongs to player {snapshot.PlayerId}, not {State.Id}.", nameof(memento));

        State.X = snapshot.X;
        State.Y = snapshot.Y;
        State.Health = snapshot.Health;
        State.Shield = snapshot.Shield;

        // Weapons (and their decorators) are immutable, so sharing the saved reference is safe.
        Weapon = snapshot.Weapon;
        GameServer.UpdatePlayerWeaponState(this);

        DamageCooldown = 0f;
        RespawnTimer = 0f;
    }

    /// <summary>
    /// Concrete memento. Private and nested: no class outside <see cref="ConnectedClient"/>
    /// can name this type, cast to it or read its fields; others only see <see cref="IPlayerMemento"/>.
    /// Its values are read-only, so a stored checkpoint cannot be changed afterwards.
    /// </summary>
    private sealed class PlayerSnapshot : IPlayerMemento
    {
        public PlayerSnapshot(int playerId, float x, float y, float health, float shield, IWeapon weapon)
        {
            PlayerId = playerId;
            X = x;
            Y = y;
            Health = health;
            Shield = shield;
            Weapon = weapon;
            SavedAt = DateTime.Now;
        }

        public int PlayerId { get; }
        public DateTime SavedAt { get; }

        public float X { get; }
        public float Y { get; }
        public float Health { get; }
        public float Shield { get; }
        public IWeapon Weapon { get; }
    }
}
