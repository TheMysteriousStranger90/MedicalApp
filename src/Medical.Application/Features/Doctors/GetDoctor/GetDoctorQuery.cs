using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Doctors.GetDoctor;

public sealed record GetDoctorQuery(Guid DoctorId) : IQuery<DoctorDto>;
