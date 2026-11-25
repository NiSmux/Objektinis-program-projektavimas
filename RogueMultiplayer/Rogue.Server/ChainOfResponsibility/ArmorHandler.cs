namespace Rogue.Server.ChainOfResponsibility;

/// <summary>Concrete handler: armor lowers every hit by a flat amount, then passes it on.</summary>
public class ArmorHandler : DamageHandler
{
    private readonly float _armor;

    public ArmorHandler(float armor = 2f)
    {
        _armor = armor;
    }

    public override void Handle(DamageRequest request)
    {
        request.Amount = MathF.Max(0f, request.Amount - _armor);
        PassToNext(request);
    }
}
