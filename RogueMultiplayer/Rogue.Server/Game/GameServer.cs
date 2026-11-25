using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Numerics;
using Rogue.Server.Adapter;
using Rogue.Server.Bridge;
using Rogue.Server.Builder;
using Rogue.Server.Combat;
using Rogue.Server.Enemies;
using Rogue.Server.Map;
using Rogue.Server.Memento;
using Rogue.Server.Observer;
using Rogue.Shared.Models;
using Rogue.Server.Iterators;
using Rogue.Server.TemplateMethod;
using Rogue.Server.ChainOfResponsibility;

namespace Rogue.Server.Game;

public partial class ConnectedClient
{
    private readonly object _weaponLock = new();
    public PlayerState State { get; }
    public SemaphoreSlim SendLock { get; } = new(1, 1);

    // Bridge: the attack pattern (abstraction) decides where the attack lands and
    // delegates damage, interval and reach to its weapon (implementor).
    // Adapter: that weapon is the external spear, used through the IWeapon interface.
    public AttackPattern Attack { get; set; } = new FrontalAttack(new SpearWeaponAdapter(new ThirdPartySpear()));

    public IWeapon Weapon
    {
        get { lock (_weaponLock) return Attack.Weapon; }
        set { lock (_weaponLock) Attack.Weapon = value; }
    }
    public float AttackCooldown { get; set; } = 0f;
    public float DamageCooldown { get; set; } = 0f;
    public float ShieldRegenDelay { get; set; } = 0f;

    public ConnectedClient(PlayerState state) => State = state;
}

public class GameServer : IGameSubject, IIterableCollection<ConnectedClient>
{
    public ConcurrentDictionary<WebSocket, ConnectedClient> Clients { get; } = new();
    private readonly ConcurrentQueue<Action> _pendingActions = new();

    /// <summary>
    /// Enqueues a server action to be executed safely on the game loop tick.
    /// </summary>
    public void EnqueueAction(Action action) => _pendingActions.Enqueue(action);

    /// <summary>Iterator pattern: creates an iterator over a snapshot of the connected clients.</summary>
    public IGameIterator<ConnectedClient> CreateIterator() => new ConnectedClientIterator(Clients);

    private readonly List<IGameObserver> _observers = new();
    private readonly object _observerLock = new();

    public int ObserverCount
    {
        get
        {
            lock (_observerLock) return _observers.Count;
        }
    }

    public void Attach(IGameObserver observer)
    {
        if (observer == null) throw new ArgumentNullException(nameof(observer));
        lock (_observerLock)
        {
            if (!_observers.Contains(observer))
            {
                _observers.Add(observer);
            }
        }
    }

    public void Detach(IGameObserver observer)
    {
        if (observer == null) return;
        lock (_observerLock)
        {
            _observers.Remove(observer);
        }
    }

    public async Task NotifyAsync()
    {
        List<IGameObserver> snapshot;
        lock (_observerLock)
        {
            snapshot = new List<IGameObserver>(_observers);
        }

        if (snapshot.Count == 0)
            return;

        // One failing observer must never bubble up into another player's connection handler.
        var tasks = snapshot.Select(async o =>
        {
            try
            {
                await o.UpdateAsync(this);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Server] Observer {o.GetType().Name} failed: {ex.GetType().Name}: {ex.Message}");
            }
        });
        await Task.WhenAll(tasks);
    }

    private int nextId = 1;

    private readonly List<Tile> _tiles;

    // Factory builds the prototypes once; every spawned enemy is a clone of one.
    public EnemySpawner Spawner { get; } = new(new EnemyPrototypeRegistry(new EnemyFactory()));

    // Template Method: each enemy type has its own death handler, all sharing the same steps.
    private readonly Dictionary<EnemyType, EnemyDeathHandler> _deathHandlers = new()
    {
        [EnemyType.Basic] = new BasicEnemyDeathHandler(),
        [EnemyType.Fast]  = new FastEnemyDeathHandler(),
        [EnemyType.Tank]  = new TankEnemyDeathHandler()
    };

    // The game loop changes the loot list while network threads build snapshots from it.
    private readonly List<LootItem> _loot = new();
    private readonly object _lootLock = new();
    private int _nextLootId = 1;

    private const float LootPickupRange = 0.7f;
    private const float LootLifetime = 20f;

    // Chain of Responsibility: invulnerability → dodge → armor → shield → health.
    private readonly DamageHandler _damageChain = DamageChain.Create();

    private const float StartingShield = 20f;
    private const float ShieldRegenPerSecond = 2f;

    // Memento: automatic checkpoints, restored when a player dies.
    private readonly CheckpointCaretaker _checkpoints = new();
    private const float CheckpointInterval = 10f;
    private const float CheckpointMinHealthFraction = 0.5f;
    private const float RespawnDelay = 3f;

    public GameServer()
    {
        // Builder: the director assembles the map step by step with a concrete builder.
        // A new random seed and theme on every server start gives a different cave each time.
        int seed = Random.Shared.Next();
        IMapThemeFactory theme = Random.Shared.Next(2) == 0 ? new WaterThemeFactory() : new LavaThemeFactory();
        Console.WriteLine($"Map: {theme.Name} cave, seed {seed}");

        var director = new MapDirector();
        GameMap map = director.BuildFullMap(new CaveMapBuilder(theme, seed),
                                            GameSettings.Instance.GridSize, spawnX: 3, spawnY: 3);
        _tiles = map.Tiles.ToList();

        // Stop enemies from spawning inside walls.
        Spawner.IsBlocked = IsBlocked;
    }

    public PlayerState AddPlayer(WebSocket socket)
    {
        PlayerState player = new()
        {
            Id = Interlocked.Increment(ref nextId) - 1,
            X = 3,
            Y = 3,
            Health = 100f,
            MaxHealth = 100f,
            Shield = StartingShield,
            MaxShield = StartingShield,
            FacingDx = 1f,
            FacingDy = 0f
        };

        var client = new ConnectedClient(player);
        UpdatePlayerWeaponState(client);
        _checkpoints.Save(client); // first checkpoint = the spawn point

        Clients[socket] = client;

        return player;
    }

    /// <summary>
    /// Applies a Decorator pattern upgrade to the player's weapon.
    /// </summary>
    public static void UpdatePlayerWeaponState(ConnectedClient client)
    {
        var weapon = client.Weapon;
        client.State.BaseWeaponName = weapon.Name;
        client.State.WeaponDamage = weapon.Damage;
        client.State.WeaponInterval = weapon.Interval;
        client.State.WeaponReach = weapon.Reach;
        client.State.WeaponHalfWidth = weapon.HalfWidth;

        if (weapon is WeaponDecorator decorator)
        {
            var applied = decorator.GetAppliedDecorators();
            client.State.WeaponName = applied.Count > 0
                ? $"{weapon.Name} (+{string.Join(", +", applied)})"
                : weapon.Name;
        }
        else
        {
            client.State.WeaponName = weapon.Name;
        }
    }

    /// <summary>
    /// Applies a Decorator pattern upgrade to the player's weapon with validation and limits.
    /// </summary>
    public bool UpgradeWeapon(WebSocket socket, string upgradeType)
    {
        if (!Clients.TryGetValue(socket, out var client))
            return false;

        switch (upgradeType.ToLowerInvariant())
        {
            case "speed":
                if (client.Weapon.Interval <= AttackSpeedDecorator.MinInterval + 0.001f)
                {
                    Console.WriteLine($"[Weapon Upgrade] Player {client.State.Id} speed upgrade skipped: already at minimum interval ({AttackSpeedDecorator.MinInterval:0.00}s).");
                    return false;
                }
                client.Weapon = new AttackSpeedDecorator(client.Weapon);
                break;

            case "damage":
                if (client.Weapon.Damage >= DamageBoostDecorator.MaxDamage - 0.001f)
                {
                    Console.WriteLine($"[Weapon Upgrade] Player {client.State.Id} damage upgrade skipped: already at max damage ({DamageBoostDecorator.MaxDamage:0.0}).");
                    return false;
                }
                client.Weapon = new DamageBoostDecorator(client.Weapon);
                break;

            case "range":
                if (client.Weapon.Reach >= RangeDecorator.MaxReach - 0.001f)
                {
                    Console.WriteLine($"[Weapon Upgrade] Player {client.State.Id} range upgrade skipped: already at max reach ({RangeDecorator.MaxReach:0.00}).");
                    return false;
                }
                client.Weapon = new RangeDecorator(client.Weapon);
                break;

            case "reset":
                client.Weapon = new WhipWeapon();
                break;

            default:
                return false;
        }

        UpdatePlayerWeaponState(client);

        Console.WriteLine($"[Weapon Upgrade] Player {client.State.Id} applied '{upgradeType}' -> " +
                          $"{client.State.WeaponName} " +
                          $"(Damage: {client.Weapon.Damage:0.0}, " +
                          $"Interval: {client.Weapon.Interval:0.00}s, " +
                          $"Reach: {client.Weapon.Reach:0.00}, " +
                          $"HalfWidth: {client.Weapon.HalfWidth:0.00})");
        return true;
    }

    public void RemovePlayer(WebSocket socket)
    {
        if (Clients.TryRemove(socket, out var client))
            _checkpoints.Forget(client.State.Id);
    }

    /// <summary>
    /// Advances the enemy spawner, moves enemies toward nearest player,
    /// executes player attacks, applies enemy collision damage, and removes dead enemies.
    /// </summary>
    public void Tick(float deltaTime)
    {
        while (_pendingActions.TryDequeue(out var action))
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Server] Error executing pending action: {ex.Message}");
            }
        }

        Spawner.Update(deltaTime);

        var clients = Clients.Values.ToList();
        var players = clients.Select(c => c.State).ToList();
        if (players.Count == 0)
            return;

        // 1. Enemy Movement using Iterator
        var enemyIterator = Spawner.CreateIterator();

        while (enemyIterator.HasNext())
        {
            var enemy = enemyIterator.Next();

            var target = players.MinBy(p =>
                Vector2.DistanceSquared(enemy.Position, new Vector2(p.X, p.Y)))!;

            enemy.Update(new Vector2(target.X, target.Y), deltaTime);
        }

        // 2. Player Attacks (Bridge: attack pattern + weapon)
        var clientIterator = CreateIterator();
        while (clientIterator.HasNext())
        {
            var client = clientIterator.Next();
            if (client.State.AttackAnimTimer > 0f)
            {
                client.State.AttackAnimTimer = MathF.Max(0f, client.State.AttackAnimTimer - deltaTime);
            }

            // Only attack if alive
            if (client.State.Health <= 0)
                continue;

            client.AttackCooldown -= deltaTime;
            if (client.AttackCooldown <= 0f)
            {
                // Reset cooldown using Interval. Ensures at most one attack per tick.
                client.AttackCooldown = client.Attack.Interval;
                client.State.AttackAnimTimer = 0.15f; // Active visual swing duration
                client.Attack.Execute(client.State, Spawner.Enemies);
            }
        }

        // 3. Enemy-to-Player Collision Damage (Chain of Responsibility)
        const float CollisionRange = 0.8f;
        const float CollisionDamage = 10f;

        var collisionClientIterator = CreateIterator();
        while (collisionClientIterator.HasNext())
        {
            var client = collisionClientIterator.Next();
            if (client.State.Health <= 0)
                continue;

            client.DamageCooldown = MathF.Max(0f, client.DamageCooldown - deltaTime);
            RegenerateShield(client, deltaTime);

            Vector2 playerPos = new(client.State.X, client.State.Y);
            bool touchingEnemy = false;
            var touchIterator = Spawner.CreateIterator();
            while (touchIterator.HasNext() && !touchingEnemy)
            {
                var e = touchIterator.Next();
                touchingEnemy = e.Health > 0 &&
                                Vector2.Distance(playerPos, e.Position) <= CollisionRange;
            }

            if (touchingEnemy)
            {
                // The server only sends the request to the first handler;
                // the chain decides whether it is ignored, dodged, reduced or absorbed.
                ApplyDamage(client, CollisionDamage);
            }
        }

        // 4. Authoritative Dead Enemy Removal
        // Gather dead IDs first (EnemyIterator) to avoid modifying Spawner.Enemies during iteration,
        // then remove them through DeadEnemyIdIterator.
        var deadEnemyIds = new DeadEnemyIdCollection();
        var aliveCheckIterator = Spawner.CreateIterator();
        while (aliveCheckIterator.HasNext())
        {
            var enemy = aliveCheckIterator.Next();
            if (enemy.Health <= 0f)
                deadEnemyIds.Add(enemy.Id);
        }

        var deadIdIterator = deadEnemyIds.CreateIterator();
        while (deadIdIterator.HasNext())
        {
            int deadId = deadIdIterator.Next();
            var deadEnemy = Spawner.Enemies.FirstOrDefault(e => e.Id == deadId);

            Spawner.RemoveEnemy(deadId);

            // Template Method: drop loot, give XP and (for tanks) split.
            if (deadEnemy is not null)
                _deathHandlers[deadEnemy.EnemyType].HandleDeath(deadEnemy, this);
        }

        // 5. Loot pickup and expiry
        UpdateLoot(deltaTime, clients);

        // 6. Checkpoints and respawn (Memento)
        UpdateCheckpoints(clients, deltaTime);
    }

    /// <summary>
    /// Memento: saves a checkpoint for every healthy player every <see cref="CheckpointInterval"/>
    /// seconds, and brings a dead player back to the latest checkpoint after <see cref="RespawnDelay"/>.
    /// </summary>
    private void UpdateCheckpoints(List<ConnectedClient> clients, float deltaTime)
    {
        foreach (var client in clients)
        {
            if (client.State.Health <= 0f)
            {
                client.RespawnTimer += deltaTime;
                if (client.RespawnTimer >= RespawnDelay && _checkpoints.RestoreLatest(client))
                    Console.WriteLine($"[Checkpoint] Player {client.State.Id} respawned at ({client.State.X:0.0}, {client.State.Y:0.0}).");
                continue;
            }

            client.CheckpointTimer += deltaTime;
            if (client.CheckpointTimer >= CheckpointInterval &&
                client.State.Health >= client.State.MaxHealth * CheckpointMinHealthFraction)
            {
                client.CheckpointTimer = 0f;
                _checkpoints.Save(client);
            }
        }
    }

    /// <summary>
    /// Sends a damage request through the damage chain and returns a short description of the result.
    /// </summary>
    public string ApplyDamage(ConnectedClient client, float amount)
    {
        float healthBefore = client.State.Health;
        var request = new DamageRequest(client, amount);
        _damageChain.Handle(request);

        if (request.Outcome is not null)
        {
            client.State.DefenseEventText = request.Outcome;
            client.State.DefenseEventId++;
            return request.Outcome;
        }

        float lost = healthBefore - client.State.Health;
        return lost > 0f ? $"-{lost:0} HP" : "ignored (invulnerable)";
    }

    private static void RegenerateShield(ConnectedClient client, float deltaTime)
    {
        if (client.ShieldRegenDelay > 0f)
        {
            client.ShieldRegenDelay = MathF.Max(0f, client.ShieldRegenDelay - deltaTime);
            return;
        }

        client.State.Shield = MathF.Min(client.State.MaxShield, client.State.Shield + ShieldRegenPerSecond * deltaTime);
    }

    /// <summary>Places a loot item near (x, y), slightly scattered so drops don't overlap.</summary>
    public void DropLoot(LootItem item, float x, float y)
    {
        int maxCoord = GameSettings.Instance.GridSize - 1;
        item.X = Math.Clamp(x + (Random.Shared.NextSingle() - 0.5f) * 0.6f, 0, maxCoord);
        item.Y = Math.Clamp(y + (Random.Shared.NextSingle() - 0.5f) * 0.6f, 0, maxCoord);

        lock (_lootLock)
        {
            item.Id = _nextLootId++;
            _loot.Add(item);
        }
    }

    /// <summary>Returns the living player closest to (x, y), or null if nobody is alive.</summary>
    public PlayerState? FindNearestLivingPlayer(float x, float y)
    {
        var position = new Vector2(x, y);
        return Clients.Values
            .Select(c => c.State)
            .Where(p => p.Health > 0)
            .MinBy(p => Vector2.DistanceSquared(position, new Vector2(p.X, p.Y)));
    }

    private void UpdateLoot(float deltaTime, List<ConnectedClient> clients)
    {
        lock (_lootLock)
        {
            for (int i = _loot.Count - 1; i >= 0; i--)
            {
                var item = _loot[i];
                item.Age += deltaTime;

                var picker = clients.FirstOrDefault(c =>
                    c.State.Health > 0 &&
                    Vector2.Distance(new Vector2(c.State.X, c.State.Y), new Vector2(item.X, item.Y)) <= LootPickupRange);

                if (picker is not null)
                {
                    ApplyLoot(picker.State, item);
                    _loot.RemoveAt(i);
                }
                else if (item.Age >= LootLifetime)
                {
                    _loot.RemoveAt(i);
                }
            }
        }
    }

    private static void ApplyLoot(PlayerState player, LootItem item)
    {
        switch (item.Type)
        {
            case LootType.Coin:
                player.Coins += item.Amount;
                break;
            case LootType.HealthOrb:
                player.Health = MathF.Min(player.MaxHealth, player.Health + item.Amount);
                break;
        }
    }

    public List<LootState> GetLootSnapshot()
    {
        lock (_lootLock) return _loot.Select(l => l.ToState()).ToList();
    }

    public List<PlayerState> GetSnapshot()
    {
        return Clients.Values.Select(c => c.State).ToList();
    }

    public List<EnemyState> GetEnemySnapshot() => Spawner.GetSnapshot();

    public List<TileState> GetTileSnapshot() => _tiles.Select(t => t.ToState()).ToList();

    public bool IsBlocked(int x, int y) =>
        _tiles.Any(t => t.IsBlocking && t.X == x && t.Y == y);
}