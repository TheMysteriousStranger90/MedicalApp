using MediatR;
using Medical.Application.Abstractions.Authentication;
using Medical.Domain.Common;

namespace Medical.Application.Tests.Behaviors;

public sealed record AnyCallerRequest(string Name) : IRequest<Result>;

[AllowAnonymous]
public sealed record AnonymousRequest : IRequest<Result>;

[RequireRoles(Roles.Doctor)]
public sealed record DoctorOnlyRequest : IRequest<Result<int>>;
