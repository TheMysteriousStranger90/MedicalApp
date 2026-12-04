using Microsoft.Extensions.Options;

namespace Medical.Application.Common;

/// <summary>Converts between the clinic's calendar days and UTC instants.</summary>
public sealed class ClinicCalendar(IOptions<ClinicOptions> options, TimeProvider timeProvider)
{
    private readonly ClinicOptions settings = options.Value;

    public TimeZoneInfo TimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);

    public string Currency => settings.Currency;

    public DateTimeOffset Now => timeProvider.GetUtcNow();

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Now, TimeZone).DateTime);

    /// <summary>The last day for which time slots are generated.</summary>
    public DateOnly SlotHorizonEnd => Today.AddDays(settings.SlotHorizonDays);

    /// <summary>The UTC instants of the start of <paramref name="from"/> and the end of <paramref name="to"/> in the clinic's time zone.</summary>
    public (DateTimeOffset Start, DateTimeOffset End) ToUtcRange(DateOnly from, DateOnly to) =>
        (StartOfDay(from), StartOfDay(to.AddDays(1)));

    private DateTimeOffset StartOfDay(DateOnly date)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, TimeZone));
    }
}
