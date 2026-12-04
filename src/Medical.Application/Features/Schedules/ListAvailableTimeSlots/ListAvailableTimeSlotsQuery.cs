using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Schedules.ListAvailableTimeSlots;

/// <summary>Free slots of a doctor between two days (inclusive) in the clinic's time zone.</summary>
public sealed record ListAvailableTimeSlotsQuery(Guid DoctorId, DateOnly From, DateOnly To) : IQuery<IReadOnlyList<TimeSlotDto>>;
