using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;
using Medical.Domain.Appointments;
using Microsoft.Extensions.Options;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// Tells the patient that the visit summary is available, always (the visit has happened): a link to the medical record,
/// never its contents.
/// </summary>
internal sealed class SendAppointmentCompletedEmail(
    INotificationQueries queries,
    AppointmentMailer mailer,
    ClinicTimeFormatter formatter,
    IOptions<NotificationOptions> options) : IOutboxMessageHandler<AppointmentCompletedNotification>
{
    public async Task<OutboxResult> HandleAsync(AppointmentCompletedNotification message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var appointment = await queries.GetAppointmentAsync(new AppointmentId(message.AppointmentId), cancellationToken);
        if (appointment is null)
        {
            return OutboxResult.Skip(AppointmentErrors.NotFound.Code);
        }

        var links = options.Value;
        var email = new AppointmentCompletedEmail(
            formatter.Format(appointment.StartsAt),
            appointment.DoctorName,
            appointment.Specialization,
            appointment.MedicalRecordId is { } recordId ? links.MedicalRecordUrl(recordId) : links.AppointmentUrl(appointment.AppointmentId));

        return await mailer.SendAsync(appointment.PatientUserId, AppointmentCompletedEmail.Subject, email, calendarInvite: null, cancellationToken);
    }
}
