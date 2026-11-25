namespace Rogue.Server.ChainOfResponsibility;

/// <summary>Concrete handler: gives the player a chance to dodge the hit completely.</summary>
public class DodgeHandler : DamageHandler
{
    private readonly double _dodgeChance;

    public DodgeHandler(double dodgeChance = 0.15)
    {
        _dodgeChance = dodgeChance;
    }

    public override void Handle(DamageRequest request)
    {
        if (Random.Shared.NextDouble() < _dodgeChance)
        {
            request.Amount = 0f;
            request.Outcome = "DODGED!";
            request.Target.DamageCooldown = InvulnerabilityDuration;
            return; // handled: chain stops
        }

        PassToNext(request);
    }
}
