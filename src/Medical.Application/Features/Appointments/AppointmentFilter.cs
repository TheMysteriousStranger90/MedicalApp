using Medical.Domain.Appointments;

namespace Medical.Application.Features.Appointments;

/// <summary>Optional filters; appointments starting in [<see cref="From"/>, <see cref="To"/>).</summary>
public sealed record AppointmentFilter(AppointmentStatus? Status, DateTimeOffset? From, DateTimeOffset? To);
