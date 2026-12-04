using Medical.Application.Abstractions.Messaging;
using Medical.Application.Features.Notifications.Appointments;
using Medical.Domain.Appointments;

namespace Medical.Application.Tests.Notifications;

/// <summary>
/// Who sees the cancellation reason: only the patient, and only when the clinic wrote it. What a patient writes there is
/// often about their health and never goes into an e-mail.
/// </summary>
public sealed class SendAppointmentCancelledEmailTests
{
    private const string ClinicReason = "The doctor is ill today";
    private const string PatientReason = "Chest pain got worse, going to hospital";

    private readonly NotificationHarness harness = new();

    [Fact]
    public async Task ClinicCancels_PatientEmail_ContainsReason()
    {
        CancelledBy(CancellationInitiator.Clinic, ClinicReason);

        var result = await SendAsync(NotificationRecipient.Patient);

        Assert.Equal(OutboxResult.Processed, result);
        var email = Assert.Single(harness.Sender.Sent);
        Assert.Equal(NotificationHarness.PatientAddress, email.To);
        Assert.Equal("Appointment cancelled: Thursday, January 10, 2030 at 8:00 AM", email.Subject);
        Assert.Contains(ClinicReason, email.TextBody, StringComparison.Ordinal);
        Assert.Contains(ClinicReason, email.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClinicCancels_DoctorEmail_DoesNotContainReason()
    {
        CancelledBy(CancellationInitiator.Clinic, ClinicReason);

        await SendAsync(NotificationRecipient.Doctor);

        var email = Assert.Single(harness.Sender.Sent);
        Assert.Equal(NotificationHarness.DoctorAddress, email.To);
        Assert.DoesNotContain(ClinicReason, email.TextBody, StringComparison.Ordinal);
        Assert.DoesNotContain(ClinicReason, email.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PatientCancels_DoctorEmail_DoesNotContainReasonOrSymptoms()
    {
        CancelledBy(CancellationInitiator.Patient, PatientReason);

        await SendAsync(NotificationRecipient.Doctor);

        var email = Assert.Single(harness.Sender.Sent);
        Assert.Equal(NotificationHarness.DoctorAddress, email.To);
        Assert.Contains("Paul Patient", email.TextBody, StringComparison.Ordinal);
        Assert.DoesNotContain(PatientReason, email.TextBody, StringComparison.Ordinal);
        Assert.DoesNotContain(PatientReason, email.HtmlBody, StringComparison.Ordinal);
        Assert.DoesNotContain(PatientReason, Assert.Single(harness.Invites.Written).Summary, StringComparison.Ordinal);

        // Symptoms and notes cannot reach any e-mail: the data the handlers read does not carry them.
        var properties = typeof(AppointmentNotificationData).GetProperties().Select(property => property.Name).ToList();
        Assert.DoesNotContain(nameof(Appointment.Symptoms), properties);
        Assert.DoesNotContain(nameof(Appointment.Notes), properties);
    }

    [Fact]
    public async Task PatientCancels_PatientEmail_DoesNotRepeatReason()
    {
        CancelledBy(CancellationInitiator.Patient, PatientReason);

        await SendAsync(NotificationRecipient.Patient);

        var email = Assert.Single(harness.Sender.Sent);
        Assert.DoesNotContain(PatientReason, email.TextBody, StringComparison.Ordinal);
        Assert.DoesNotContain(PatientReason, email.HtmlBody, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(NotificationRecipient.Patient)]
    [InlineData(NotificationRecipient.Doctor)]
    public async Task CancelledEmails_AttachIcsWithCancelMethod(NotificationRecipient recipient)
    {
        CancelledBy(CancellationInitiator.Patient, reason: null);

        await SendAsync(recipient);

        var attachment = Assert.Single(Assert.Single(harness.Sender.Sent).Attachments);
        Assert.Equal("invite.ics", attachment.FileName);
        Assert.Equal("text/calendar; method=CANCEL; charset=utf-8", attachment.ContentType);
        var invite = Assert.Single(harness.Invites.Written);
        Assert.True(invite.IsCancellation);
        Assert.Equal(harness.Appointment.AppointmentId, invite.AppointmentId);
        Assert.Equal(recipient == NotificationRecipient.Patient ? NotificationHarness.PatientAddress : NotificationHarness.DoctorAddress, invite.Attendee);
    }

    [Fact]
    public async Task CancelledByUnknown_PatientEmail_DoesNotContainReason()
    {
        // Rows cancelled before the initiator was recorded: the reason may be the patient's own words.
        CancelledBy(initiator: null, PatientReason);

        await SendAsync(NotificationRecipient.Patient);

        var email = Assert.Single(harness.Sender.Sent);
        Assert.DoesNotContain(PatientReason, email.TextBody, StringComparison.Ordinal);
        Assert.DoesNotContain(PatientReason, email.HtmlBody, StringComparison.Ordinal);
    }

    private void CancelledBy(CancellationInitiator? initiator, string? reason) =>
        harness.Change(appointment => appointment with
        {
            Status = AppointmentStatus.Cancelled,
            CancelledBy = initiator,
            CancellationReason = reason
        });

    private Task<OutboxResult> SendAsync(NotificationRecipient recipient) =>
        harness.CancelledEmail().HandleAsync(new AppointmentCancelledNotification(harness.Appointment.AppointmentId, recipient), CancellationToken.None);
}
