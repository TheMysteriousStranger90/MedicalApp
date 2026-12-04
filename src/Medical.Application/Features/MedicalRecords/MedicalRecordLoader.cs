using Medical.Application.Abstractions.Authentication;
using Medical.Domain.Common;
using Medical.Domain.MedicalRecords;

namespace Medical.Application.Features.MedicalRecords;

internal static class MedicalRecordLoader
{
    public static async Task<Result<MedicalRecordDto>> LoadAsync(
        this IMedicalRecordQueries queries, MedicalRecordId id, ICurrentUser user, CancellationToken cancellationToken)
    {
        var record = await queries.GetAsync(id, AccessScope.For(user), cancellationToken);
        return record is null ? MedicalRecordErrors.NotFound : record;
    }
}
