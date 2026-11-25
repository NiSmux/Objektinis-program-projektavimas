namespace Rogue.Server.ChainOfResponsibility;

/// <summary>Concrete handler at the end of the chain: subtracts what is left from health.</summary>
public class ApplyDamageHandler : DamageHandler
{
    public override void Handle(DamageRequest request)
    {
        var state = request.Target.State;

        if (request.Amount > 0f)
            state.Health = MathF.Max(0f, state.Health - request.Amount);
        else
            request.Outcome = "BLOCKED";

        request.Target.DamageCooldown = InvulnerabilityDuration;

        PassToNext(request);
    }
}
