using Medical.Application.Abstractions.Notifications;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>Tells the patient that the visit summary is ready: a link only, never diagnoses or anything of the record.</summary>
public sealed record AppointmentCompletedEmail(
    ClinicTime StartsAt,
    string DoctorName,
    string Specialization,
    string SummaryUrl) : IEmailTemplateModel
{
    public const string Subject = "Your visit summary is available";

    public string Lead => $"Your visit with {DoctorName} ({Specialization}) on {StartsAt} is complete.";

    public string ToText() =>
        $"""
        {Subject}

        {Lead}

        Your visit summary is available in MedicalApp: {SummaryUrl}

        For your privacy, e-mails from MedicalApp never contain medical details. Please sign in to read the summary.
        """;
}
