using Rogue.Server.Game;

namespace Rogue.Server.Proxy;

/// <summary>
/// Virtual proxy (delayed creation): the real upgrade service is not created
/// when the server starts, only when the first player actually asks for an upgrade.
/// </summary>
public class LazyUpgradeServiceProxy : IWeaponUpgradeService
{
    private WeaponUpgradeService? _real;

    public bool IsRealServiceCreated => _real != null;

    public bool Upgrade(ConnectedClient client, string upgradeType)
    {
        if (_real == null)
        {
            Console.WriteLine("[Proxy:Lazy] First upgrade request - creating WeaponUpgradeService now");
            _real = new WeaponUpgradeService();
        }

        return _real.Upgrade(client, upgradeType);
    }
}
