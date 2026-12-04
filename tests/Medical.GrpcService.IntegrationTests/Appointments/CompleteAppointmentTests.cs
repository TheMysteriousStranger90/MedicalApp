using Grpc.Core;
using Medical.Contracts.V1;
using Medical.Domain.Common;
using Money = Medical.Domain.Common.Money;
using Medical.Domain.Patients;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Medical.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using DoctorId = Medical.Domain.Doctors.DoctorId;
using Schedule = Medical.Domain.Schedules.Schedule;

namespace Medical.GrpcService.IntegrationTests.Appointments;

public sealed class CompleteAppointmentTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task CompleteAppointment_StartedAppointment_CreatesOneRecordVisibleToThePatient()
    {
        var doctor = await factory.SignInDoctorAsync(9);
        var patient = await factory.RegisterPatientAsync();
        var appointmentId = await BookPastAppointmentAsync(doctor, patient);
        var doctorClient = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(doctor.Token));
        var ct = TestContext.Current.CancellationToken;

        var completed = await doctorClient.CompleteAppointmentAsync(
            new CompleteAppointmentRequest { AppointmentId = appointmentId, Diagnosis = "Migraine", Treatment = "Rest" },
            cancellationToken: ct);

        Assert.Equal(AppointmentStatus.Completed, completed.Appointment.Status);
        var records = await new MedicalRecordService.MedicalRecordServiceClient(factory.CreateInvoker(patient.Token))
            .ListMedicalRecordsAsync(new ListMedicalRecordsRequest { PatientId = patient.PatientId }, cancellationToken: ct);
        var record = Assert.Single(records.MedicalRecords);
        Assert.Equal(completed.MedicalRecordId, record.MedicalRecordId);
        Assert.Equal(appointmentId, record.AppointmentId);
        Assert.Equal("Migraine", record.Diagnosis);
    }

    [Fact]
    public async Task CompleteAppointment_Twice_ReturnsFailedPrecondition()
    {
        var doctor = await factory.SignInDoctorAsync(10);
        var patient = await factory.RegisterPatientAsync();
        var appointmentId = await BookPastAppointmentAsync(doctor, patient);
        var client = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(doctor.Token));
        var request = new CompleteAppointmentRequest { AppointmentId = appointmentId, Diagnosis = "Flu", Treatment = "Fluids" };
        await client.CompleteAppointmentAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        await RpcAssert.FailsWithAsync(
            () => client.CompleteAppointmentAsync(request, cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.FailedPrecondition,
            "appointments.not-scheduled");
    }

    [Fact]
    public async Task CompleteAppointment_ByAnotherDoctor_ReturnsNotFound()
    {
        var doctor = await factory.SignInDoctorAsync(1);
        var otherDoctor = await factory.SignInDoctorAsync(2);
        var patient = await factory.RegisterPatientAsync();
        var appointmentId = await BookPastAppointmentAsync(doctor, patient);
        var client = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(otherDoctor.Token));

        await RpcAssert.FailsWithAsync(
            () => client.CompleteAppointmentAsync(
                new CompleteAppointmentRequest { AppointmentId = appointmentId, Diagnosis = "Flu", Treatment = "Fluids" },
                cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.NotFound,
            "appointments.not-found");
    }

    /// <summary>
    /// Appointments can only be booked in the future, so a started one is built through the domain model,
    /// with "now" one week ago, and stored directly.
    /// </summary>
    private async Task<string> BookPastAppointmentAsync(AccessToken doctor, AccessToken patient)
    {
        var day = DateOnly.FromDateTime(TimeProvider.System.GetUtcNow().UtcDateTime).AddDays(-7);
        var then = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var doctorId = new DoctorId(Guid.Parse(doctor.DoctorId));

        var schedule = Schedule.Create(
            doctorId,
            day.DayOfWeek,
            DailyTimeWindow.Create(new TimeOnly(6, 0), new TimeOnly(6, 30)).Value,
            30,
            ValidityPeriod.Create(day, day).Value,
            notes: null).Value;
        schedule.GenerateSlots(then, day, TimeZoneInfo.Utc);
        var fee = Money.Create(100m, "USD").Value;
        var appointment = schedule.BookSlot(schedule.Slots.Single().Id, new PatientId(Guid.Parse(patient.PatientId)), fee, null, then).Value;

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MedicalDbContext>();
        db.Schedules.Add(schedule);
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return appointment.Id.ToString();
    }
}
