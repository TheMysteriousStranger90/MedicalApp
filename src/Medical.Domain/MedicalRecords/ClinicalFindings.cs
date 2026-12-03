namespace Medical.Domain.MedicalRecords;

/// <summary>What the doctor found and prescribed.</summary>
public sealed record ClinicalFindings(
    string Diagnosis,
    string Treatment,
    string? Prescriptions = null,
    string? Notes = null);
