using Medical.Application.Abstractions.Notifications;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// The booking e-mail: a confirmation for the patient, "new appointment" for the doctor. Only time, names, the
/// specialization and a link; never symptoms.
/// </summary>
public sealed record AppointmentBookedEmail(
    NotificationRecipient Recipient,
    ClinicTime StartsAt,
    string DoctorName,
    string Specialization,
    string PatientName,
    string AppointmentUrl) : IEmailTemplateModel
{
    public bool ToPatient => Recipient == NotificationRecipient.Patient;

    public string Subject => ToPatient
        ? $"Appointment confirmed: {StartsAt.Date} at {StartsAt.Time}"
        : $"New appointment: {StartsAt.Date} at {StartsAt.Time}";

    public string Heading => ToPatient ? "Your appointment is confirmed" : "New appointment";

    public string Lead => ToPatient
        ? $"Your appointment with {DoctorName} ({Specialization}) is booked."
        : $"{PatientName} booked an appointment with you.";

    public string ToText() =>
        $"""
        {Heading}

        {Lead}

        When: {StartsAt}

        View the appointment: {AppointmentUrl}

        A calendar invitation is attached.
        """;
}
