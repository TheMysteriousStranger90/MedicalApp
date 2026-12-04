namespace Medical.Application.Tests.Common;

public sealed class ClinicCalendarTests
{
    [Fact]
    public void ToUtcRange_ClinicEastOfUtc_StartsAtLocalMidnight()
    {
        var calendar = TestData.Calendar("Europe/Kyiv");
        var monday = new DateOnly(2030, 1, 7);

        var (start, end) = calendar.ToUtcRange(monday, monday);

        Assert.Equal(new DateTimeOffset(2030, 1, 6, 22, 0, 0, TimeSpan.Zero), start);
        Assert.Equal(TimeSpan.FromDays(1), end - start);
    }

    [Fact]
    public void Today_LateEveningUtc_IsAlreadyTheNextDayInTheClinic()
    {
        var calendar = TestData.Calendar("Europe/Kyiv", new DateTimeOffset(2030, 1, 7, 23, 30, 0, TimeSpan.Zero));

        var today = calendar.Today;

        Assert.Equal(new DateOnly(2030, 1, 8), today);
    }
}
