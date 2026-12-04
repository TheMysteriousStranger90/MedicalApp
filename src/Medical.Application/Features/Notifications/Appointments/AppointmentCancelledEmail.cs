using Medical.Application.Abstractions.Notifications;
using Medical.Domain.Appointments;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// The cancellation e-mail. <see cref="ClinicReason"/> is set only for the patient when the clinic cancelled; a reason
/// the patient typed is never part of the model.
/// </summary>
public sealed record AppointmentCancelledEmail(
    NotificationRecipient Recipient,
    CancellationInitiator CancelledBy,
    ClinicTime StartsAt,
    string DoctorName,
    string Specialization,
    string PatientName,
    string? ClinicReason,
    string AppointmentUrl) : IEmailTemplateModel
{
    // The other e-mails' raw string literals carry the CRLF line breaks of their source files; match them.
    private const string Paragraph = "\r\n\r\n";

    public string Subject => $"Appointment cancelled: {StartsAt.Date} at {StartsAt.Time}";

    public const string Heading = "Appointment cancelled";

    public string Lead => (Recipient, CancelledBy) switch
    {
        (NotificationRecipient.Patient, CancellationInitiator.Patient) =>
            $"Your appointment with {DoctorName} ({Specialization}) has been cancelled as you requested.",
        (NotificationRecipient.Patient, _) =>
            $"We are sorry: the clinic has cancelled your appointment with {DoctorName} ({Specialization}).",
        (_, CancellationInitiator.Patient) =>
            $"{PatientName} cancelled their appointment with you.",
        _ => $"The appointment with {PatientName} has been cancelled."
    };

    public string ToText()
    {
        List<string> paragraphs = [Heading, Lead, $"When: {StartsAt}"];
        if (ClinicReason is not null)
        {
            paragraphs.Add($"Reason: {ClinicReason}");
        }

        paragraphs.Add($"View the appointment: {AppointmentUrl}");
        paragraphs.Add("The attached calendar update removes the appointment from your calendar.");
        return string.Join(Paragraph, paragraphs);
    }
}
