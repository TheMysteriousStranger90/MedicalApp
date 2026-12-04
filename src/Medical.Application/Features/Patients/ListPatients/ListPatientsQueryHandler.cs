using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;
using Medical.Domain.Common;

namespace Medical.Application.Features.Patients.ListPatients;

internal sealed class ListPatientsQueryHandler(IPatientQueries patients, ICurrentUser currentUser)
    : IQueryHandler<ListPatientsQuery, Page<PatientDto>>
{
    public Task<Result<Page<PatientDto>>> Handle(ListPatientsQuery query, CancellationToken cancellationToken) =>
        patients.ListAsync(AccessScope.For(currentUser), query.Page, cancellationToken);
}
