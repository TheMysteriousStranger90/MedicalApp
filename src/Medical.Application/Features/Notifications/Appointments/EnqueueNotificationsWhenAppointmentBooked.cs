using MediatR;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;
using Medical.Domain.Appointments;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// Queues the booking e-mails for the patient and the doctor and the patient's reminders 24 h and 2 h before the start,
/// in the same transaction as the booking. A reminder whose time has already passed is not queued.
/// </summary>
internal sealed class EnqueueNotificationsWhenAppointmentBooked(IOutbox outbox, ClinicCalendar calendar)
    : INotificationHandler<DomainEventNotification<AppointmentBooked>>
{
    private static readonly (ReminderLead Lead, TimeSpan Before)[] Reminders =
        [(ReminderLead.Day, TimeSpan.FromHours(24)), (ReminderLead.TwoHours, TimeSpan.FromHours(2))];

    public Task Handle(DomainEventNotification<AppointmentBooked> notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        var booked = notification.DomainEvent;
        var appointmentId = booked.AppointmentId.Value;

        outbox.Enqueue(new AppointmentBookedNotification(appointmentId, NotificationRecipient.Patient));
        outbox.Enqueue(new AppointmentBookedNotification(appointmentId, NotificationRecipient.Doctor));

        var now = calendar.Now;
        foreach (var (lead, before) in Reminders)
        {
            var dueAt = booked.StartsAt - before;
            if (dueAt >= now)
            {
                outbox.Enqueue(new AppointmentReminder(appointmentId, booked.StartsAt, lead), dueAt);
            }
        }

        return Task.CompletedTask;
    }
}
