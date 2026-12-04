using Medical.Application.Abstractions.Notifications;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>The reminder to the patient.</summary>
/// <param name="Day">"today", "tomorrow" or "on {date}".</param>
public sealed record AppointmentReminderEmail(
    ClinicTime StartsAt,
    string Day,
    string DoctorName,
    string Specialization,
    string AppointmentUrl) : IEmailTemplateModel
{
    public string Subject => $"Reminder: appointment {Day} at {StartsAt.Time}";

    public const string Heading = "Appointment reminder";

    public string Lead => $"This is a reminder of your appointment with {DoctorName} ({Specialization}) {Day} at {StartsAt.Time}.";

    public string ToText() =>
        $"""
        {Heading}

        {Lead}

        When: {StartsAt}

        View the appointment: {AppointmentUrl}

        If you cannot come, please cancel the appointment in MedicalApp so that another patient can take the time.
        """;
}
