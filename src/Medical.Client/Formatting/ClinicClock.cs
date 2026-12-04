using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using Medical.Client.Configuration;
using Microsoft.Extensions.Options;

namespace Medical.Client.Formatting;

/// <summary>Shows instants in the clinic's time zone, whatever the time zone of the server or the browser.</summary>
public sealed class ClinicClock(IOptions<ClinicOptions> options, TimeProvider timeProvider)
{
    public TimeZoneInfo TimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);

    public CultureInfo Culture { get; } = CultureInfo.GetCultureInfo(options.Value.Culture);

    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), TimeZone);

    public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);

    public DateTimeOffset ToClinicTime(Timestamp timestamp)
    {
        ArgumentNullException.ThrowIfNull(timestamp);
        return TimeZoneInfo.ConvertTime(timestamp.ToDateTimeOffset(), TimeZone);
    }

    /// <summary>The UTC instant at which <paramref name="date"/> starts in the clinic.</summary>
    public Timestamp StartOfDay(DateOnly date) =>
        Timestamp.FromDateTime(TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), TimeZone));

    public string FormatDateTime(Timestamp? timestamp) =>
        timestamp is null ? string.Empty : ToClinicTime(timestamp).ToString("ddd d MMM yyyy, HH:mm", Culture);

    public string FormatTime(Timestamp? timestamp) =>
        timestamp is null ? string.Empty : ToClinicTime(timestamp).ToString("HH:mm", Culture);

    public string FormatDate(DateOnly date) => date.ToString("d MMM yyyy", Culture);

    public string FormatDayHeading(DateOnly date) => date.ToString("dddd, d MMMM", Culture);
}
