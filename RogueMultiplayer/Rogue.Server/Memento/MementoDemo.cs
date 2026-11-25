using Rogue.Server.Combat;
using Rogue.Server.Game;
using Rogue.Shared.Models;

namespace Rogue.Server.Memento;

/// <summary>
/// Console demo of the Memento pattern: a checkpoint is saved, the player moves,
/// upgrades the weapon and dies, then respawns from the checkpoint.
/// Run with: dotnet run --project Rogue.Server -- --memento-demo
/// </summary>
public static class MementoDemo
{
    private const float DeltaTime = 0.05f;

    public static void Run()
    {
        var client = new ConnectedClient(new PlayerState { Id = 1, X = 3f, Y = 3f, Health = 100f, MaxHealth = 100f });
        GameServer.UpdatePlayerWeaponState(client);
        var caretaker = new CheckpointManager();

        Console.WriteLine("=== 1. Checkpoint saved (caretaker stores the memento) ===\n");
        caretaker.Update(client, DeltaTime);
        Print("Saved state ", client);
        Console.WriteLine($"  Caretaker has checkpoint: {caretaker.HasCheckpoint(1)}\n");

        Console.WriteLine("=== 2. Player moves, upgrades the weapon and dies ===\n");
        client.State.X = 7f;
        client.State.Y = 5f;
        client.Weapon = new DamageBoostDecorator(client.Weapon);
        GameServer.UpdatePlayerWeaponState(client);
        client.State.Health = 0f;
        Print("Before death", client);
        Console.WriteLine();

        Console.WriteLine($"=== 3. Respawn after {CheckpointManager.RespawnDelay} s (memento restored) ===\n");
        int ticks = (int)MathF.Ceiling(CheckpointManager.RespawnDelay / DeltaTime) + 1;
        for (int i = 0; i < ticks; i++)
            caretaker.Update(client, DeltaTime);
        Print("Respawned   ", client);
        Console.WriteLine();

        Console.WriteLine("=== 4. Security: memento data is hidden ===\n");
        var memento = client.SaveCheckpoint();
        Console.WriteLine($"  Outside code only sees IPlayerMemento: SavedAt = {memento.SavedAt:HH:mm:ss}");
        Console.WriteLine("  memento.X / memento.Health do not compile - the concrete class is private.");

        var otherPlayer = new ConnectedClient(new PlayerState { Id = 2, Health = 100f, MaxHealth = 100f });
        try
        {
            otherPlayer.RestoreCheckpoint(memento);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"  Player 2 tries to restore player 1's checkpoint: {ex.Message}");
        }
        Console.WriteLine();
    }

    private static void Print(string label, ConnectedClient c) =>
        Console.WriteLine($"  {label}: position ({c.State.X:0.0}, {c.State.Y:0.0})  HP {c.State.Health:0}/{c.State.MaxHealth:0}  weapon {c.State.WeaponName} (damage {c.Weapon.Damage:0})");
}
