namespace Rogue.Server.ChainOfResponsibility;

/// <summary>
/// Concrete handler: shield points absorb damage first.
/// Whatever the shield can't absorb is passed on to the next handler.
/// </summary>
public class ShieldHandler : DamageHandler
{
    /// <summary>Seconds after a hit before the shield starts regenerating.</summary>
    public const float RegenDelay = 3f;

    public override void Handle(DamageRequest request)
    {
        var state = request.Target.State;

        if (state.Shield > 0f && request.Amount > 0f)
        {
            float absorbed = MathF.Min(state.Shield, request.Amount);
            state.Shield -= absorbed;
            request.Amount -= absorbed;
        }

        // Any hit that reaches the shield pauses its regeneration.
        request.Target.ShieldRegenDelay = RegenDelay;

        PassToNext(request);
    }
}
