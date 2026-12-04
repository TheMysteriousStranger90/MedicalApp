using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Domain.Doctors;

namespace Medical.Application.Features.Doctors;

/// <summary>Read side of the doctor directory: projections straight into DTOs.</summary>
public interface IDoctorQueries
{
    Task<Result<Page<DoctorDto>>> ListAsync(string? specialization, PageRequest page, CancellationToken cancellationToken);

    Task<DoctorDto?> GetAsync(DoctorId id, CancellationToken cancellationToken);

    /// <summary>Active doctors with at least one free slot starting in [<paramref name="startsFrom"/>, <paramref name="startsBefore"/>) and after <paramref name="now"/>.</summary>
    Task<IReadOnlyList<DoctorDto>> ListWithFreeSlotsAsync(
        DateTimeOffset startsFrom, DateTimeOffset startsBefore, DateTimeOffset now, string? specialization, CancellationToken cancellationToken);

    Task<DoctorId?> FindIdByUserIdAsync(UserId userId, CancellationToken cancellationToken);
}
