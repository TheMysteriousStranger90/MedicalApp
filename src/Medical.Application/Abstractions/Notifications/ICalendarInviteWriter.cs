namespace Medical.Application.Abstractions.Notifications;

/// <summary>Writes calendar invites in iCalendar format (RFC 5545).</summary>
public interface ICalendarInviteWriter
{
    /// <summary>The UTF-8 bytes of an <c>.ics</c> file with one event.</summary>
    byte[] Write(CalendarInvite invite);
}
