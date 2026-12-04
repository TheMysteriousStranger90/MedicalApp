using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Identity;

/// <summary>Account states that make a background task about the account pointless (no personal data in the codes).</summary>
public static class IdentityErrors
{
    public static readonly Error UserNotFound = Error.NotFound("identity.user-not-found", "The account does not exist.");

    public static readonly Error EmailAlreadyConfirmed =
        Error.RuleViolation("identity.already-confirmed", "The e-mail address of the account is already confirmed.");
}
