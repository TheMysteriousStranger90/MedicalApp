using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Domain.MedicalRecords;

namespace Medical.Application.Features.MedicalRecords.AddLabResult;

/// <summary>The author of a record adds a lab result to it.</summary>
[RequireRoles(Roles.Doctor)]
public sealed record AddLabResultCommand(Guid MedicalRecordId, LabResultDetails LabResult) : ICommand<MedicalRecordDto>;
