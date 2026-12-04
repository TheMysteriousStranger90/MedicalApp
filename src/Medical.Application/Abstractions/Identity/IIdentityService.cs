using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Identity;

/// <summary>Sign-in accounts (implemented with ASP.NET Core Identity).</summary>
public interface IIdentityService
{
    Task<Result<UserId>> CreateUserAsync(string email, string password, string role, CancellationToken cancellationToken);

    /// <summary>Checks the credentials; any mismatch yields the same error so accounts cannot be enumerated.</summary>
    Task<Result<AuthenticatedUser>> CheckCredentialsAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>
    /// A token that confirms the account's e-mail address, already URL-safe (base64url) for the confirmation link. It
    /// expires after 24 hours. Never store or log it. <see cref="IdentityErrors.UserNotFound"/> for an unknown account.
    /// </summary>
    Task<Result<string>> GenerateEmailConfirmationTokenAsync(UserId userId, CancellationToken cancellationToken);

    /// <summary>
    /// Confirms the e-mail address with a token from <see cref="GenerateEmailConfirmationTokenAsync"/>. A wrong, expired
    /// or malformed token and an unknown account all yield <c>AuthErrors.InvalidConfirmationToken</c>.
    /// </summary>
    Task<Result> ConfirmEmailAsync(UserId userId, string token, CancellationToken cancellationToken);

    /// <summary>The account's address, or null when the account does not exist.</summary>
    Task<UserEmail?> GetEmailAsync(UserId userId, CancellationToken cancellationToken);
}
