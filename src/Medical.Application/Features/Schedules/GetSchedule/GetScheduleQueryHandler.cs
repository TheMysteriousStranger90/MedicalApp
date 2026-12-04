using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Common;
using Medical.Domain.Schedules;

namespace Medical.Application.Features.Schedules.GetSchedule;

internal sealed class GetScheduleQueryHandler(IScheduleQueries schedules) : IQueryHandler<GetScheduleQuery, ScheduleDto>
{
    public async Task<Result<ScheduleDto>> Handle(GetScheduleQuery query, CancellationToken cancellationToken)
    {
        var schedule = await schedules.GetAsync(new ScheduleId(query.ScheduleId), cancellationToken);
        return schedule is null ? ScheduleErrors.NotFound : schedule;
    }
}
