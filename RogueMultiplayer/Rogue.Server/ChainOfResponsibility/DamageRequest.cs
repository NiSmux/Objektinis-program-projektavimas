using Rogue.Server.Game;

namespace Rogue.Server.ChainOfResponsibility;

/// <summary>
/// The request passed along the damage chain. Handlers may lower <see cref="Amount"/>,
/// or stop the chain and describe what happened in <see cref="Outcome"/>.
/// </summary>
public class DamageRequest
{
    public DamageRequest(ConnectedClient target, float amount)
    {
        Target = target;
        Amount = amount;
    }

    public ConnectedClient Target { get; }

    /// <summary>Damage still left to apply. Handlers further down the chain see the reduced value.</summary>
    public float Amount { get; set; }

    /// <summary>Short text shown to the player (e.g. "DODGED!"), or null for nothing.</summary>
    public string? Outcome { get; set; }
}
