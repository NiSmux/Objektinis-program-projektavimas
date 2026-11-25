using System.Diagnostics;
using Rogue.Server.Game;

namespace Rogue.Server.Proxy;

/// <summary>
/// Logging proxy (added functionality): adds request logging, timing and
/// statistics around the service without changing the service itself.
/// </summary>
public class UpgradeLoggingProxy : IWeaponUpgradeService
{
    private readonly IWeaponUpgradeService _inner;

    public int TotalRequests { get; private set; }
    public int AcceptedRequests { get; private set; }

    public UpgradeLoggingProxy(IWeaponUpgradeService inner) => _inner = inner;

    public bool Upgrade(ConnectedClient client, string upgradeType)
    {
        TotalRequests++;
        var timer = Stopwatch.StartNew();

        bool accepted = _inner.Upgrade(client, upgradeType);

        timer.Stop();
        if (accepted) AcceptedRequests++;

        Console.WriteLine($"[Proxy:Log] Player {client.State.Id} '{upgradeType}' -> " +
                          $"{(accepted ? "accepted" : "rejected")} in {timer.Elapsed.TotalMilliseconds:0.000} ms " +
                          $"(accepted {AcceptedRequests}/{TotalRequests})");
        return accepted;
    }
}
