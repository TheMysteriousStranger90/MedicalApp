using Medical.Application.Features.Schedules;
using Medical.Domain.Doctors;
using Medical.Domain.Schedules;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Queries;

internal sealed class ScheduleQueries(MedicalDbContext db) : IScheduleQueries
{
    public async Task<ScheduleDto?> GetAsync(ScheduleId id, CancellationToken cancellationToken)
    {
        var schedule = await db.Schedules.SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        return schedule is null ? null : ScheduleDto.From(schedule);
    }

    public async Task<IReadOnlyList<ScheduleDto>> ListByDoctorAsync(DoctorId doctorId, CancellationToken cancellationToken)
    {
        var schedules = await db.Schedules
            .Where(schedule => schedule.DoctorId == doctorId)
            .OrderBy(schedule => schedule.DayOfWeek)
            .ToListAsync(cancellationToken);
        return [.. schedules.Select(ScheduleDto.From)];
    }

    public async Task<IReadOnlyList<TimeSlotDto>> ListFreeSlotsAsync(
        DoctorId doctorId, DateTimeOffset startsFrom, DateTimeOffset startsBefore, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var slots = await db.Schedules
            .Where(schedule => schedule.DoctorId == doctorId && schedule.IsAvailable)
            .SelectMany(
                schedule => schedule.Slots.Where(slot =>
                    slot.AppointmentId == null && slot.StartsAt >= startsFrom && slot.StartsAt < startsBefore && slot.StartsAt > now),
                (schedule, slot) => new { ScheduleId = schedule.Id, slot.Id, slot.StartsAt, slot.EndsAt })
            .OrderBy(slot => slot.StartsAt)
            .ToListAsync(cancellationToken);

        return [.. slots.Select(slot => new TimeSlotDto(slot.Id.Value, slot.ScheduleId.Value, slot.StartsAt, slot.EndsAt, IsBooked: false))];
    }
}
