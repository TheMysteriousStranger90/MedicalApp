using Medical.Application.Features.Notifications.Appointments;

namespace Medical.Application.Tests.Notifications;

public sealed class ClinicTimeFormatterTests
{
    [Fact]
    public void Format_ClinicTimeZone_ShowsLocalDateTimeAndZoneName()
    {
        var calendar = TestData.Calendar("Europe/Kyiv");
        var formatter = new ClinicTimeFormatter(calendar);

        var winter = formatter.Format(new DateTimeOffset(2030, 1, 10, 7, 0, 0, TimeSpan.Zero));
        var summer = formatter.Format(new DateTimeOffset(2030, 7, 10, 6, 0, 0, TimeSpan.Zero));

        Assert.Equal(new ClinicTime("Thursday, January 10, 2030", "9:00 AM", calendar.TimeZone.StandardName), winter);
        Assert.Equal(new ClinicTime("Wednesday, July 10, 2030", "9:00 AM", calendar.TimeZone.DaylightName), summer);
        Assert.Equal($"Thursday, January 10, 2030 at 9:00 AM ({calendar.TimeZone.StandardName})", winter.ToString());
    }

    [Fact]
    public void RelativeDay_ComparedWithTheClinicsToday_SaysTodayTomorrowOrTheDate()
    {
        // TestData.Now is Monday 2030-01-07 08:00 UTC, already Monday 10:00 in Kyiv; 23:00 UTC Monday is Tuesday there.
        var formatter = new ClinicTimeFormatter(TestData.Calendar("Europe/Kyiv"));

        Assert.Equal("today", formatter.RelativeDay(new DateTimeOffset(2030, 1, 7, 20, 0, 0, TimeSpan.Zero)));
        Assert.Equal("tomorrow", formatter.RelativeDay(new DateTimeOffset(2030, 1, 7, 23, 0, 0, TimeSpan.Zero)));
        Assert.Equal("on Wednesday, January 9, 2030", formatter.RelativeDay(new DateTimeOffset(2030, 1, 9, 8, 0, 0, TimeSpan.Zero)));
    }
}
