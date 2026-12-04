using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Schedules.ListSchedules;

public sealed record ListSchedulesQuery(Guid DoctorId) : IQuery<IReadOnlyList<ScheduleDto>>;
