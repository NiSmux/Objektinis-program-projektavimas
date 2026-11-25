namespace Rogue.Server.Memento;

/// <summary>
/// Narrow Memento interface: the only thing other classes (the caretaker)
/// can see of a saved player state. Position, health and weapon stay hidden
/// inside the originator's private memento class.
/// </summary>
public interface IPlayerMemento
{
    DateTime SavedAt { get; }
}
