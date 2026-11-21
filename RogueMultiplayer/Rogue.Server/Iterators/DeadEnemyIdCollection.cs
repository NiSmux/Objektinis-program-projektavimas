namespace Rogue.Server.Iterators;

/// <summary>
/// Concrete Aggregate: collects the IDs of enemies that died this tick
/// and hands out a <see cref="DeadEnemyIdIterator"/> over them.
/// </summary>
public class DeadEnemyIdCollection : IIterableCollection<int>
{
    private readonly HashSet<int> _ids = new();

    public int Count => _ids.Count;

    public void Add(int enemyId) => _ids.Add(enemyId);

    public IGameIterator<int> CreateIterator() => new DeadEnemyIdIterator(_ids);
}