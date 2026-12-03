namespace Medical.Domain.Common;

public static class ValidityPeriodErrors
{
    public static readonly Error EndBeforeStart =
        Error.Validation("validity.end-before-start", "The end date cannot be before the start date.");
}
