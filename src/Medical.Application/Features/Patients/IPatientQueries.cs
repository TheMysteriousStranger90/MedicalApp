using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Domain.Patients;

namespace Medical.Application.Features.Patients;

public interface IPatientQueries
{
    /// <summary>The patient, or null when it does not exist or lies outside <paramref name="scope"/>.</summary>
    Task<PatientDto?> GetAsync(PatientId id, AccessScope scope, CancellationToken cancellationToken);

    Task<Result<Page<PatientDto>>> ListAsync(AccessScope scope, PageRequest page, CancellationToken cancellationToken);

    Task<bool> IsVisibleAsync(PatientId id, AccessScope scope, CancellationToken cancellationToken);

    Task<PatientId?> FindIdByUserIdAsync(UserId userId, CancellationToken cancellationToken);
}
