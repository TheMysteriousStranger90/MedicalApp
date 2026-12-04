using System.Globalization;
using System.Text;
using Medical.Application.Abstractions.Notifications;
using Microsoft.Extensions.Options;

namespace Medical.Infrastructure.Notifications;

/// <summary>
/// Writes one appointment as an iCalendar object (RFC 5545) by hand: <c>METHOD:REQUEST</c> with <c>SEQUENCE:0</c> for a
/// booking, <c>METHOD:CANCEL</c> with <c>SEQUENCE:1</c> for its cancellation, the same <c>UID</c> for both, times in UTC
/// (no <c>VTIMEZONE</c>), escaped text, CRLF line breaks and lines folded at 75 octets. The event is
/// <c>CLASS:PRIVATE</c>: calendars are often shared, and the summary names the doctor's specialization.
/// </summary>
internal sealed class IcsCalendarInviteWriter(TimeProvider timeProvider, IOptions<EmailOptions> emailOptions) : ICalendarInviteWriter
{
    private const int MaxLineOctets = 75;
    private const string LineBreak = "\r\n";

    public byte[] Write(CalendarInvite invite)
    {
        ArgumentNullException.ThrowIfNull(invite);

        var builder = new StringBuilder();
        AppendLine(builder, "BEGIN:VCALENDAR");
        AppendLine(builder, "VERSION:2.0");
        AppendLine(builder, "PRODID:-//MedicalApp//Appointments//EN");
        AppendLine(builder, "CALSCALE:GREGORIAN");
        AppendLine(builder, invite.IsCancellation ? "METHOD:CANCEL" : "METHOD:REQUEST");
        AppendLine(builder, "BEGIN:VEVENT");
        AppendLine(builder, $"UID:{invite.AppointmentId:D}@medicalapp");
        AppendLine(builder, invite.IsCancellation ? "SEQUENCE:1" : "SEQUENCE:0");
        AppendLine(builder, $"DTSTAMP:{Utc(timeProvider.GetUtcNow())}");
        AppendLine(builder, $"DTSTART:{Utc(invite.StartsAt)}");
        AppendLine(builder, $"DTEND:{Utc(invite.EndsAt)}");
        AppendLine(builder, $"SUMMARY:{EscapeText(invite.Summary)}");
        AppendLine(builder, "CLASS:PRIVATE");
        if (UriSafe(emailOptions.Value.FromAddress) is { Length: > 0 } fromAddress)
        {
            AppendLine(builder, $"ORGANIZER;CN=\"{QuoteSafe(invite.Organizer)}\":mailto:{fromAddress}");
        }

        AppendLine(builder, $"ATTENDEE;RSVP=FALSE:mailto:{UriSafe(invite.Attendee)}");

        AppendLine(builder, invite.IsCancellation ? "STATUS:CANCELLED" : "STATUS:CONFIRMED");
        AppendLine(builder, "TRANSP:OPAQUE");
        AppendLine(builder, "END:VEVENT");
        AppendLine(builder, "END:VCALENDAR");

        return Encoding.UTF8.GetBytes(builder.ToString());
    }

    private static string Utc(DateTimeOffset instant) =>
        instant.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    /// <summary>TEXT values (RFC 5545 3.3.11): backslash, semicolon and comma escaped, line breaks as <c>\n</c>.</summary>
    private static string EscapeText(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace(";", "\\;", StringComparison.Ordinal)
            .Replace(",", "\\,", StringComparison.Ordinal)
            .Replace("\r\n", "\\n", StringComparison.Ordinal)
            .Replace("\r", "\\n", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);

    /// <summary>A quoted parameter value cannot contain double quotes or control characters (RFC 5545 3.1).</summary>
    private static string QuoteSafe(string value) =>
        string.Concat(value.Where(character => character != '"' && !char.IsControl(character)));

    /// <summary>A CAL-ADDRESS (a <c>mailto:</c> URI) cannot carry whitespace or control characters, nor end the line.</summary>
    private static string UriSafe(string value) =>
        string.Concat(value.Where(character => !char.IsWhiteSpace(character) && !char.IsControl(character)));

    /// <summary>
    /// Appends a content line folded so that no physical line exceeds 75 octets of UTF-8 (CRLF excluded); continuation
    /// lines start with a space. A character (or surrogate pair) is never split across lines.
    /// </summary>
    private static void AppendLine(StringBuilder builder, string line)
    {
        var octets = 0;
        for (var index = 0; index < line.Length; index++)
        {
            var length = char.IsHighSurrogate(line[index]) && index + 1 < line.Length ? 2 : 1;
            var size = Encoding.UTF8.GetByteCount(line.AsSpan(index, length));
            if (octets + size > MaxLineOctets)
            {
                builder.Append(LineBreak).Append(' ');
                octets = 1;
            }

            builder.Append(line, index, length);
            octets += size;
            index += length - 1;
        }

        builder.Append(LineBreak);
    }
}
