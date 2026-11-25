using Rogue.Server.Game;

namespace Rogue.Server.Proxy;

/// <summary>
/// Subject of the Proxy pattern: applies a weapon upgrade to a player.
/// The real service and every proxy implement it, so <see cref="GameServer"/>
/// cannot tell which one it is talking to.
/// </summary>
public interface IWeaponUpgradeService
{
    /// <param name="upgradeType">"damage", "speed", "range" or "reset".</param>
    /// <returns>True if the upgrade was applied.</returns>
    bool Upgrade(ConnectedClient client, string upgradeType);
}
