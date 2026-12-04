using Medical.Domain.Patients;

namespace Medical.Application.Features.Patients;

public sealed record PatientDto(
    Guid Id,
    string FullName,
    DateOnly DateOfBirth,
    Gender Gender,
    string Phone,
    string Address,
    string? EmergencyContact,
    string? BloodGroup,
    string? Allergies,
    string? ChronicConditions);
