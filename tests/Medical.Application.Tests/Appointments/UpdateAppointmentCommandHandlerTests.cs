using Medical.Application.Common;
using Medical.Application.Features.Appointments.UpdateAppointment;
using Medical.Application.Tests.Fakes;
using Medical.Domain.Appointments;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Application.Tests.Appointments;

public sealed class UpdateAppointmentCommandHandlerTests
{
    private readonly DoctorId doctorId = DoctorId.New();
    private readonly PatientId patientId = PatientId.New();

    [Fact]
    public async Task Handle_DoctorChangesSymptoms_ReturnsPermissionDeniedAndSavesNothing()
    {
        var appointment = TestData.BookedAppointment(doctorId, patientId);
        var unitOfWork = new FakeUnitOfWork();
        var handler = new UpdateAppointmentCommandHandler(
            new FakeAppointmentRepository(appointment), new NoAppointmentQueries(), unitOfWork, FakeCurrentUser.Doctor(doctorId));

        var result = await handler.Handle(new UpdateAppointmentCommand(appointment.Id.Value, "Cough", null), CancellationToken.None);

        Assert.Equal(ApplicationErrors.PermissionDenied, result.Error);
        Assert.Null(appointment.Symptoms);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_OtherPatient_ReturnsNotFound()
    {
        var appointment = TestData.BookedAppointment(doctorId, patientId);
        var handler = new UpdateAppointmentCommandHandler(
            new FakeAppointmentRepository(appointment), new NoAppointmentQueries(), new FakeUnitOfWork(), FakeCurrentUser.Patient(PatientId.New()));

        var result = await handler.Handle(new UpdateAppointmentCommand(appointment.Id.Value, "Cough", null), CancellationToken.None);

        Assert.Equal(AppointmentErrors.NotFound, result.Error);
    }
}
