
using Rogue.Server.Enemies;

namespace Rogue.Server.Iterators;

public class EnemyIterator : IGameIterator<Enemy>
{
    private readonly Enemy[] _enemies;
    private int _position;

    public EnemyIterator(IEnumerable<Enemy> enemies)
    {
        _enemies = enemies.ToArray();
        _position = 0;
    }

    public bool HasNext()
    {
        return _position < _enemies.Length;
    }

    public Enemy Next()
    {
        if (!HasNext())
            throw new InvalidOperationException("No more enemies.");

        return _enemies[_position++];
    }
}
