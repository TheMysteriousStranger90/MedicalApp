namespace Medical.Application.Features.Schedules;

public sealed record TimeSlotDto(Guid Id, Guid ScheduleId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, bool IsBooked);
