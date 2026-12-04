using Medical.Application.Common;
using Medical.Application.Features.Doctors;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Queries;

internal sealed class DoctorQueries(MedicalDbContext db) : IDoctorQueries
{
    public async Task<Result<Page<DoctorDto>>> ListAsync(string? specialization, PageRequest page, CancellationToken cancellationToken)
    {
        var doctors = db.Doctors.Where(doctor => doctor.IsActive);
        if (!string.IsNullOrWhiteSpace(specialization))
        {
            doctors = doctors.Where(doctor => doctor.Specialization == specialization.Trim());
        }

        var rows = await doctors.OrderBy(doctor => doctor.FullName).ThenBy(doctor => doctor.Id).ToPageAsync(page, cancellationToken);
        return rows.Map(ToDto);
    }

    public async Task<DoctorDto?> GetAsync(DoctorId id, CancellationToken cancellationToken)
    {
        var doctor = await db.Doctors.SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        return doctor is null ? null : ToDto(doctor);
    }

    public async Task<IReadOnlyList<DoctorDto>> ListWithFreeSlotsAsync(
        DateTimeOffset startsFrom, DateTimeOffset startsBefore, DateTimeOffset now, string? specialization, CancellationToken cancellationToken)
    {
        var availableDoctorIds = db.Schedules
            .Where(schedule => schedule.IsAvailable)
            .Where(schedule => schedule.Slots.Any(slot =>
                slot.AppointmentId == null && slot.StartsAt >= startsFrom && slot.StartsAt < startsBefore && slot.StartsAt > now))
            .Select(schedule => schedule.DoctorId);

        var doctors = db.Doctors.Where(doctor => doctor.IsActive && availableDoctorIds.Contains(doctor.Id));
        if (!string.IsNullOrWhiteSpace(specialization))
        {
            doctors = doctors.Where(doctor => doctor.Specialization == specialization.Trim());
        }

        var rows = await doctors.OrderBy(doctor => doctor.FullName).ToListAsync(cancellationToken);
        return [.. rows.Select(ToDto)];
    }

    public async Task<DoctorId?> FindIdByUserIdAsync(UserId userId, CancellationToken cancellationToken) =>
        await db.Doctors.Where(doctor => doctor.UserId == userId).Select(doctor => (DoctorId?)doctor.Id).SingleOrDefaultAsync(cancellationToken);

    private static DoctorDto ToDto(Doctor doctor) => new(
        doctor.Id.Value,
        doctor.FullName,
        doctor.Specialization,
        doctor.LicenseNumber,
        doctor.Education,
        doctor.Experience,
        doctor.ConsultationFee.Amount,
        doctor.ConsultationFee.Currency);
}
