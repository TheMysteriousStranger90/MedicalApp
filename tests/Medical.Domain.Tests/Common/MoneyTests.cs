using Medical.Domain.Common;

namespace Medical.Domain.Tests.Common;

public sealed class MoneyTests
{
    [Fact]
    public void Create_ValidAmountAndCurrency_ReturnsMoney()
    {
        var result = Money.Create(120.50m, "UAH");

        Assert.True(result.IsSuccess);
        Assert.Equal(120.50m, result.Value.Amount);
        Assert.Equal("UAH", result.Value.Currency);
    }

    [Fact]
    public void Create_NegativeAmount_ReturnsNegativeError()
    {
        var result = Money.Create(-1m, "USD");

        Assert.Equal(MoneyErrors.Negative, result.Error);
    }

    [Fact]
    public void Create_MoreThanTwoDecimalPlaces_ReturnsTooPreciseError()
    {
        var result = Money.Create(10.005m, "USD");

        Assert.Equal(MoneyErrors.TooPrecise, result.Error);
    }

    [Theory]
    [InlineData("usd")]
    [InlineData("US")]
    [InlineData("USDT")]
    [InlineData("")]
    public void Create_InvalidCurrency_ReturnsInvalidCurrencyError(string currency)
    {
        var result = Money.Create(10m, currency);

        Assert.Equal(MoneyErrors.InvalidCurrency, result.Error);
    }
}
