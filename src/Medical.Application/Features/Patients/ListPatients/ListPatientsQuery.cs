using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;

namespace Medical.Application.Features.Patients.ListPatients;

/// <summary>Doctors get the patients they have appointments with; administrators get everyone.</summary>
[RequireRoles(Roles.Doctor, Roles.Administrator)]
public sealed record ListPatientsQuery(PageRequest Page) : IQuery<Page<PatientDto>>;
