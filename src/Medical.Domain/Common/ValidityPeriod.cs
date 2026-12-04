namespace Medical.Domain.Common;

/// <summary>An inclusive range of calendar dates; an unset end means "until further notice".</summary>
public sealed record ValidityPeriod
{
    private ValidityPeriod(DateOnly from, DateOnly? to)
    {
        From = from;
        To = to;
    }

    public DateOnly From { get; }

    public DateOnly? To { get; }

    public static Result<ValidityPeriod> Create(DateOnly from, DateOnly? to) =>
        to is null || to >= from ? new ValidityPeriod(from, to) : ValidityPeriodErrors.EndBeforeStart;

    public bool Contains(DateOnly date) => date >= From && (To is null || date <= To);

    public bool Overlaps(ValidityPeriod other) =>
        (other.To is null || From <= other.To) && (To is null || other.From <= To);
}
