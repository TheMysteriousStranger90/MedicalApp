namespace Medical.Client.Configuration;

/// <summary>Bound from the "Clinic" section. The time zone must match the service's Clinic:TimeZoneId.</summary>
public sealed class ClinicOptions
{
    public const string SectionName = "Clinic";

    public string TimeZoneId { get; set; } = "UTC";

    /// <summary>Culture used to format dates and amounts in the UI.</summary>
    public string Culture { get; set; } = "en-US";
}
