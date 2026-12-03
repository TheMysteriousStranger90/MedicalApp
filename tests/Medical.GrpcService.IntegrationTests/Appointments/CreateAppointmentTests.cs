using Google.Protobuf.WellKnownTypes;
using Medical.GrpcService.IntegrationTests.Infrastructure;

namespace Medical.GrpcService.IntegrationTests.Appointments;

public sealed class CreateAppointmentTests(MedicalApiFactory factory)
{
    private readonly AppointmentService.AppointmentServiceClient appointments = new(factory.CreateGrpcChannel());
    private readonly AuthenticationService.AuthenticationServiceClient authentication = new(factory.CreateGrpcChannel());
    private readonly DoctorService.DoctorServiceClient doctors = new(factory.CreateGrpcChannel());

    [Fact]
    public async Task CreateAppointment_ValidRequest_IsReturnedByGetAppointmentById()
    {
        var ct = TestContext.Current.CancellationToken;
        var patient = await authentication.LoginAsync(
            new LoginRequest { Email = SeedAccounts.Patient.Email, Password = SeedAccounts.Patient.Password },
            cancellationToken: ct);
        var cardiologists = await doctors.GetDoctorsAsync(new GetDoctorsRequest { Specialization = "Cardiology" }, cancellationToken: ct);
        var doctor = cardiologists.Doctors[0];
        var startsAt = Timestamp.FromDateTime(new DateTime(2030, 1, 15, 9, 0, 0, DateTimeKind.Utc));

        var created = await appointments.CreateAppointmentAsync(
            new CreateAppointmentRequest
            {
                DoctorId = doctor.Id,
                PatientId = patient.UserId,
                AppointmentDate = startsAt,
                Symptoms = "Headache"
            },
            cancellationToken: ct);

        var loaded = await appointments.GetAppointmentByIdAsync(new AppointmentByIdRequest { Id = created.Id }, cancellationToken: ct);
        Assert.Equal(doctor.Id, loaded.DoctorId);
        Assert.Equal(patient.UserId, loaded.PatientId);
        Assert.Equal(startsAt, loaded.AppointmentDate);
        Assert.Equal(AppointmentStatus.Scheduled, loaded.Status);
    }
}
