using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Identity;

/// <param name="EmailConfirmed">Whether the address was confirmed at sign-in; goes into the token as <c>email_verified</c>.</param>
public sealed record AuthenticatedUser(UserId UserId, string Email, IReadOnlyList<string> Roles, bool EmailConfirmed);
