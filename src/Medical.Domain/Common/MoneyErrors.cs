namespace Medical.Domain.Common;

public static class MoneyErrors
{
    public static readonly Error Negative = Error.Validation("money.negative", "The amount cannot be negative.");

    public static readonly Error TooPrecise =
        Error.Validation("money.too-precise", "The amount can have at most two decimal places.");

    public static readonly Error InvalidCurrency =
        Error.Validation("money.invalid-currency", "The currency must be a three-letter ISO 4217 code.");
}
