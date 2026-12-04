using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Common;
using Medical.Domain.MedicalRecords;

namespace Medical.Application.Features.MedicalRecords.GetMedicalRecord;

internal sealed class GetMedicalRecordQueryHandler(IMedicalRecordQueries records, ICurrentUser currentUser)
    : IQueryHandler<GetMedicalRecordQuery, MedicalRecordDto>
{
    public Task<Result<MedicalRecordDto>> Handle(GetMedicalRecordQuery query, CancellationToken cancellationToken) =>
        records.LoadAsync(new MedicalRecordId(query.MedicalRecordId), currentUser, cancellationToken);
}
