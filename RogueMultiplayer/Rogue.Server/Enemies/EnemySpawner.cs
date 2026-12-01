using Rogue.Server.Composite;
using Rogue.Server.Game;
using Rogue.Server.Iterators;
using Rogue.Server.Visitor;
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

    // Composite: every WaveInterval seconds a whole wave (a tree of packs and single enemies) spawns.
    public const float WaveInterval = 30f;
    private float _timeSinceLastWave;
    private int _waveNumber = 1;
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

        _timeSinceLastWave += deltaTime;
        if (_timeSinceLastWave >= WaveInterval)
        {
            SpawnComponent wave = EnemyWaves.Create(_waveNumber);

            // Wait with the wave while the map is too full for all of it.
            if (_enemies.Count + wave.CountEnemies() <= _settings.MaxEnemies)
            {
                var threat = new ThreatScoreVisitor();
                wave.Accept(threat);
                Console.WriteLine($"[Wave] {wave.Name}: {wave.CountEnemies()} enemies, threat {threat.Score:0.#} ({threat.Rating})");
                var (x, y) = RandomFreePosition();
                wave.Spawn(this, x, y);
                _waveNumber++;
                _timeSinceLastWave = 0f;
            }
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
        var (x, y) = RandomFreePosition();
        return Spawn(type, x, y);
    }

    /// <summary>Returns a random grid position that is not a wall (gives up after 50 tries).</summary>
    public (int X, int Y) RandomFreePosition()
    {
        int x, y, attempts = 0;
        do
        {
            x = _random.Next(0, _settings.GridSize);
            y = _random.Next(0, _settings.GridSize);
        }
        while (IsBlocked?.Invoke(x, y) == true && ++attempts < 50);

        return (x, y);
    }

    /// <summary>
    /// Spawns an enemy on a free cell next to (<paramref name="x"/>, <paramref name="y"/>), so a pack
    /// does not stack on one spot. Falls back to the centre cell if no neighbour is free.
    /// </summary>
    public Enemy SpawnNear(EnemyType type, float x, float y)
    {
        int max = _settings.GridSize - 1;
        int cx = Math.Clamp((int)MathF.Round(x), 0, max);
        int cy = Math.Clamp((int)MathF.Round(y), 0, max);

        for (int attempt = 0; attempt < 10; attempt++)
        {
            int nx = Math.Clamp(cx + _random.Next(-1, 2), 0, max);
            int ny = Math.Clamp(cy + _random.Next(-1, 2), 0, max);
            if (IsBlocked?.Invoke(nx, ny) != true)
                return Spawn(type, nx, ny);
        }

        return Spawn(type, cx, cy);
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