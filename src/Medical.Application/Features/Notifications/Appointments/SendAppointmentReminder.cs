using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Notifications;
using Medical.Application.Common;
using Medical.Domain.Appointments;
using Microsoft.Extensions.Options;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// Reminds the patient, only while the reminder still fits: the appointment is scheduled at the time it was booked for,
/// the 24-hour reminder is not yet superseded by the 2-hour one (less than 2 hours left) and the 2-hour one is not late
/// (the appointment has not started). Delayed reminders (an SMTP outage) are therefore dropped, not sent late.
/// </summary>
internal sealed class SendAppointmentReminder(
    INotificationQueries queries,
    AppointmentMailer mailer,
    ClinicTimeFormatter formatter,
    IOptions<NotificationOptions> options,
    ClinicCalendar calendar) : IOutboxMessageHandler<AppointmentReminder>
{
    private static readonly TimeSpan SecondReminderBefore = TimeSpan.FromHours(2);

    public async Task<OutboxResult> HandleAsync(AppointmentReminder message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var appointment = await queries.GetAppointmentAsync(new AppointmentId(message.AppointmentId), cancellationToken);
        if (appointment is null)
        {
            return OutboxResult.Skip(AppointmentErrors.NotFound.Code);
        }

        var supersededAt = message.Lead == ReminderLead.Day ? appointment.StartsAt - SecondReminderBefore : appointment.StartsAt;
        if (appointment.Status != AppointmentStatus.Scheduled || appointment.StartsAt != message.StartsAt || calendar.Now >= supersededAt)
        {
            return OutboxResult.Skip(NotificationErrors.Outdated.Code);
        }

        var email = new AppointmentReminderEmail(
            formatter.Format(appointment.StartsAt),
            formatter.RelativeDay(appointment.StartsAt),
            appointment.DoctorName,
            appointment.Specialization,
            options.Value.AppointmentUrl(appointment.AppointmentId));

        return await mailer.SendAsync(appointment.PatientUserId, email.Subject, email, calendarInvite: null, cancellationToken);
    }
}
