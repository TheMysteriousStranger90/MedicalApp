using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;

namespace Medical.Application.Features.MedicalRecords.ListMedicalRecords;

public sealed record ListMedicalRecordsQuery(Guid PatientId, PageRequest Page) : IQuery<Page<MedicalRecordDto>>;
