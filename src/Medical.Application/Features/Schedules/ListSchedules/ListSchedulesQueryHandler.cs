using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Common;
using Medical.Domain.Doctors;

namespace Medical.Application.Features.Schedules.ListSchedules;

internal sealed class ListSchedulesQueryHandler(IScheduleQueries schedules) : IQueryHandler<ListSchedulesQuery, IReadOnlyList<ScheduleDto>>
{
    public async Task<Result<IReadOnlyList<ScheduleDto>>> Handle(ListSchedulesQuery query, CancellationToken cancellationToken) =>
        Result.Success(await schedules.ListByDoctorAsync(new DoctorId(query.DoctorId), cancellationToken));
}
