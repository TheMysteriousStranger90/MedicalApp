namespace Medical.Domain.Doctors;

/// <summary>Descriptive details of a doctor that do not affect business rules.</summary>
public sealed record DoctorProfile(
    string FullName,
    string Specialization,
    string LicenseNumber,
    string? Education = null,
    string? Experience = null);
