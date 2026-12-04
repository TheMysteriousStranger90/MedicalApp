using Grpc.Core;
using Medical.Contracts.V1;
using Medical.GrpcService.IntegrationTests.Infrastructure;

namespace Medical.GrpcService.IntegrationTests.Appointments;

public sealed class BookAppointmentTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task BookAppointment_FreeSlot_ReturnsScheduledAppointmentWithDoctorFee()
    {
        var doctor = await factory.SignInDoctorAsync(2);
        var patient = await factory.RegisterPatientAsync();
        var slot = (await factory.FreeSlotsAsync(patient, doctor.DoctorId))[0];
        var client = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(patient.Token));

        var response = await client.BookAppointmentAsync(
            new BookAppointmentRequest { TimeSlotId = slot.TimeSlotId, Symptoms = "Fever" },
            cancellationToken: TestContext.Current.CancellationToken);

        var appointment = response.Appointment;
        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
        Assert.Equal(patient.PatientId, appointment.PatientId);
        Assert.Equal("Dr. Sarah Johnson", appointment.DoctorDisplayName);
        Assert.Equal(slot.StartTime, appointment.StartTime);
        Assert.Equal(120, appointment.Fee.Units);
    }

    [Fact]
    public async Task BookAppointment_SlotAlreadyBooked_ReturnsAlreadyExists()
    {
        var doctor = await factory.SignInDoctorAsync(3);
        var first = await factory.RegisterPatientAsync();
        var second = await factory.RegisterPatientAsync();
        var slot = (await factory.FreeSlotsAsync(first, doctor.DoctorId))[0];
        var request = new BookAppointmentRequest { TimeSlotId = slot.TimeSlotId };
        await new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(first.Token))
            .BookAppointmentAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        var secondClient = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(second.Token));

        await RpcAssert.FailsWithAsync(
            () => secondClient.BookAppointmentAsync(request, cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.AlreadyExists,
            "schedules.slot-already-booked");
    }

    [Fact]
    public async Task BookAppointment_SameSlotConcurrently_ExactlyOneSucceeds()
    {
        var doctor = await factory.SignInDoctorAsync(4);
        var patients = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => factory.RegisterPatientAsync()));
        var slot = (await factory.FreeSlotsAsync(patients[0], doctor.DoctorId))[0];

        var attempts = await Task.WhenAll(patients.Select(async patient =>
        {
            var client = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(patient.Token));
            try
            {
                await client.BookAppointmentAsync(new BookAppointmentRequest { TimeSlotId = slot.TimeSlotId });
                return StatusCode.OK;
            }
            catch (RpcException exception)
            {
                return exception.StatusCode;
            }
        }));

        Assert.Single(attempts, status => status == StatusCode.OK);
        Assert.All(attempts.Where(status => status != StatusCode.OK), status => Assert.Equal(StatusCode.AlreadyExists, status));
    }

    [Fact]
    public async Task BookAppointment_CalledByDoctor_ReturnsPermissionDenied()
    {
        var doctor = await factory.SignInDoctorAsync(5);
        var slot = (await factory.FreeSlotsAsync(doctor, doctor.DoctorId))[0];
        var client = new AppointmentService.AppointmentServiceClient(factory.CreateInvoker(doctor.Token));

        await RpcAssert.FailsWithAsync(
            () => client.BookAppointmentAsync(
                new BookAppointmentRequest { TimeSlotId = slot.TimeSlotId },
                cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.PermissionDenied,
            "permission-denied");
    }
}
