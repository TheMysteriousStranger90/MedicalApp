namespace Medical.Domain.Common;

/// <summary>Identifier of the sign-in account that owns a doctor or patient profile.</summary>
public readonly record struct UserId(Guid Value)
{
    public override string ToString() => Value.ToString();
}
