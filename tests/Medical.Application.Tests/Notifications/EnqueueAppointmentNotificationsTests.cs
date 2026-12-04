using Medical.Application.Abstractions.Messaging;
using Medical.Application.Features.Notifications.Appointments;
using Medical.Application.Tests.Fakes;
using Medical.Domain.Appointments;
using Medical.Domain.Doctors;
using Medical.Domain.MedicalRecords;
using Medical.Domain.Patients;

namespace Medical.Application.Tests.Notifications;

/// <summary>The domain-event handlers only queue messages: one per recipient, reminders at the right time.</summary>
public sealed class EnqueueAppointmentNotificationsTests
{
    private static readonly AppointmentId Id = AppointmentId.New();

    [Fact]
    public async Task Booked_MoreThan24HoursAhead_EnqueuesTwoConfirmationsAndTwoReminders()
    {
        var outbox = new FakeOutbox();
        var startsAt = TestData.Now.AddDays(3);

        await BookedAsync(outbox, startsAt);

        Assert.Collection(
            outbox.OfType<AppointmentBookedNotification>(),
            message => Assert.Equal(new AppointmentBookedNotification(Id.Value, NotificationRecipient.Patient), message),
            message => Assert.Equal(new AppointmentBookedNotification(Id.Value, NotificationRecipient.Doctor), message));
        Assert.All(outbox.Enqueued.Where(entry => entry.Message is AppointmentBookedNotification), entry => Assert.Null(entry.NotBefore));
        Assert.Collection(
            outbox.Enqueued.Where(entry => entry.Message is AppointmentReminder),
            entry =>
            {
                Assert.Equal(new AppointmentReminder(Id.Value, startsAt, ReminderLead.Day), entry.Message);
                Assert.Equal(startsAt.AddHours(-24), entry.NotBefore);
            },
            entry =>
            {
                Assert.Equal(new AppointmentReminder(Id.Value, startsAt, ReminderLead.TwoHours), entry.Message);
                Assert.Equal(startsAt.AddHours(-2), entry.NotBefore);
            });
    }

    [Fact]
    public async Task Booked_TenHoursAhead_EnqueuesOnlyTwoHourReminder()
    {
        var outbox = new FakeOutbox();
        var startsAt = TestData.Now.AddHours(10);

        await BookedAsync(outbox, startsAt);

        var reminder = Assert.Single(outbox.Enqueued, entry => entry.Message is AppointmentReminder);
        Assert.Equal(new AppointmentReminder(Id.Value, startsAt, ReminderLead.TwoHours), reminder.Message);
        Assert.Equal(startsAt.AddHours(-2), reminder.NotBefore);
        Assert.Equal(2, outbox.OfType<AppointmentBookedNotification>().Count());
    }

    [Fact]
    public async Task Booked_OneHourAhead_EnqueuesNoReminders()
    {
        var outbox = new FakeOutbox();

        await BookedAsync(outbox, TestData.Now.AddHours(1));

        Assert.Empty(outbox.OfType<AppointmentReminder>());
        Assert.Equal(2, outbox.OfType<AppointmentBookedNotification>().Count());
    }

    [Theory]
    [InlineData(CancellationInitiator.Patient)]
    [InlineData(CancellationInitiator.Clinic)]
    public async Task Cancelled_EnqueuesOneMessagePerRecipient(CancellationInitiator cancelledBy)
    {
        var outbox = new FakeOutbox();
        var handler = new EnqueueNotificationsWhenAppointmentCancelled(outbox);

        await handler.Handle(
            new DomainEventNotification<AppointmentCancelled>(new AppointmentCancelled(Id, DoctorId.New(), PatientId.New(), cancelledBy, TestData.Now)),
            CancellationToken.None);

        Assert.Collection(
            outbox.Enqueued.Select(entry => entry.Message),
            message => Assert.Equal(new AppointmentCancelledNotification(Id.Value, NotificationRecipient.Patient), message),
            message => Assert.Equal(new AppointmentCancelledNotification(Id.Value, NotificationRecipient.Doctor), message));
        Assert.All(outbox.Enqueued, entry => Assert.Null(entry.NotBefore));
    }

    [Fact]
    public async Task Completed_EnqueuesPatientMessageOnly()
    {
        var outbox = new FakeOutbox();
        var handler = new EnqueueNotificationsWhenAppointmentCompleted(outbox);

        await handler.Handle(
            new DomainEventNotification<AppointmentCompleted>(
                new AppointmentCompleted(Id, DoctorId.New(), PatientId.New(), new MedicalRecordId(Guid.NewGuid()), TestData.Now)),
            CancellationToken.None);

        var entry = Assert.Single(outbox.Enqueued);
        Assert.Equal(new AppointmentCompletedNotification(Id.Value), entry.Message);
        Assert.Null(entry.NotBefore);
    }

    private static Task BookedAsync(FakeOutbox outbox, DateTimeOffset startsAt)
    {
        var handler = new EnqueueNotificationsWhenAppointmentBooked(outbox, TestData.Calendar());
        return handler.Handle(
            new DomainEventNotification<AppointmentBooked>(new AppointmentBooked(Id, DoctorId.New(), PatientId.New(), startsAt, TestData.Now)),
            CancellationToken.None);
    }
}
