using MediatR;
using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Appointments;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>Queues the cancellation e-mails for the patient and the doctor in the same transaction as the cancellation.</summary>
internal sealed class EnqueueNotificationsWhenAppointmentCancelled(IOutbox outbox)
    : INotificationHandler<DomainEventNotification<AppointmentCancelled>>
{
    public Task Handle(DomainEventNotification<AppointmentCancelled> notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        var appointmentId = notification.DomainEvent.AppointmentId.Value;

        outbox.Enqueue(new AppointmentCancelledNotification(appointmentId, NotificationRecipient.Patient));
        outbox.Enqueue(new AppointmentCancelledNotification(appointmentId, NotificationRecipient.Doctor));
        return Task.CompletedTask;
    }
}
