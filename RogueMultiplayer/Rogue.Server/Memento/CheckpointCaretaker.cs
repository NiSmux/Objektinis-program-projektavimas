using Rogue.Server.Game;

namespace Rogue.Server.Memento;

/// <summary>
/// Caretaker (GoF Memento): keeps each player's recent checkpoints and decides when to
/// save or restore them. It only holds <see cref="IPlayerMemento"/> references and never
/// reads the saved values; the player itself does the saving and restoring.
/// </summary>
public class CheckpointCaretaker
{
    /// <summary>How many checkpoints are kept per player; older ones are dropped.</summary>
    public const int MaxCheckpointsPerPlayer = 5;

    private readonly Dictionary<int, LinkedList<IPlayerMemento>> _history = new();
    private readonly object _lock = new();

    /// <summary>Asks the player for a memento and stores it as the newest checkpoint.</summary>
    public void Save(ConnectedClient client)
    {
        IPlayerMemento memento = client.SaveCheckpoint();

        lock (_lock)
        {
            if (!_history.TryGetValue(memento.PlayerId, out var list))
                _history[memento.PlayerId] = list = new LinkedList<IPlayerMemento>();

            list.AddLast(memento);
            if (list.Count > MaxCheckpointsPerPlayer)
                list.RemoveFirst();
        }
    }

    /// <summary>Restores the player's newest checkpoint. Returns false if the player has none.</summary>
    public bool RestoreLatest(ConnectedClient client)
    {
        IPlayerMemento? latest;
        lock (_lock)
        {
            latest = _history.TryGetValue(client.State.Id, out var list) ? list.Last?.Value : null;
        }

        if (latest is null)
            return false;

        client.RestoreCheckpoint(latest);
        return true;
    }

    /// <summary>Number of stored checkpoints for a player.</summary>
    public int Count(int playerId)
    {
        lock (_lock)
            return _history.TryGetValue(playerId, out var list) ? list.Count : 0;
    }

    /// <summary>Drops all checkpoints of a player who left the game.</summary>
    public void Forget(int playerId)
    {
        lock (_lock)
            _history.Remove(playerId);
    }
}
