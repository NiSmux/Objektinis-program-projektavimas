namespace Rogue.Server.Memento;

/// <summary>
/// Memento (GoF), narrow interface: everything a caretaker is allowed to see about a saved
/// player state. The saved values themselves (position, health, weapon) are only reachable
/// by the originator, <see cref="Game.ConnectedClient"/>, whose private nested class implements this.
/// </summary>
public interface IPlayerMemento
{
    /// <summary>Player the state belongs to; a memento can only be restored into that player.</summary>
    int PlayerId { get; }

    /// <summary>When the checkpoint was taken.</summary>
    DateTime SavedAt { get; }
}
