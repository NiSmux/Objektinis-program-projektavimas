using Rogue.Server.Game;

namespace Rogue.Server.Mediator;

/// <summary>
/// Colleague: watches every player's health each tick and reports when someone
/// goes down or comes back to life.
/// </summary>
public class PlayerLifeMonitor : TeamComponent
{
    private readonly Dictionary<int, bool> _alive = new();
    // Update runs on the game loop, Forget on a network thread when a player leaves.
    private readonly object _lock = new();

    public int AliveCount
    {
        get { lock (_lock) return _alive.Count(p => p.Value); }
    }

    public int PlayerCount
    {
        get { lock (_lock) return _alive.Count; }
    }

    public void Update(IEnumerable<ConnectedClient> clients)
    {
        var changes = new List<(int Id, bool AliveNow)>();

        lock (_lock)
        {
            foreach (var client in clients)
            {
                int id = client.State.Id;
                bool aliveNow = client.State.Health > 0f;

                if (_alive.TryGetValue(id, out bool aliveBefore) && aliveBefore != aliveNow)
                    changes.Add((id, aliveNow));

                _alive[id] = aliveNow; // a new player is just remembered
            }
        }

        // Report outside the lock; the mediator decides who reacts.
        foreach (var (id, aliveNow) in changes)
            Mediator?.Notify(this, aliveNow ? TeamEvent.PlayerRespawned : TeamEvent.PlayerDowned, id);
    }

    public void Forget(int playerId)
    {
        lock (_lock) _alive.Remove(playerId);
    }
}
