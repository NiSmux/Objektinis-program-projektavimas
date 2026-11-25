using Rogue.Server.Game;
using Rogue.Server.Iterators;
using Rogue.Shared.Models;

namespace Rogue.Server.Enemies;

/// <summary>
/// Manages timed enemy spawning using <see cref="IEnemyFactory"/>.
/// Call <see cref="Update"/> every game tick to automatically spawn enemies
/// at the configured interval.
/// </summary>
public class EnemySpawner : IIterableCollection<Enemy>
{
    private readonly IEnemyFactory _factory;
    private readonly List<Enemy> _enemies = new();
    // The game loop mutates the list while network threads build snapshots from it.
    private readonly object _lock = new();
    private readonly Random _random = new();
    private readonly GameSettings _settings = GameSettings.Instance;

    private int _nextId = 1;

    private float _timeSinceLastSpawn;
    public Func<int, int, bool>? IsBlocked { get; set; }

    /// <summary>When false, <see cref="Update"/> stops spawning enemies on its timer. Manual spawns still work.</summary>
    public bool AutoSpawnEnabled { get; set; } = true;

    public EnemySpawner(IEnemyFactory factory)
    {
        _factory = factory;
    }

    /// <summary>Iterator pattern: creates an iterator over a snapshot of the active enemies.</summary>
    public IGameIterator<Enemy> CreateIterator() => new EnemyIterator(Enemies);

    /// <summary>Read-only snapshot of currently active enemies.</summary>
    public IReadOnlyList<Enemy> Enemies
    {
        get { lock (_lock) return _enemies.ToList(); }
    }

    /// <summary>
    /// Advances the spawner timer by <paramref name="deltaTime"/> seconds.
    /// Spawns a random enemy when the interval elapses and the cap is not reached.
    /// </summary>
    /// <param name="deltaTime">Elapsed time in seconds since the last update.</param>
    public void Update(float deltaTime)
    {
        if (!AutoSpawnEnabled)
            return;

        _timeSinceLastSpawn += deltaTime;

        if (_timeSinceLastSpawn >= _settings.SpawnInterval && _enemies.Count < _settings.MaxEnemies)
        {
            SpawnRandom();
            _timeSinceLastSpawn = 0f;
        }
    }

    /// <summary>
    /// Spawns an enemy of a specific <paramref name="type"/> at the given position.
    /// </summary>
    public Enemy Spawn(EnemyType type, float x, float y)
    {
        var enemy = _factory.CreateEnemy(type, _nextId++, x, y);
        lock (_lock) _enemies.Add(enemy);
        return enemy;
    }

    /// <summary>
    /// Spawns a randomly chosen enemy type at a random grid position.
    /// </summary>
    public Enemy SpawnRandom()
    {
        var types = Enum.GetValues<EnemyType>();
        return SpawnRandom(types[_random.Next(types.Length)]);
    }

    /// <summary>
    /// Spawns an enemy of the given <paramref name="type"/> at a random free grid position.
    /// </summary>
    public Enemy SpawnRandom(EnemyType type)
    {
        int x, y, attempts = 0;
        do
        {
            x = _random.Next(0, _settings.GridSize);
            y = _random.Next(0, _settings.GridSize);
        }
        while (IsBlocked?.Invoke(x, y) == true && ++attempts < 50);

        return Spawn(type, x, y);
    }

    /// <summary>
    /// Removes the enemy with the given <paramref name="id"/> from the active list.
    /// </summary>
    /// <returns><c>true</c> if the enemy was found and removed.</returns>
    public bool RemoveEnemy(int id)
    {
        lock (_lock)
        {
            var enemy = _enemies.FirstOrDefault(e => e.Id == id);
            return enemy is not null && _enemies.Remove(enemy);
        }
    }

    /// <summary>
    /// Returns the current enemy list as shared <see cref="EnemyState"/> snapshots
    /// suitable for network transmission.
    /// </summary>
    public List<EnemyState> GetSnapshot()
    {
        lock (_lock) return _enemies.Select(e => e.ToState()).ToList();
    }
}