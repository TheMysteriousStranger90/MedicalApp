using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Identity;

/// <summary>Sign-in accounts (implemented with ASP.NET Core Identity).</summary>
public interface IIdentityService
{
    Task<Result<UserId>> CreateUserAsync(string email, string password, string role, CancellationToken cancellationToken);

    /// <summary>Checks the credentials; any mismatch yields the same error so accounts cannot be enumerated.</summary>
    Task<Result<AuthenticatedUser>> CheckCredentialsAsync(string email, string password, CancellationToken cancellationToken);
}
