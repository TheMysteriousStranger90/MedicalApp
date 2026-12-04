using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.MedicalRecords.GetMedicalRecord;

public sealed record GetMedicalRecordQuery(Guid MedicalRecordId) : IQuery<MedicalRecordDto>;
