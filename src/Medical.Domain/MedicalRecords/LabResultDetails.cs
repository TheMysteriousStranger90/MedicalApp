namespace Medical.Domain.MedicalRecords;

public sealed record LabResultDetails(
    string TestName,
    string TestResult,
    string ReferenceRange,
    DateOnly TestDate,
    bool IsAbnormal,
    string? LabName = null,
    string? Comments = null);
