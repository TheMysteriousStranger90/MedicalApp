using Medical.Application.Behaviors;
using Medical.Application.Common;
using Medical.Application.Tests.Fakes;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Application.Tests.Behaviors;

public sealed class AuthorizationBehaviorTests
{
    [Fact]
    public async Task Handle_AnonymousCallerOnProtectedRequest_ReturnsUnauthenticatedWithoutCallingHandler()
    {
        var behavior = new AuthorizationBehavior<AnyCallerRequest, Result>(FakeCurrentUser.Anonymous());
        var handlerCalled = false;

        var result = await behavior.Handle(new AnyCallerRequest("x"), _ => { handlerCalled = true; return Task.FromResult(Result.Success()); }, CancellationToken.None);

        Assert.Equal(ApplicationErrors.Unauthenticated, result.Error);
        Assert.False(handlerCalled);
    }

    [Fact]
    public async Task Handle_AnonymousCallerOnAllowAnonymousRequest_CallsHandler()
    {
        var behavior = new AuthorizationBehavior<AnonymousRequest, Result>(FakeCurrentUser.Anonymous());

        var result = await behavior.Handle(new AnonymousRequest(), _ => Task.FromResult(Result.Success()), CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Handle_CallerWithoutRequiredRole_ReturnsPermissionDenied()
    {
        var behavior = new AuthorizationBehavior<DoctorOnlyRequest, Result<int>>(FakeCurrentUser.Patient(PatientId.New()));

        var result = await behavior.Handle(new DoctorOnlyRequest(), _ => Task.FromResult(Result.Success(1)), CancellationToken.None);

        Assert.Equal(ApplicationErrors.PermissionDenied, result.Error);
    }

    [Fact]
    public async Task Handle_CallerWithRequiredRole_ReturnsHandlerResult()
    {
        var behavior = new AuthorizationBehavior<DoctorOnlyRequest, Result<int>>(FakeCurrentUser.Doctor(DoctorId.New()));

        var result = await behavior.Handle(new DoctorOnlyRequest(), _ => Task.FromResult(Result.Success(42)), CancellationToken.None);

        Assert.Equal(42, result.Value);
    }
}
