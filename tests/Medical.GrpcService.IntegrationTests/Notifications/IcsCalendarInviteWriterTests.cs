using System.Text;
using Medical.Application.Abstractions.Notifications;
using Medical.Infrastructure.Notifications;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Medical.GrpcService.IntegrationTests.Notifications;

/// <summary>The <c>.ics</c> format (RFC 5545) written by hand: method, identity, UTC times, escaping and folding.</summary>
public sealed class IcsCalendarInviteWriterTests
{
    private static readonly Guid AppointmentId = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");
    private const string Attendee = "patient@clinic.example";
    private static readonly DateTimeOffset StartsAt = new(2026, 12, 7, 11, 0, 0, TimeSpan.FromHours(2));

    private readonly IcsCalendarInviteWriter writer = new(
        new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 10, 30, 15, TimeSpan.Zero)),
        Options.Create(new EmailOptions { FromAddress = "no-reply@clinic.example" }));

    [Fact]
    public void Write_Booking_ProducesRequestWithUidAndUtcTimes()
    {
        var ics = Write(Invite("Appointment with Dr. Ada Doctor"));

        var lines = Lines(ics);
        Assert.Equal("BEGIN:VCALENDAR", lines[0]);
        Assert.Equal("END:VCALENDAR", lines[^1]);
        Assert.Contains("VERSION:2.0", lines);
        Assert.Contains("METHOD:REQUEST", lines);
        Assert.Contains($"UID:{AppointmentId}@medicalapp", lines);
        Assert.Contains("SEQUENCE:0", lines);
        Assert.Contains("DTSTAMP:20261204T103015Z", lines);
        Assert.Contains("DTSTART:20261207T090000Z", lines);
        Assert.Contains("DTEND:20261207T093000Z", lines);
        Assert.Contains("STATUS:CONFIRMED", lines);
        Assert.Contains("SUMMARY:Appointment with Dr. Ada Doctor", lines);
        Assert.Contains("ORGANIZER;CN=\"MedicalApp\":mailto:no-reply@clinic.example", lines);
        Assert.Contains($"ATTENDEE;RSVP=FALSE:mailto:{Attendee}", lines);
        Assert.Contains("CLASS:PRIVATE", lines);
        Assert.EndsWith("\r\n", ics, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', ics.Replace("\r\n", string.Empty, StringComparison.Ordinal));
    }

    [Fact]
    public void Write_Cancellation_ProducesCancelWithSequenceOne()
    {
        var lines = Lines(Write(Invite("Appointment with Dr. Ada Doctor") with { IsCancellation = true }));

        Assert.Contains("METHOD:CANCEL", lines);
        Assert.Contains($"UID:{AppointmentId}@medicalapp", lines);
        Assert.Contains("SEQUENCE:1", lines);
        Assert.Contains("STATUS:CANCELLED", lines);
        Assert.Contains($"ATTENDEE;RSVP=FALSE:mailto:{Attendee}", lines);
        Assert.Contains("CLASS:PRIVATE", lines);
        Assert.DoesNotContain("METHOD:REQUEST", lines);
    }

    [Fact]
    public void Write_TextWithCommasSemicolonsAndNewlines_IsEscaped()
    {
        var lines = Lines(Write(Invite(@"Visit, part 1; room \ 2" + "\r\nsecond line")));

        Assert.Contains(@"SUMMARY:Visit\, part 1\; room \\ 2\nsecond line", lines);
    }

    [Fact]
    public void Write_AttendeeWithLineBreak_CannotInjectProperties()
    {
        var ics = Write(Invite("Appointment") with { Attendee = "patient@clinic.example" + "\r\n" + "X-INJECTED:1" });

        Assert.DoesNotContain(Lines(ics), line => line.StartsWith("X-INJECTED", StringComparison.Ordinal));
    }

    [Fact]
    public void Write_LongSummary_FoldsLinesAt75Octets()
    {
        var summary = "Appointment with Dr. Анна Шевченко-Коваленко (Гастроентерологія) " + new string('x', 120);

        var ics = Write(Invite(summary));

        var physical = ics.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.All(physical, line => Assert.True(Encoding.UTF8.GetByteCount(line) <= 75, $"{Encoding.UTF8.GetByteCount(line)} octets: {line}"));
        var summaryStart = Array.FindIndex(physical, line => line.StartsWith("SUMMARY:", StringComparison.Ordinal));
        Assert.StartsWith(" ", physical[summaryStart + 1], StringComparison.Ordinal);
        Assert.Contains($"SUMMARY:{summary}", Lines(ics));
    }

    private static CalendarInvite Invite(string summary) =>
        new(AppointmentId, StartsAt, StartsAt.AddMinutes(30), summary, "MedicalApp", Attendee, IsCancellation: false);

    private string Write(CalendarInvite invite) => Encoding.UTF8.GetString(writer.Write(invite));

    /// <summary>The logical lines: folded continuations (CRLF + space) joined back.</summary>
    private static List<string> Lines(string ics) =>
        [.. ics.Replace("\r\n ", string.Empty, StringComparison.Ordinal).Split("\r\n", StringSplitOptions.RemoveEmptyEntries)];
}
