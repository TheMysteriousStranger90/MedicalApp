using Medical.Application.Abstractions.Messaging;
using Medical.Application.Features.Notifications.Appointments;
using Medical.Domain.Appointments;

namespace Medical.Application.Tests.Notifications;

public sealed class SendAppointmentCompletedEmailTests
{
    private readonly NotificationHarness harness = new();

    [Fact]
    public async Task CompletedEmail_ToPatient_LinksToTheVisitSummary()
    {
        var recordId = Guid.NewGuid();
        harness.Change(appointment => appointment with { Status = AppointmentStatus.Completed, MedicalRecordId = recordId });

        var result = await harness.CompletedEmail().HandleAsync(
            new AppointmentCompletedNotification(harness.Appointment.AppointmentId), CancellationToken.None);

        Assert.Equal(OutboxResult.Processed, result);
        var email = Assert.Single(harness.Sender.Sent);
        Assert.Equal(NotificationHarness.PatientAddress, email.To);
        Assert.Equal("Your visit summary is available", email.Subject);
        Assert.Contains($"{NotificationHarness.AppBaseUrl}/MedicalRecords/Details/{recordId}", email.TextBody, StringComparison.Ordinal);
        Assert.Empty(email.Attachments);
    }
}
