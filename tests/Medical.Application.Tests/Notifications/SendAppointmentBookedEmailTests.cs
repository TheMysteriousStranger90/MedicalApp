using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Notifications;
using Medical.Application.Features.Notifications.Appointments;
using Medical.Domain.Appointments;

namespace Medical.Application.Tests.Notifications;

public sealed class SendAppointmentBookedEmailTests
{
    private readonly NotificationHarness harness = new();

    [Fact]
    public async Task BookedEmail_ConfirmedPatient_SendsConfirmationWithRequestInvite()
    {
        var result = await SendAsync(NotificationRecipient.Patient);

        Assert.Equal(OutboxResult.Processed, result);
        var email = Assert.Single(harness.Sender.Sent);
        Assert.Equal(NotificationHarness.PatientAddress, email.To);
        Assert.Equal("Appointment confirmed: Thursday, January 10, 2030 at 8:00 AM", email.Subject);
        Assert.Equal(harness.OutboxContext.MessageId, email.MessageId);
        Assert.Contains("Dr. Ada Doctor", email.TextBody, StringComparison.Ordinal);
        Assert.Contains($"{NotificationHarness.AppBaseUrl}/Appointments/Details/{harness.Appointment.AppointmentId}", email.TextBody, StringComparison.Ordinal);
        var attachment = Assert.Single(email.Attachments);
        Assert.Equal("invite.ics", attachment.FileName);
        Assert.Equal("text/calendar; method=REQUEST; charset=utf-8", attachment.ContentType);
        var invite = Assert.Single(harness.Invites.Written);
        Assert.False(invite.IsCancellation);
        Assert.Equal((harness.Appointment.AppointmentId, harness.Appointment.StartsAt, harness.Appointment.EndsAt), (invite.AppointmentId, invite.StartsAt, invite.EndsAt));
        Assert.Equal(NotificationHarness.PatientAddress, invite.Attendee);
    }

    [Fact]
    public async Task BookedEmail_ToDoctor_AnnouncesNewAppointmentWithPatientName()
    {
        var result = await SendAsync(NotificationRecipient.Doctor);

        Assert.Equal(OutboxResult.Processed, result);
        var email = Assert.Single(harness.Sender.Sent);
        Assert.Equal(NotificationHarness.DoctorAddress, email.To);
        Assert.Equal("New appointment: Thursday, January 10, 2030 at 8:00 AM", email.Subject);
        Assert.Contains("Paul Patient", email.TextBody, StringComparison.Ordinal);
        Assert.Equal("text/calendar; method=REQUEST; charset=utf-8", Assert.Single(email.Attachments).ContentType);
        Assert.Equal(NotificationHarness.DoctorAddress, Assert.Single(harness.Invites.Written).Attendee);
    }

    [Fact]
    public async Task BookedEmail_AppointmentAlreadyCancelled_IsSkippedAsOutdated()
    {
        harness.Change(appointment => appointment with { Status = AppointmentStatus.Cancelled, CancelledBy = CancellationInitiator.Patient });

        var result = await SendAsync(NotificationRecipient.Patient);

        Assert.Equal(OutboxResult.Skip(NotificationErrors.Outdated.Code), result);
        Assert.Empty(harness.Sender.Sent);
    }

    [Fact]
    public async Task BookedEmail_RecipientEmailNotConfirmed_IsSkipped()
    {
        harness.Identity.AddEmail(harness.Appointment.PatientUserId, NotificationHarness.PatientAddress, isConfirmed: false);

        var result = await SendAsync(NotificationRecipient.Patient);

        Assert.Equal(OutboxResult.Skip("notifications.email-not-confirmed"), result);
        Assert.Empty(harness.Sender.Sent);
    }

    [Fact]
    public async Task BookedEmail_PatientNotConfirmed_DoctorIsStillEmailed()
    {
        harness.Identity.AddEmail(harness.Appointment.PatientUserId, NotificationHarness.PatientAddress, isConfirmed: false);

        var result = await SendAsync(NotificationRecipient.Doctor);

        Assert.Equal(OutboxResult.Processed, result);
        Assert.Equal(NotificationHarness.DoctorAddress, Assert.Single(harness.Sender.Sent).To);
    }

    [Fact]
    public async Task BookedEmail_RecipientAccountGone_IsSkipped()
    {
        harness.Change(appointment => appointment with { DoctorUserId = new Domain.Common.UserId(Guid.NewGuid()) });

        var result = await SendAsync(NotificationRecipient.Doctor);

        Assert.Equal(OutboxResult.Skip("notifications.recipient-not-found"), result);
        Assert.Empty(harness.Sender.Sent);
    }

    [Fact]
    public async Task BookedEmail_AppointmentNotFound_IsSkipped()
    {
        var result = await harness.BookedEmail().HandleAsync(
            new AppointmentBookedNotification(Guid.NewGuid(), NotificationRecipient.Patient), CancellationToken.None);

        Assert.Equal(OutboxResult.Skip(AppointmentErrors.NotFound.Code), result);
    }

    [Fact]
    public async Task BookedEmail_SmtpUnavailable_AsksRetry()
    {
        harness.Sender.Failure = NotificationErrors.SmtpUnavailable;

        var result = await SendAsync(NotificationRecipient.Patient);

        Assert.Equal(OutboxResult.Retry(NotificationErrors.SmtpUnavailable.Code), result);
    }

    private Task<OutboxResult> SendAsync(NotificationRecipient recipient) =>
        harness.BookedEmail().HandleAsync(new AppointmentBookedNotification(harness.Appointment.AppointmentId, recipient), CancellationToken.None);
}
