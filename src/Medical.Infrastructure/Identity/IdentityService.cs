using Medical.Application.Abstractions.Identity;
using Medical.Application.Features.Auth;
using Medical.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace Medical.Infrastructure.Identity;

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
        return new AuthenticatedUser(new UserId(user.Id), user.Email ?? email, [.. roles]);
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
