namespace Medical.Application.Features.Doctors;

public sealed record DoctorDto(
    Guid Id,
    string FullName,
    string Specialization,
    string LicenseNumber,
    string? Education,
    string? Experience,
    decimal ConsultationFee,
    string Currency);
