using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>Tells one recipient that the appointment was booked; sent only while it is still scheduled.</summary>
[OutboxMessageType("notifications.appointment-booked")]
public sealed record AppointmentBookedNotification(Guid AppointmentId, NotificationRecipient Recipient) : IOutboxMessage;
