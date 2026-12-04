using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Doctors.ListAvailableDoctors;

/// <summary>Doctors with a free slot on <paramref name="Date"/> (a day in the clinic's time zone).</summary>
public sealed record ListAvailableDoctorsQuery(DateOnly Date, string? Specialization) : IQuery<IReadOnlyList<DoctorDto>>;
