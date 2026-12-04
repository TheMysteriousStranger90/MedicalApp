using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>Tells one recipient that the appointment was cancelled; always sent (the cancellation has happened).</summary>
[OutboxMessageType("notifications.appointment-cancelled")]
public sealed record AppointmentCancelledNotification(Guid AppointmentId, NotificationRecipient Recipient) : IOutboxMessage;
