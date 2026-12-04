using Medical.Domain.Common;

namespace Medical.Application.Features.Auth;

public static class AuthErrors
{
    /// <summary>Unknown e-mail, wrong password, locked-out or inactive account: one answer, so accounts cannot be probed.</summary>
    public static readonly Error InvalidCredentials = Error.Unauthorized("auth.invalid-credentials", "The e-mail or password is incorrect.");

    public static readonly Error EmailTaken = Error.Conflict("auth.email-taken", "An account with this e-mail already exists.");

    /// <summary>Wrong, expired or malformed token, or an unknown account: one answer, so accounts cannot be probed.</summary>
    public static readonly Error InvalidConfirmationToken =
        Error.Validation("auth.invalid-confirmation-token", "The confirmation link is invalid or has expired.");

    public static Error WeakPassword(string details) => Error.Validation("auth.weak-password", details);
}
