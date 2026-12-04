using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// Reminds the patient of an appointment. <paramref name="StartsAt"/> is the start time at booking, so a reminder for an
/// appointment whose time has changed since is recognised as outdated.
/// </summary>
[OutboxMessageType("notifications.appointment-reminder")]
public sealed record AppointmentReminder(Guid AppointmentId, DateTimeOffset StartsAt, ReminderLead Lead) : IOutboxMessage;
