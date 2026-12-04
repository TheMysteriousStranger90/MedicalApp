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
}
