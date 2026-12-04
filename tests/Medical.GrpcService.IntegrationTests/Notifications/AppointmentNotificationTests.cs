using System.Text;
using Medical.Application.Abstractions.Notifications;
using Medical.Application.Abstractions.Persistence;
using Medical.Contracts.V1;
using Medical.Domain.Common;
using Medical.Domain.Schedules;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Medical.Infrastructure.Outbox;
using Medical.Infrastructure.Persistence;
using Medical.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CancellationInitiator = Medical.Domain.Appointments.CancellationInitiator;
using DoctorId = Medical.Domain.Doctors.DoctorId;
using Money = Medical.Domain.Common.Money;
using PatientId = Medical.Domain.Patients.PatientId;
using Schedule = Medical.Domain.Schedules.Schedule;

namespace Medical.GrpcService.IntegrationTests.Notifications;

/// <summary>
/// Appointment e-mails end to end: the domain event queues the messages in the same transaction, the shared outbox
/// sends them, the real templates render them. Every patient is new (own address); the doctors' addresses are shared,
/// so their e-mails are picked by the appointment's link. Doctor 9 has no other test booking its future slots, and
/// doctor 10's visits in the past are built per test.
/// </summary>
public sealed class AppointmentNotificationTests(MedicalApiFactory factory)
{
    private const int DoctorNumber = 9;
    private const int CompletingDoctorNumber = 10;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task BookAppointment_ConfirmedPatient_PatientAndDoctorReceiveEmailsWithIcs()
    {
        var doctor = await factory.SignInDoctorAsync(DoctorNumber);
        var patientEmail = TestAccounts.NewPatientEmail();
        var patient = await factory.RegisterConfirmedPatientAsync(patientEmail);
        var symptoms = $"Crushing chest pain {Guid.NewGuid():N}";
        var slot = (await factory.FreeSlotsAsync(patient, doctor.DoctorId))[0];

        var booked = await new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(patient.Token)).BookAppointmentAsync(
            new BookAppointmentRequest { TimeSlotId = slot.TimeSlotId, Symptoms = symptoms }, cancellationToken: CancellationToken);

        var appointmentId = booked.Appointment.AppointmentId;
        await factory.RunOutboxUntilAsync(() => Task.FromResult(
            AppointmentEmails(patientEmail, appointmentId).Count == 1 && AppointmentEmails(DoctorEmail, appointmentId).Count == 1));
        var toPatient = Assert.Single(AppointmentEmails(patientEmail, appointmentId));
        var toDoctor = Assert.Single(AppointmentEmails(DoctorEmail, appointmentId));
        Assert.StartsWith("Appointment confirmed: ", toPatient.Subject, StringComparison.Ordinal);
        Assert.StartsWith("New appointment: ", toDoctor.Subject, StringComparison.Ordinal);
        Assert.Contains("Test Patient", toDoctor.TextBody, StringComparison.Ordinal);
        Assert.All([toPatient, toDoctor], email =>
        {
            var invite = Ics(email);
            Assert.Contains("METHOD:REQUEST", invite, StringComparison.Ordinal);
            Assert.Contains($"UID:{appointmentId}@medicalapp", invite, StringComparison.Ordinal);
            Assert.DoesNotContain(symptoms, Everything(email), StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task CancelAppointment_BeforeConfirmationSent_PatientGetsOnlyCancellation()
    {
        var doctor = await factory.SignInDoctorAsync(DoctorNumber);
        var patientEmail = TestAccounts.NewPatientEmail();
        var patient = await factory.RegisterConfirmedPatientAsync(patientEmail);
        var slot = (await factory.FreeSlotsAsync(patient, doctor.DoctorId))[0];
        var patientsReason = $"My migraine is worse {Guid.NewGuid():N}";

        // Booked and cancelled in one unit of work, so no runner of a parallel test can send the booking e-mails in between.
        var appointmentId = await BookAndCancelAsync(slot.TimeSlotId, patient.PatientId, patientsReason);

        await factory.RunOutboxUntilAsync(async () =>
            AppointmentEmails(patientEmail, appointmentId).Count == 1 && AppointmentEmails(DoctorEmail, appointmentId).Count == 1
            && await BookingMessagesClosedAsync(appointmentId));
        var toPatient = Assert.Single(AppointmentEmails(patientEmail, appointmentId));
        Assert.StartsWith("Appointment cancelled: ", toPatient.Subject, StringComparison.Ordinal);
        Assert.Contains("METHOD:CANCEL", Ics(toPatient), StringComparison.Ordinal);
        var toDoctor = Assert.Single(AppointmentEmails(DoctorEmail, appointmentId));
        Assert.StartsWith("Appointment cancelled: ", toDoctor.Subject, StringComparison.Ordinal);
        Assert.DoesNotContain(patientsReason, Everything(toDoctor), StringComparison.Ordinal);
        Assert.DoesNotContain(patientsReason, Everything(toPatient), StringComparison.Ordinal);
        Assert.All(
            await BookingMessagesAsync(appointmentId),
            message => Assert.Equal((OutboxStatus.Skipped, NotificationErrors.Outdated.Code), (message.Status, message.LastError)));
    }

    [Fact]
    public async Task CompleteAppointment_PatientReceivesSummaryLinkWithoutFindings()
    {
        var doctor = await factory.SignInDoctorAsync(CompletingDoctorNumber);
        var patientEmail = TestAccounts.NewPatientEmail();
        var patient = await factory.RegisterConfirmedPatientAsync(patientEmail);
        var appointmentId = await StorePastAppointmentAsync(doctor, patient);
        var marker = Guid.NewGuid().ToString("N");
        var request = new CompleteAppointmentRequest
        {
            AppointmentId = appointmentId,
            Diagnosis = $"Diagnosis-{marker}",
            Treatment = $"Treatment-{marker}",
            Prescriptions = $"Prescription-{marker}",
            Notes = $"Notes-{marker}"
        };

        var completed = await new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(doctor.Token))
            .CompleteAppointmentAsync(request, cancellationToken: CancellationToken);

        var summaryLink = $"https://localhost:7082/MedicalRecords/Details/{completed.MedicalRecordId}";
        await factory.RunOutboxUntilAsync(() => Task.FromResult(
            RecordingEmailSender.Instance.SentTo(patientEmail).Any(email => email.TextBody.Contains(summaryLink, StringComparison.Ordinal))));
        var email = Assert.Single(RecordingEmailSender.Instance.SentTo(patientEmail), email => email.Subject == "Your visit summary is available");
        Assert.Contains(summaryLink, email.HtmlBody, StringComparison.Ordinal);
        Assert.Empty(email.Attachments);
        Assert.DoesNotContain(marker, Everything(email), StringComparison.Ordinal);
    }

    private static string DoctorEmail => DemoDataSeeder.DoctorEmail(DoctorNumber);

    /// <summary>E-mails to <paramref name="address"/> about one appointment (they link to its page).</summary>
    private static List<EmailMessage> AppointmentEmails(string address, string appointmentId) =>
        [.. RecordingEmailSender.Instance.SentTo(address)
            .Where(email => email.TextBody.Contains($"/Appointments/Details/{appointmentId}", StringComparison.Ordinal))];

    private static string Ics(EmailMessage email)
    {
        var attachment = Assert.Single(email.Attachments);
        Assert.Equal("invite.ics", attachment.FileName);
        Assert.StartsWith("text/calendar; method=", attachment.ContentType, StringComparison.Ordinal);
        return Encoding.UTF8.GetString(attachment.Content);
    }

    /// <summary>Subject, both bodies and every attachment, for "never contains" assertions.</summary>
    private static string Everything(EmailMessage email) =>
        string.Join('\n', [email.Subject, email.HtmlBody, email.TextBody, .. email.Attachments.Select(attachment => Encoding.UTF8.GetString(attachment.Content))]);

    private async Task<string> BookAndCancelAsync(string timeSlotId, string patientId, string reason)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var now = TimeProvider.System.GetUtcNow();
        var schedule = await services.GetRequiredService<IScheduleRepository>()
            .GetBySlotIdAsync(new TimeSlotId(Guid.Parse(timeSlotId)), CancellationToken);
        Assert.NotNull(schedule);

        var appointment = schedule.BookSlot(
            new TimeSlotId(Guid.Parse(timeSlotId)), new PatientId(Guid.Parse(patientId)), Money.Create(140m, "USD").Value, null, now).Value;
        services.GetRequiredService<IAppointmentRepository>().Add(appointment);
        Assert.True(appointment.Cancel(reason, CancellationInitiator.Patient, now).IsSuccess);

        // The slot handler looks the booking up in the database, where it is not yet; free the slot here instead.
        Assert.True(schedule.ReleaseSlotOf(appointment.Id).IsSuccess);
        Assert.True((await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken)).IsSuccess);
        return appointment.Id.ToString();
    }

    private async Task<List<OutboxMessage>> BookingMessagesAsync(string appointmentId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<MedicalDbContext>().OutboxMessages
            .Where(message => message.Type == "notifications.appointment-booked" && message.Payload.Contains(appointmentId))
            .ToListAsync(CancellationToken);
    }

    private async Task<bool> BookingMessagesClosedAsync(string appointmentId)
    {
        var messages = await BookingMessagesAsync(appointmentId);
        return messages.Count == 2 && messages.All(message => message.Status is not (OutboxStatus.Pending or OutboxStatus.Processing));
    }

    /// <summary>
    /// Appointments can only be booked in the future, so a started one is built through the domain model with "now" a
    /// week ago and stored directly (without the booking e-mails).
    /// </summary>
    private async Task<string> StorePastAppointmentAsync(AccessToken doctor, AccessToken patient)
    {
        var day = DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime).AddDays(-7);
        var then = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

        var schedule = Schedule.Create(
            new DoctorId(Guid.Parse(doctor.DoctorId)),
            day.DayOfWeek,
            DailyTimeWindow.Create(new TimeOnly(7, 0), new TimeOnly(7, 30)).Value,
            30,
            ValidityPeriod.Create(day, day).Value,
            notes: null).Value;
        schedule.GenerateSlots(then, day, TimeZoneInfo.Utc);
        var fee = Money.Create(125m, "USD").Value;
        var appointment = schedule.BookSlot(schedule.Slots.Single().Id, new PatientId(Guid.Parse(patient.PatientId)), fee, null, then).Value;

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MedicalDbContext>();
        db.Schedules.Add(schedule);
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(CancellationToken);
        return appointment.Id.ToString();
    }
}
