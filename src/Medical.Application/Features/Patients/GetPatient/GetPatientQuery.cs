using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Patients.GetPatient;

public sealed record GetPatientQuery(Guid PatientId) : IQuery<PatientDto>;
