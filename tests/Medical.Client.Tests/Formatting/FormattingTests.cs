using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using Medical.Client.Configuration;
using Medical.Client.Formatting;
using Medical.Contracts.V1;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Medical.Client.Tests.Formatting;

public sealed class FormattingTests
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

    [Fact]
    public void ToDisplay_MoneyWithNanos_ShowsTwoDecimalsAndCurrency()
    {
        var money = new Money { Units = 120, Nanos = 500_000_000, CurrencyCode = "USD" };

        var text = money.ToDisplay(EnUs);

        Assert.Equal("120.50 USD", text);
    }

    [Fact]
    public void ToClinicTime_UtcInstant_IsShownInTheClinicTimeZone()
    {
        var clock = Clock("Europe/Kyiv", DateTimeOffset.UnixEpoch);
        var instant = Timestamp.FromDateTimeOffset(new DateTimeOffset(2030, 1, 7, 7, 0, 0, TimeSpan.Zero));

        var local = clock.ToClinicTime(instant);

        Assert.Equal(new DateTime(2030, 1, 7, 9, 0, 0), local.DateTime);
        Assert.Equal("09:00", clock.FormatTime(instant));
    }

    [Fact]
    public void Today_LateEveningUtc_IsAlreadyTheNextDayInTheClinic()
    {
        var clock = Clock("Europe/Kyiv", new DateTimeOffset(2030, 1, 7, 23, 30, 0, TimeSpan.Zero));

        Assert.Equal(new DateOnly(2030, 1, 8), clock.Today);
    }

    [Theory]
    [InlineData(DayOfWeek.Monday, Weekday.Monday)]
    [InlineData(DayOfWeek.Sunday, Weekday.Sunday)]
    public void DayOfWeekConversion_RoundTrips(DayOfWeek day, Weekday weekday)
    {
        Assert.Equal(weekday, day.ToProto());
        Assert.Equal(day, weekday.ToDayOfWeek());
    }

    private static ClinicClock Clock(string timeZoneId, DateTimeOffset now) =>
        new(Options.Create(new ClinicOptions { TimeZoneId = timeZoneId, Culture = "en-US" }), new FakeTimeProvider(now));
}
