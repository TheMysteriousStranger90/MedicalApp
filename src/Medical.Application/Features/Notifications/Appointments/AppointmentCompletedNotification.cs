using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>Tells the patient that the visit summary is available (a link only, never its contents).</summary>
[OutboxMessageType("notifications.appointment-completed")]
public sealed record AppointmentCompletedNotification(Guid AppointmentId) : IOutboxMessage;
