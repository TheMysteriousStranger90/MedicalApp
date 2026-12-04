using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Schedules.GetSchedule;

public sealed record GetScheduleQuery(Guid ScheduleId) : IQuery<ScheduleDto>;
