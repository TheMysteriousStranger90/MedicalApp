using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;

namespace Medical.Application.Features.Doctors.ListDoctors;

public sealed record ListDoctorsQuery(string? Specialization, PageRequest Page) : IQuery<Page<DoctorDto>>;
