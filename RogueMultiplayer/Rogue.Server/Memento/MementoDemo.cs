using System.Reflection;
using Rogue.Server.Combat;
using Rogue.Server.Game;
using Rogue.Shared.Models;

namespace Rogue.Server.Memento;

/// <summary>
/// Console demo of the Memento pattern: a player saves a checkpoint, loses health,
/// moves and upgrades the weapon, then is restored; shows what the caretaker can and cannot see.
/// Run with: dotnet run --project Rogue.Server -- --memento-demo
/// </summary>
public static class MementoDemo
{
    public static void Run()
    {
        var player = new ConnectedClient(new PlayerState { Id = 1, X = 3, Y = 3, Health = 100, MaxHealth = 100, Shield = 20 })
        {
            Weapon = new WhipWeapon()
        };
        GameServer.UpdatePlayerWeaponState(player);
        var caretaker = new CheckpointCaretaker();

        Console.WriteLine("=== 1. Save a checkpoint ===\n");
        Print(player);
        caretaker.Save(player);
        Console.WriteLine($"  Checkpoints stored: {caretaker.Count(1)}\n");

        Console.WriteLine("=== 2. Play on: move, upgrade weapon, die ===\n");
        player.State.X = 7.5f;
        player.State.Y = 1.0f;
        player.Weapon = new DamageBoostDecorator(new RangeDecorator(player.Weapon));
        GameServer.UpdatePlayerWeaponState(player);
        player.State.Shield = 0;
        player.State.Health = 0;
        Print(player);

        Console.WriteLine("\n=== 3. Restore the latest checkpoint ===\n");
        caretaker.RestoreLatest(player);
        Print(player);

        Console.WriteLine("\n=== 4. What the caretaker can see ===\n");
        IPlayerMemento memento = player.SaveCheckpoint();
        Type concrete = memento.GetType();
        Console.WriteLine($"  Members of IPlayerMemento: {string.Join(", ", typeof(IPlayerMemento).GetProperties().Select(p => p.Name))}");
        Console.WriteLine($"  Concrete type: {concrete.Name}, nested private: {concrete.IsNestedPrivate}");
        Console.WriteLine($"  Saved values (X, Y, Health, Shield, Weapon) are reachable only inside ConnectedClient.");

        Console.WriteLine("\n=== 5. A checkpoint cannot be restored into another player ===\n");
        var other = new ConnectedClient(new PlayerState { Id = 2 }) { Weapon = new WhipWeapon() };
        try
        {
            other.RestoreCheckpoint(memento);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"  Rejected: {ex.Message.Split(" (Parameter")[0]}");
        }
        Console.WriteLine();
    }

    private static void Print(ConnectedClient c) =>
        Console.WriteLine($"  Player {c.State.Id}: pos ({c.State.X:0.0}, {c.State.Y:0.0})  HP {c.State.Health:0}  " +
                          $"shield {c.State.Shield:0}  weapon {c.State.WeaponName} (dmg {c.Weapon.Damage:0}, reach {c.Weapon.Reach:0.0})");
}
