using Rogue.Server.Game;

namespace Rogue.Server.Proxy;

/// <summary>
/// Protection proxy (security): the server must not trust the client, so every
/// upgrade request is checked before it reaches the real service.
/// Dead players, unknown upgrade types and request spam are rejected.
/// </summary>
public class UpgradeProtectionProxy : IWeaponUpgradeService
{
    private static readonly HashSet<string> AllowedTypes = new() { "damage", "speed", "range", "reset" };

    /// <summary>Minimum time between two upgrades of the same player.</summary>
    public const int CooldownMs = 500;

    private readonly IWeaponUpgradeService _inner;
    private readonly Dictionary<int, long> _lastUpgradeMs = new();

    public UpgradeProtectionProxy(IWeaponUpgradeService inner) => _inner = inner;

    public bool Upgrade(ConnectedClient client, string upgradeType)
    {
        int id = client.State.Id;

        if (client.State.Health <= 0f)
            return Deny(id, upgradeType, "player is dead");

        if (!AllowedTypes.Contains(upgradeType.ToLowerInvariant()))
            return Deny(id, upgradeType, "unknown upgrade type");

        long now = Environment.TickCount64;
        if (_lastUpgradeMs.TryGetValue(id, out long last) && now - last < CooldownMs)
            return Deny(id, upgradeType, $"too fast, wait {CooldownMs - (now - last)} ms");

        _lastUpgradeMs[id] = now;
        return _inner.Upgrade(client, upgradeType);
    }

    private static bool Deny(int playerId, string upgradeType, string reason)
    {
        Console.WriteLine($"[Proxy:Security] Player {playerId} '{upgradeType}' denied: {reason}");
        return false;
    }
}
