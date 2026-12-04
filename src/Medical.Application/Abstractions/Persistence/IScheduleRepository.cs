using Medical.Domain.Appointments;
using Medical.Domain.Doctors;
using Medical.Domain.Schedules;

namespace Medical.Application.Abstractions.Persistence;

/// <summary>Loads and stores whole <see cref="Schedule"/> aggregates, including their time slots.</summary>
public interface IScheduleRepository
{
    Task<Schedule?> GetByIdAsync(ScheduleId id, CancellationToken cancellationToken);

    Task<Schedule?> GetBySlotIdAsync(TimeSlotId slotId, CancellationToken cancellationToken);

    Task<Schedule?> GetByAppointmentIdAsync(AppointmentId appointmentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Schedule>> ListByDoctorAsync(DoctorId doctorId, CancellationToken cancellationToken);

    void Add(Schedule schedule);

    void Remove(Schedule schedule);
}
