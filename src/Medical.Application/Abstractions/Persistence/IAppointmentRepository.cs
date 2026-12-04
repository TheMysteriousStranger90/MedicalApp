using Medical.Domain.Appointments;

namespace Medical.Application.Abstractions.Persistence;

public interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(AppointmentId id, CancellationToken cancellationToken);

    void Add(Appointment appointment);
}
