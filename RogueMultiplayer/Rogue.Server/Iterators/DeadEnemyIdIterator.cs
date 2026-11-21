namespace Rogue.Server.Iterators;

public class DeadEnemyIdIterator : IGameIterator<int>
{
    private readonly int[] _enemyIds;
    private int _position;

    public DeadEnemyIdIterator(HashSet<int> enemyIds)
    {
        _enemyIds = enemyIds.ToArray();
        _position = 0;
    }

    public bool HasNext()
    {
        return _position < _enemyIds.Length;
    }

    public int Next()
    {
        if (!HasNext())
            throw new InvalidOperationException("No more enemy IDs.");

        return _enemyIds[_position++];
    }
}
