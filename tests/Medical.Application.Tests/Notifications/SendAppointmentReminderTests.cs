using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Notifications;
using Medical.Application.Features.Notifications.Appointments;
using Medical.Domain.Appointments;

namespace Medical.Application.Tests.Notifications;

/// <summary>A reminder is sent only while it still fits the appointment: scheduled, same time, not superseded or late.</summary>
public sealed class SendAppointmentReminderTests
{
    private readonly NotificationHarness harness = new();

    private DateTimeOffset StartsAt => harness.Appointment.StartsAt;

    [Fact]
    public async Task DayReminder_DayBefore_RemindsPatientOfTomorrow()
    {
        harness.Clock.SetUtcNow(StartsAt.AddHours(-24));

        var result = await SendAsync(ReminderLead.Day);

        Assert.Equal(OutboxResult.Processed, result);
        var email = Assert.Single(harness.Sender.Sent);
        Assert.Equal(NotificationHarness.PatientAddress, email.To);
        Assert.Equal("Reminder: appointment tomorrow at 8:00 AM", email.Subject);
        Assert.Contains("Dr. Ada Doctor", email.TextBody, StringComparison.Ordinal);
        Assert.Empty(email.Attachments);
    }

    [Fact]
    public async Task TwoHourReminder_SameDay_RemindsPatientOfToday()
    {
        harness.Clock.SetUtcNow(StartsAt.AddHours(-2));

        await SendAsync(ReminderLead.TwoHours);

        Assert.Equal("Reminder: appointment today at 8:00 AM", Assert.Single(harness.Sender.Sent).Subject);
    }

    [Fact]
    public async Task DayReminder_DelayedToTheDayOfTheAppointment_SaysToday()
    {
        harness.Clock.SetUtcNow(StartsAt.AddHours(-3));

        await SendAsync(ReminderLead.Day);

        Assert.Equal("Reminder: appointment today at 8:00 AM", Assert.Single(harness.Sender.Sent).Subject);
    }

    [Fact]
    public async Task Reminder_AppointmentCancelled_IsSkippedAsOutdated()
    {
        harness.Change(appointment => appointment with { Status = AppointmentStatus.Cancelled, CancelledBy = CancellationInitiator.Patient });
        harness.Clock.SetUtcNow(StartsAt.AddHours(-24));

        var result = await SendAsync(ReminderLead.Day);

        Assert.Equal(OutboxResult.Skip(NotificationErrors.Outdated.Code), result);
        Assert.Empty(harness.Sender.Sent);
    }

    [Fact]
    public async Task Reminder_StartsAtChanged_IsSkippedAsOutdated()
    {
        var bookedFor = StartsAt;
        harness.Change(appointment => appointment with { StartsAt = bookedFor.AddDays(1), EndsAt = appointment.EndsAt.AddDays(1) });
        harness.Clock.SetUtcNow(bookedFor.AddHours(-2));

        var result = await harness.Reminder().HandleAsync(
            new AppointmentReminder(harness.Appointment.AppointmentId, bookedFor, ReminderLead.TwoHours), CancellationToken.None);

        Assert.Equal(OutboxResult.Skip(NotificationErrors.Outdated.Code), result);
        Assert.Empty(harness.Sender.Sent);
    }

    [Fact]
    public async Task DayReminder_InsideTwoHourWindow_IsSkippedAsOutdated()
    {
        harness.Clock.SetUtcNow(StartsAt.AddHours(-2));

        var result = await SendAsync(ReminderLead.Day);

        Assert.Equal(OutboxResult.Skip(NotificationErrors.Outdated.Code), result);
        Assert.Empty(harness.Sender.Sent);
    }

    [Fact]
    public async Task TwoHourReminder_AfterStart_IsSkippedAsOutdated()
    {
        harness.Clock.SetUtcNow(StartsAt);

        var result = await SendAsync(ReminderLead.TwoHours);

        Assert.Equal(OutboxResult.Skip(NotificationErrors.Outdated.Code), result);
        Assert.Empty(harness.Sender.Sent);
    }

    [Fact]
    public async Task Reminder_PatientNotConfirmed_IsSkipped()
    {
        harness.Identity.AddEmail(harness.Appointment.PatientUserId, NotificationHarness.PatientAddress, isConfirmed: false);
        harness.Clock.SetUtcNow(StartsAt.AddHours(-24));

        var result = await SendAsync(ReminderLead.Day);

        Assert.Equal(OutboxResult.Skip(NotificationErrors.EmailNotConfirmed.Code), result);
    }

    private Task<OutboxResult> SendAsync(ReminderLead lead) =>
        harness.Reminder().HandleAsync(new AppointmentReminder(harness.Appointment.AppointmentId, StartsAt, lead), CancellationToken.None);
}
