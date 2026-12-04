namespace Medical.Application.Features.MedicalRecords;

public sealed record MedicalRecordDto(
    Guid Id,
    Guid PatientId,
    Guid DoctorId,
    string DoctorName,
    Guid? AppointmentId,
    string Diagnosis,
    string Treatment,
    string? Prescriptions,
    string? Notes,
    DateTimeOffset CreatedAt,
    IReadOnlyList<LabResultDto> LabResults);
