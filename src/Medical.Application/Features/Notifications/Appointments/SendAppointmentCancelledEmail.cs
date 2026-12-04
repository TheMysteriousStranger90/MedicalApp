using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;
using Medical.Domain.Appointments;
using Microsoft.Extensions.Options;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// Sends the cancellation e-mail with a calendar cancellation to one recipient, always (the cancellation has happened).
/// The reason is shown only to the patient and only when the clinic cancelled: a reason the patient typed is often about
/// their health and stays in the application.
/// </summary>
internal sealed class SendAppointmentCancelledEmail(
    INotificationQueries queries,
    AppointmentMailer mailer,
    ClinicTimeFormatter formatter,
    IOptions<NotificationOptions> options) : IOutboxMessageHandler<AppointmentCancelledNotification>
{
    public async Task<OutboxResult> HandleAsync(AppointmentCancelledNotification message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var appointment = await queries.GetAppointmentAsync(new AppointmentId(message.AppointmentId), cancellationToken);
        if (appointment is null)
        {
            return OutboxResult.Skip(AppointmentErrors.NotFound.Code);
        }

        // Unknown initiator (rows from before it was recorded): treat as the patient's, so a reason is never shown.
        var cancelledBy = appointment.CancelledBy ?? CancellationInitiator.Patient;
        var showReason = message.Recipient == NotificationRecipient.Patient && cancelledBy == CancellationInitiator.Clinic;
        var email = new AppointmentCancelledEmail(
            message.Recipient,
            cancelledBy,
            formatter.Format(appointment.StartsAt),
            appointment.DoctorName,
            appointment.Specialization,
            appointment.PatientName,
            showReason ? appointment.CancellationReason : null,
            options.Value.AppointmentUrl(appointment.AppointmentId));
        var invite = mailer.CalendarInvite(appointment, appointment.CalendarSummaryFor(message.Recipient), isCancellation: true);

        return await mailer.SendAsync(appointment.UserIdOf(message.Recipient), email.Subject, email, invite, cancellationToken);
    }
}
