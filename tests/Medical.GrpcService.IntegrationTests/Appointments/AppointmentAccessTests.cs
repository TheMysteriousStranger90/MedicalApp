using Grpc.Core;
using Medical.Contracts.V1;
using Medical.GrpcService.IntegrationTests.Infrastructure;

namespace Medical.GrpcService.IntegrationTests.Appointments;

public sealed class AppointmentAccessTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task GetAppointment_OfAnotherPatient_ReturnsNotFound()
    {
        var doctor = await factory.SignInDoctorAsync(6);
        var owner = await factory.RegisterPatientAsync();
        var stranger = await factory.RegisterPatientAsync();
        var slot = (await factory.FreeSlotsAsync(owner, doctor.DoctorId))[0];
        var booked = await new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(owner.Token))
            .BookAppointmentAsync(new BookAppointmentRequest { TimeSlotId = slot.TimeSlotId }, cancellationToken: TestContext.Current.CancellationToken);

        var strangerClient = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(stranger.Token));

        await RpcAssert.FailsWithAsync(
            () => strangerClient.GetAppointmentAsync(
                new GetAppointmentRequest { AppointmentId = booked.Appointment.AppointmentId },
                cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.NotFound,
            "appointments.not-found");
    }

    [Fact]
    public async Task CancelAppointment_BeforeStart_FreesTheSlotForOtherPatients()
    {
        var doctor = await factory.SignInDoctorAsync(7);
        var patient = await factory.RegisterPatientAsync();
        var slot = (await factory.FreeSlotsAsync(patient, doctor.DoctorId))[0];
        var client = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(patient.Token));
        var ct = TestContext.Current.CancellationToken;
        var booked = await client.BookAppointmentAsync(new BookAppointmentRequest { TimeSlotId = slot.TimeSlotId }, cancellationToken: ct);

        var cancelled = await client.CancelAppointmentAsync(
            new CancelAppointmentRequest { AppointmentId = booked.Appointment.AppointmentId, Reason = "Feeling better" },
            cancellationToken: ct);

        Assert.Equal(AppointmentStatus.Cancelled, cancelled.Appointment.Status);
        Assert.Contains(await factory.FreeSlotsAsync(patient, doctor.DoctorId), free => free.TimeSlotId == slot.TimeSlotId);
    }

    [Fact]
    public async Task ListAppointments_AsPatient_ReturnsOnlyOwnAppointments()
    {
        var doctor = await factory.SignInDoctorAsync(8);
        var patient = await factory.RegisterPatientAsync();
        var slot = (await factory.FreeSlotsAsync(patient, doctor.DoctorId))[0];
        var client = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(patient.Token));
        var ct = TestContext.Current.CancellationToken;
        await client.BookAppointmentAsync(new BookAppointmentRequest { TimeSlotId = slot.TimeSlotId }, cancellationToken: ct);

        var response = await client.ListAppointmentsAsync(new ListAppointmentsRequest(), cancellationToken: ct);

        var appointment = Assert.Single(response.Appointments);
        Assert.Equal(patient.PatientId, appointment.PatientId);
    }
}
