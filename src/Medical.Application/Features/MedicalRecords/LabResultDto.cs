namespace Medical.Application.Features.MedicalRecords;

public sealed record LabResultDto(
    Guid Id,
    string TestName,
    string TestResult,
    string ReferenceRange,
    DateOnly TestDate,
    string? LabName,
    bool IsAbnormal,
    string? Comments);
