using Medical.Domain.Appointments;

namespace Medical.Application.Features.Appointments;

public sealed record AppointmentDto(
    Guid Id,
    Guid DoctorId,
    string DoctorName,
    Guid PatientId,
    string PatientName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    AppointmentStatus Status,
    string? Symptoms,
    string? Notes,
    decimal Fee,
    string Currency,
    bool IsPaid,
    string? CancellationReason,
    Guid? MedicalRecordId,
    DateTimeOffset CreatedAt);
