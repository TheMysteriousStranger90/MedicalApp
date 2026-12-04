namespace Medical.Domain.Patients;

/// <summary>Personal and medical details a patient provides.</summary>
public sealed record PatientDetails(
    string FullName,
    DateOnly DateOfBirth,
    Gender Gender,
    string Phone,
    string Address,
    string? EmergencyContact = null,
    string? BloodGroup = null,
    string? Allergies = null,
    string? ChronicConditions = null);
