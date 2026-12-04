using System.Globalization;
using Medical.Application.Common;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>Formats appointment times for e-mails: in the clinic's time zone, with its name, in en-US.</summary>
internal sealed class ClinicTimeFormatter(ClinicCalendar calendar)
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public ClinicTime Format(DateTimeOffset instant)
    {
        var local = TimeZoneInfo.ConvertTime(instant, calendar.TimeZone);
        var zone = calendar.TimeZone.IsDaylightSavingTime(instant) ? calendar.TimeZone.DaylightName : calendar.TimeZone.StandardName;
        return new ClinicTime(local.ToString("dddd, MMMM d, yyyy", Culture), local.ToString("h:mm tt", Culture), zone);
    }

    /// <summary>"today", "tomorrow" or "on {date}", compared with the clinic's current day.</summary>
    public string RelativeDay(DateTimeOffset instant)
    {
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, calendar.TimeZone).DateTime);
        var today = calendar.Today;
        if (day == today)
        {
            return "today";
        }

        return day == today.AddDays(1) ? "tomorrow" : $"on {Format(instant).Date}";
    }
}
