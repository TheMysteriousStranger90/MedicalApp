using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.Application.Features.Appointments;
using Medical.Domain.Appointments;
using Medical.Domain.Common;

namespace Medical.Application.Tests.Fakes;

/// <summary>For handlers that must fail before they read anything back.</summary>
internal sealed class NoAppointmentQueries : IAppointmentQueries
{
    public Task<AppointmentDto?> GetAsync(AppointmentId id, AccessScope scope, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The handler should have failed before reading the appointment.");

    public Task<Result<Page<AppointmentDto>>> ListAsync(
        AppointmentFilter filter, AccessScope scope, PageRequest page, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Not used.");
}
