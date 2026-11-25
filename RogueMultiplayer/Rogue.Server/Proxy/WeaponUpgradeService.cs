using Rogue.Server.Combat;
using Rogue.Server.Game;

namespace Rogue.Server.Proxy;

/// <summary>
/// Real subject of the Proxy pattern: actually wraps the player's weapon in
/// a decorator (Decorator pattern) and respects each decorator's limits.
/// </summary>
public class WeaponUpgradeService : IWeaponUpgradeService
{
    public bool Upgrade(ConnectedClient client, string upgradeType)
    {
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

        GameServer.UpdatePlayerWeaponState(client);

        Console.WriteLine($"[Weapon Upgrade] Player {client.State.Id} applied '{upgradeType}' -> " +
                          $"{client.State.WeaponName} " +
                          $"(Damage: {client.Weapon.Damage:0.0}, " +
                          $"Interval: {client.Weapon.Interval:0.00}s, " +
                          $"Reach: {client.Weapon.Reach:0.00}, " +
                          $"HalfWidth: {client.Weapon.HalfWidth:0.00})");
        return true;
    }
}
