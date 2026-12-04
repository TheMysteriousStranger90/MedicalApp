using MediatR;
using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Appointments;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>Queues the patient's "visit summary available" e-mail in the same transaction as the completion.</summary>
internal sealed class EnqueueNotificationsWhenAppointmentCompleted(IOutbox outbox)
    : INotificationHandler<DomainEventNotification<AppointmentCompleted>>
{
    public Task Handle(DomainEventNotification<AppointmentCompleted> notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        outbox.Enqueue(new AppointmentCompletedNotification(notification.DomainEvent.AppointmentId.Value));
        return Task.CompletedTask;
    }
}
