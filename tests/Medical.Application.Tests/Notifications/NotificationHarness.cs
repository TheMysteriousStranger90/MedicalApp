using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;
using Medical.Application.Features.Notifications.Appointments;
using Medical.Application.Tests.Fakes;
using Medical.Domain.Appointments;
using Medical.Domain.Common;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Medical.Application.Tests.Notifications;

/// <summary>The fakes behind the appointment e-mail handlers, with one scheduled appointment three days ahead.</summary>
internal sealed class NotificationHarness
{
    public const string PatientAddress = "patient@tests.example";
    public const string DoctorAddress = "doctor@tests.example";
    public const string AppBaseUrl = "https://clinic.example";

    public NotificationHarness()
    {
        Appointment = new AppointmentNotificationData(
            Guid.NewGuid(),
            AppointmentStatus.Scheduled,
            TestData.Now.AddDays(3),
            TestData.Now.AddDays(3).AddMinutes(30),
            "Dr. Ada Doctor",
            "Cardiology",
            new UserId(Guid.NewGuid()),
            "Paul Patient",
            new UserId(Guid.NewGuid()),
            CancelledBy: null,
            CancellationReason: null,
            MedicalRecordId: null);
        Queries.Add(Appointment);
        Identity.AddEmail(Appointment.PatientUserId, PatientAddress);
        Identity.AddEmail(Appointment.DoctorUserId, DoctorAddress);
    }

    public AppointmentNotificationData Appointment { get; private set; }

    public FakeTimeProvider Clock { get; } = new(TestData.Now);

    public FakeNotificationQueries Queries { get; } = new();

    public FakeIdentityService Identity { get; } = new();

    public RecordingEmailSender Sender { get; } = new();

    public FakeCalendarInviteWriter Invites { get; } = new();

    public OutboxContext OutboxContext { get; } = new() { MessageId = Guid.NewGuid(), Attempt = 1 };

    public ClinicCalendar Calendar => new(Options.Create(new ClinicOptions { TimeZoneId = "UTC" }), Clock);

    /// <summary>Replaces the appointment (same id) with a changed copy.</summary>
    public AppointmentNotificationData Change(Func<AppointmentNotificationData, AppointmentNotificationData> change)
    {
        Appointment = change(Appointment);
        Queries.Add(Appointment);
        return Appointment;
    }

    public SendAppointmentBookedEmail BookedEmail() => new(Queries, Mailer(), Formatter(), Links());

    public SendAppointmentCancelledEmail CancelledEmail() => new(Queries, Mailer(), Formatter(), Links());

    public SendAppointmentReminder Reminder() => new(Queries, Mailer(), Formatter(), Links(), Calendar);

    public SendAppointmentCompletedEmail CompletedEmail() => new(Queries, Mailer(), Formatter(), Links());

    private AppointmentMailer Mailer() => new(Identity, new FakeEmailRenderer(), Sender, Invites, OutboxContext);

    private ClinicTimeFormatter Formatter() => new(Calendar);

    private static IOptions<NotificationOptions> Links() => Options.Create(new NotificationOptions { AppBaseUrl = AppBaseUrl });
}
