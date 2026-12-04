namespace Medical.Application.Common;

/// <summary>Settings of the clinic, bound from the "Clinic" configuration section.</summary>
public sealed class ClinicOptions
{
    public const string SectionName = "Clinic";

    /// <summary>IANA or Windows time zone in which schedules are kept, for example "Europe/Kyiv".</summary>
    public string TimeZoneId { get; set; } = "UTC";

    /// <summary>ISO 4217 currency of consultation fees.</summary>
    public string Currency { get; set; } = "USD";

    /// <summary>How many days ahead bookable time slots are generated.</summary>
    public int SlotHorizonDays { get; set; } = 84;
}
