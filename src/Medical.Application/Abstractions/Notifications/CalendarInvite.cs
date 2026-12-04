namespace Medical.Application.Abstractions.Notifications;

/// <summary>An appointment as a calendar event (an <c>.ics</c> attachment).</summary>
/// <param name="AppointmentId">Identifies the event across the request and its cancellation.</param>
/// <param name="Summary">The event title; no medical data.</param>
/// <param name="Organizer">The display name of the organizer.</param>
/// <param name="Attendee">The recipient's e-mail address: the one calendar the invite is for.</param>
/// <param name="IsCancellation">True to cancel an event sent earlier instead of requesting it.</param>
public sealed record CalendarInvite(
    Guid AppointmentId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Summary,
    string Organizer,
    string Attendee,
    bool IsCancellation);
