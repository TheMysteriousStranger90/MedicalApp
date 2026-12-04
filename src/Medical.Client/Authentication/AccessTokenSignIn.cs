using System.Security.Claims;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Medical.Client.Authentication;

/// <summary>
/// Signs the user in with the service's access token. The token lives in the encrypted authentication ticket
/// (never in a separate cookie or in the browser), and the session ends when the token expires.
/// </summary>
public static class AccessTokenSignIn
{
    public static Task SignInAsync(this HttpContext httpContext, AccessToken token, string email, bool persistent)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(token);

        List<Claim> claims =
        [
            new(ClientClaimTypes.UserId, token.UserId),
            new(ClientClaimTypes.Email, email),
            new(ClientClaimTypes.EmailVerified, token.EmailVerified ? "true" : "false"),
            .. token.Roles.Select(role => new Claim(ClientClaimTypes.Role, role))
        ];
        if (!string.IsNullOrEmpty(token.DoctorId))
        {
            claims.Add(new Claim(ClientClaimTypes.DoctorId, token.DoctorId));
        }

        if (!string.IsNullOrEmpty(token.PatientId))
        {
            claims.Add(new Claim(ClientClaimTypes.PatientId, token.PatientId));
        }

        var identity = new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme, ClientClaimTypes.Email, ClientClaimTypes.Role);
        var properties = new AuthenticationProperties
        {
            IsPersistent = persistent,
            ExpiresUtc = token.ExpireTime.ToDateTimeOffset(),
            AllowRefresh = false
        };
        properties.StoreTokens([new AuthenticationToken { Name = ClientClaimTypes.AccessTokenName, Value = token.Token }]);

        return httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties);
    }

    /// <summary>
    /// Marks the signed-in user's address as confirmed in the current cookie (same ticket, token and expiry), so the
    /// banner disappears without signing in again. The service's own token keeps its claim until the next sign-in.
    /// </summary>
    public static async Task MarkEmailVerifiedAsync(this HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        var current = await httpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (current is not { Succeeded: true, Principal.Identity: ClaimsIdentity identity })
        {
            return;
        }

        var updated = new ClaimsIdentity(
            identity.Claims.Where(claim => claim.Type != ClientClaimTypes.EmailVerified).Append(new Claim(ClientClaimTypes.EmailVerified, "true")),
            identity.AuthenticationType,
            identity.NameClaimType,
            identity.RoleClaimType);
        var principal = new ClaimsPrincipal(updated);

        await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, current.Properties);
        httpContext.User = principal;
    }
}
