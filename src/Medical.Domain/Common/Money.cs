namespace Medical.Domain.Common;

/// <summary>A non-negative amount in a single currency, with at most two decimal places.</summary>
public sealed record Money
{
    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    /// <summary>ISO 4217 currency code in upper case.</summary>
    public string Currency { get; }

    public static Result<Money> Create(decimal amount, string currency)
    {
        if (amount < 0)
        {
            return MoneyErrors.Negative;
        }

        if (decimal.Round(amount, 2) != amount)
        {
            return MoneyErrors.TooPrecise;
        }

        if (currency is not { Length: 3 } || !currency.All(char.IsAsciiLetterUpper))
        {
            return MoneyErrors.InvalidCurrency;
        }

        return new Money(amount, currency);
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
