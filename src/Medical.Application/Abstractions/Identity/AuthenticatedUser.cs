using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Identity;

public sealed record AuthenticatedUser(UserId UserId, string Email, IReadOnlyList<string> Roles);
