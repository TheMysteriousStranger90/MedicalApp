using Medical.Domain.Doctors;
using Medical.Domain.Schedules;

namespace Medical.Application.Features.Schedules;

public interface IScheduleQueries
{
    Task<ScheduleDto?> GetAsync(ScheduleId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScheduleDto>> ListByDoctorAsync(DoctorId doctorId, CancellationToken cancellationToken);

    /// <summary>Free slots of available schedules starting in [<paramref name="startsFrom"/>, <paramref name="startsBefore"/>) and after <paramref name="now"/>.</summary>
    Task<IReadOnlyList<TimeSlotDto>> ListFreeSlotsAsync(
        DoctorId doctorId, DateTimeOffset startsFrom, DateTimeOffset startsBefore, DateTimeOffset now, CancellationToken cancellationToken);
}
