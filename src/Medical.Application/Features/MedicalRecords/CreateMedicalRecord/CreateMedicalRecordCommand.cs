using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Domain.MedicalRecords;

namespace Medical.Application.Features.MedicalRecords.CreateMedicalRecord;

/// <summary>A doctor writes a record for one of their patients outside an appointment.</summary>
[RequireRoles(Roles.Doctor)]
public sealed record CreateMedicalRecordCommand(
    Guid PatientId,
    string Diagnosis,
    string Treatment,
    string? Prescriptions,
    string? Notes,
    IReadOnlyList<LabResultDetails> LabResults) : ICommand<MedicalRecordDto>;
