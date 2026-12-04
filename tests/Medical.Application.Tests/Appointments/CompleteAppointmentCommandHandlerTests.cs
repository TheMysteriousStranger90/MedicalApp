using Medical.Application.Features.Appointments.CompleteAppointment;
using Medical.Application.Tests.Fakes;
using Medical.Domain.Appointments;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Application.Tests.Appointments;

public sealed class CompleteAppointmentCommandHandlerTests
{
    [Fact]
    public async Task Handle_DoctorOfAnotherAppointment_ReturnsNotFoundAndCreatesNoRecord()
    {
        var appointment = TestData.BookedAppointment(DoctorId.New(), PatientId.New());
        var records = new NoMedicalRecordRepository();
        var handler = new CompleteAppointmentCommandHandler(
            new FakeAppointmentRepository(appointment),
            records,
            new NoAppointmentQueries(),
            new FakeUnitOfWork(),
            FakeCurrentUser.Doctor(DoctorId.New()),
            TestData.Calendar(now: TestData.Now.AddHours(2)));

        var result = await handler.Handle(
            new CompleteAppointmentCommand(appointment.Id.Value, "Flu", "Rest", null, null), CancellationToken.None);

        Assert.Equal(AppointmentErrors.NotFound, result.Error);
        Assert.Empty(records.Added);
        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
    }
}
