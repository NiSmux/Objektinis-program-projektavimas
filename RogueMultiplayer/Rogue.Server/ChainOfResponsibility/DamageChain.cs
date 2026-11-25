namespace Rogue.Server.ChainOfResponsibility;

/// <summary>Builds the damage chain in the order a hit is checked.</summary>
public static class DamageChain
{
    public static DamageHandler Create()
    {
        var first = new InvulnerabilityHandler();

        first.SetNext(new DodgeHandler())
             .SetNext(new ArmorHandler())
             .SetNext(new ShieldHandler())
             .SetNext(new ApplyDamageHandler());

        return first;
    }
}
