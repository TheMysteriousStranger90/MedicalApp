using Medical.Application.Abstractions.Persistence;
using Medical.Domain.Appointments;
using Medical.Domain.Doctors;
using Medical.Domain.Schedules;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Repositories;

internal sealed class ScheduleRepository(MedicalDbContext db) : IScheduleRepository
{
    private IQueryable<Schedule> Aggregates => db.Schedules.AsTracking().Include(schedule => schedule.Slots).AsSplitQuery();

    public Task<Schedule?> GetByIdAsync(ScheduleId id, CancellationToken cancellationToken) =>
        Aggregates.SingleOrDefaultAsync(schedule => schedule.Id == id, cancellationToken);

    public Task<Schedule?> GetBySlotIdAsync(TimeSlotId slotId, CancellationToken cancellationToken) =>
        Aggregates.SingleOrDefaultAsync(schedule => schedule.Slots.Any(slot => slot.Id == slotId), cancellationToken);

    public Task<Schedule?> GetByAppointmentIdAsync(AppointmentId appointmentId, CancellationToken cancellationToken) =>
        Aggregates.SingleOrDefaultAsync(schedule => schedule.Slots.Any(slot => slot.AppointmentId == appointmentId), cancellationToken);

    public async Task<IReadOnlyList<Schedule>> ListByDoctorAsync(DoctorId doctorId, CancellationToken cancellationToken) =>
        await Aggregates.Where(schedule => schedule.DoctorId == doctorId).ToListAsync(cancellationToken);

    public void Add(Schedule schedule) => db.Schedules.Add(schedule);

    public void Remove(Schedule schedule) => db.Schedules.Remove(schedule);
}
