using Medical.Domain.Appointments;
using Medical.Domain.Common;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// What appointment e-mails may show, read when the e-mail is sent. Deliberately without symptoms, notes or anything of
/// the medical record: what is not loaded cannot end up in an e-mail.
/// </summary>
/// <param name="CancellationReason">Shown only to the patient, and only when the clinic cancelled.</param>
/// <param name="MedicalRecordId">The record created when the appointment was completed; null before.</param>
public sealed record AppointmentNotificationData(
    Guid AppointmentId,
    AppointmentStatus Status,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string DoctorName,
    string Specialization,
    UserId DoctorUserId,
    string PatientName,
    UserId PatientUserId,
    CancellationInitiator? CancelledBy,
    string? CancellationReason,
    Guid? MedicalRecordId)
{
    /// <summary>The account an e-mail to <paramref name="recipient"/> goes to.</summary>
    public UserId UserIdOf(NotificationRecipient recipient) =>
        recipient == NotificationRecipient.Patient ? PatientUserId : DoctorUserId;

    /// <summary>The calendar title: the patient sees the doctor, the doctor sees the patient.</summary>
    public string CalendarSummaryFor(NotificationRecipient recipient) =>
        recipient == NotificationRecipient.Patient
            ? $"Appointment with {DoctorName} ({Specialization})"
            : $"Appointment with {PatientName}";
}
