using System.Text;
using Medical.Application.Abstractions.Identity;
using Medical.Application.Features.Auth;
using Medical.Domain.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Identity;

/// <summary>
/// Accounts on ASP.NET Core Identity. <see cref="UserManager{TUser}"/> takes no cancellation token, so the token is
/// checked between its calls; queries of our own pass it through.
/// </summary>
internal sealed class IdentityService(UserManager<ApplicationUser> userManager, TimeProvider timeProvider) : IIdentityService
{
    public async Task<Result<UserId>> CreateUserAsync(string email, string password, string role, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser { UserName = email, Email = email, CreatedAt = timeProvider.GetUtcNow() };

        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            return ToError(created);
        }

        var assigned = await userManager.AddToRoleAsync(user, role);
        return assigned.Succeeded ? new UserId(user.Id) : ToError(assigned);
    }

    public async Task<Result<AuthenticatedUser>> CheckCredentialsAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || !user.IsActive || await userManager.IsLockedOutAsync(user))
        {
            return AuthErrors.InvalidCredentials;
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            // Counts towards the lockout (5 failures lock the account for 15 minutes).
            await userManager.AccessFailedAsync(user);
            return AuthErrors.InvalidCredentials;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        var roles = await userManager.GetRolesAsync(user);
        return new AuthenticatedUser(new UserId(user.Id), user.Email ?? email, [.. roles], user.EmailConfirmed);
    }

    public async Task<Result<string>> GenerateEmailConfirmationTokenAsync(UserId userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return IdentityErrors.UserNotFound;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);

        // Identity tokens are standard base64 ('+', '/', '='); the link needs the URL-safe form.
        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
    }

    public async Task<Result> ConfirmEmailAsync(UserId userId, string token, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(token);
        if (!TryDecode(token, out var decoded))
        {
            return AuthErrors.InvalidConfirmationToken;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return AuthErrors.InvalidConfirmationToken;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var confirmed = await userManager.ConfirmEmailAsync(user, decoded);
        return confirmed.Succeeded ? Result.Success() : AuthErrors.InvalidConfirmationToken;
    }

    public Task<UserEmail?> GetEmailAsync(UserId userId, CancellationToken cancellationToken) =>
        userManager.Users
            .Where(user => user.Id == userId.Value && user.Email != null)
            .Select(user => new UserEmail(user.Email!, user.EmailConfirmed))
            .FirstOrDefaultAsync(cancellationToken);

    private static bool TryDecode(string token, out string decoded)
    {
        try
        {
            decoded = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            return true;
        }
        catch (FormatException)
        {
            decoded = string.Empty;
            return false;
        }
    }

    private static Error ToError(IdentityResult result)
    {
        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return AuthErrors.EmailTaken;
        }

        return AuthErrors.WeakPassword(string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
