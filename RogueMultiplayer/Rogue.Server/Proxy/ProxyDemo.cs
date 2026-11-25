using Rogue.Server.Game;
using Rogue.Shared.Models;

namespace Rogue.Server.Proxy;

/// <summary>
/// Console demo of the Proxy pattern: the same upgrade requests go through
/// each kind of proxy in turn, then through all three chained together.
/// Run with: dotnet run --project Rogue.Server -- --proxy-demo
/// </summary>
public static class ProxyDemo
{
    public static void Run()
    {
        Console.WriteLine("=== 1. Delayed creation (LazyUpgradeServiceProxy) ===\n");
        var lazy = new LazyUpgradeServiceProxy();
        Console.WriteLine($"  Real service created at start? {lazy.IsRealServiceCreated}");
        lazy.Upgrade(NewPlayer(1), "damage");
        Console.WriteLine($"  Real service created after first request? {lazy.IsRealServiceCreated}\n");

        Console.WriteLine("=== 2. Security (UpgradeProtectionProxy) ===\n");
        var security = new UpgradeProtectionProxy(new WeaponUpgradeService());
        var alive = NewPlayer(2);
        var dead = NewPlayer(3);
        dead.State.Health = 0f;
        security.Upgrade(dead, "damage");                 // dead player
        security.Upgrade(alive, "godmode");               // not an allowed type
        security.Upgrade(alive, "damage");                // allowed
        security.Upgrade(alive, "damage");                // spam inside the cooldown
        Thread.Sleep(UpgradeProtectionProxy.CooldownMs + 50);
        security.Upgrade(alive, "damage");                // allowed again after the cooldown
        Console.WriteLine();

        Console.WriteLine("=== 3. Added functionality (UpgradeLoggingProxy) ===\n");
        var logging = new UpgradeLoggingProxy(new WeaponUpgradeService());
        var player = NewPlayer(4);
        logging.Upgrade(player, "speed");
        logging.Upgrade(player, "unknown");
        Console.WriteLine();

        Console.WriteLine("=== 4. All three chained (as used by GameServer) ===\n");
        IWeaponUpgradeService chain = new UpgradeLoggingProxy(new UpgradeProtectionProxy(new LazyUpgradeServiceProxy()));
        var p = NewPlayer(5);
        chain.Upgrade(p, "range");
        chain.Upgrade(p, "range");
        Console.WriteLine();
    }

    private static ConnectedClient NewPlayer(int id) =>
        new(new PlayerState { Id = id, Health = 100f, MaxHealth = 100f });
}
