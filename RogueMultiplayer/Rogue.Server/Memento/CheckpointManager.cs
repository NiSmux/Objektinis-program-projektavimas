using Rogue.Server.Game;

namespace Rogue.Server.Memento;

/// <summary>
/// Caretaker of the Memento pattern: decides WHEN to save and restore a player,
/// but only holds <see cref="IPlayerMemento"/> objects and cannot read what is inside them.
/// A checkpoint is saved every few seconds while the player is healthy; when the
/// player dies, they respawn from the last checkpoint after a short delay.
/// </summary>
public class CheckpointManager
{
    public const float SaveInterval = 10f;
    public const float RespawnDelay = 3f;

    /// <summary>A checkpoint is only saved while health is at least this fraction of max health.</summary>
    public const float MinHealthFractionToSave = 0.5f;

    private readonly Dictionary<int, IPlayerMemento> _checkpoints = new();
    private readonly Dictionary<int, float> _sinceLastSave = new();
    private readonly Dictionary<int, float> _deadFor = new();

    /// <summary>Called once per tick for every connected player.</summary>
    public void Update(ConnectedClient client, float deltaTime)
    {
        int id = client.State.Id;

        if (client.State.Health > 0f)
        {
            _deadFor.Remove(id);

            float sinceSave = _sinceLastSave.GetValueOrDefault(id) + deltaTime;
            bool healthy = client.State.Health >= client.State.MaxHealth * MinHealthFractionToSave;

            if (healthy && (!_checkpoints.ContainsKey(id) || sinceSave >= SaveInterval))
            {
                _checkpoints[id] = client.SaveCheckpoint();
                sinceSave = 0f;
            }

            _sinceLastSave[id] = sinceSave;
            return;
        }

        if (!_checkpoints.TryGetValue(id, out var checkpoint))
            return;

        float deadFor = _deadFor.GetValueOrDefault(id) + deltaTime;
        if (deadFor < RespawnDelay)
        {
            _deadFor[id] = deadFor;
            return;
        }

        client.RestoreCheckpoint(checkpoint);
        _deadFor.Remove(id);
        _sinceLastSave[id] = 0f;
        Console.WriteLine($"[Checkpoint] Player {id} respawned from checkpoint saved at {checkpoint.SavedAt:HH:mm:ss}");
    }

    public bool HasCheckpoint(int playerId) => _checkpoints.ContainsKey(playerId);

    /// <summary>Drops everything stored for a player who left the game.</summary>
    public void Forget(int playerId)
    {
        _checkpoints.Remove(playerId);
        _sinceLastSave.Remove(playerId);
        _deadFor.Remove(playerId);
    }
}
