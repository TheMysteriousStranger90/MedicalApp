using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Notifications;
using Medical.Application.Common;
using Medical.Domain.Appointments;
using Microsoft.Extensions.Options;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// Sends the booking e-mail with a calendar invite to one recipient, only while the appointment is still scheduled:
/// after a cancellation the cancellation e-mail follows, and an invite must not arrive after its cancellation.
/// </summary>
internal sealed class SendAppointmentBookedEmail(
    INotificationQueries queries,
    AppointmentMailer mailer,
    ClinicTimeFormatter formatter,
    IOptions<NotificationOptions> options) : IOutboxMessageHandler<AppointmentBookedNotification>
{
    public async Task<OutboxResult> HandleAsync(AppointmentBookedNotification message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var appointment = await queries.GetAppointmentAsync(new AppointmentId(message.AppointmentId), cancellationToken);
        if (appointment is null)
        {
            return OutboxResult.Skip(AppointmentErrors.NotFound.Code);
        }

        if (appointment.Status != AppointmentStatus.Scheduled)
        {
            return OutboxResult.Skip(NotificationErrors.Outdated.Code);
        }

        var email = new AppointmentBookedEmail(
            message.Recipient,
            formatter.Format(appointment.StartsAt),
            appointment.DoctorName,
            appointment.Specialization,
            appointment.PatientName,
            options.Value.AppointmentUrl(appointment.AppointmentId));
        var invite = mailer.CalendarInvite(appointment, appointment.CalendarSummaryFor(message.Recipient), isCancellation: false);

        return await mailer.SendAsync(appointment.UserIdOf(message.Recipient), email.Subject, email, invite, cancellationToken);
    }
}
