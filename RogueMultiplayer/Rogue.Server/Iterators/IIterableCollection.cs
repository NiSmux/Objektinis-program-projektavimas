namespace Rogue.Server.Iterators;

/// <summary>
/// Iterator pattern (GoF) — Aggregate: a collection that knows how to create
/// its own iterator, so callers never need to know the concrete iterator type
/// or the collection's internal storage.
/// </summary>
public interface IIterableCollection<T>
{
    IGameIterator<T> CreateIterator();
}