namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>An instant as the clinic shows it in e-mails: local date and time and the name of the time zone.</summary>
/// <param name="Date">For example "Monday, December 7, 2026".</param>
/// <param name="Time">For example "9:00 AM".</param>
/// <param name="TimeZone">For example "Coordinated Universal Time".</param>
public sealed record ClinicTime(string Date, string Time, string TimeZone)
{
    public override string ToString() => $"{Date} at {Time} ({TimeZone})";
}
