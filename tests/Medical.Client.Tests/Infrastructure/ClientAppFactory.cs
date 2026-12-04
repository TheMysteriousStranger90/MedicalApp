using System.Net;
using Google.Protobuf.WellKnownTypes;
using Medical.Client.Authentication;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Medical.Client.Tests.Infrastructure;

/// <summary>Runs the web client in memory. No backend is started: these tests cover what happens before any gRPC call.</summary>
public sealed class ClientAppFactory : WebApplicationFactory<Program>
{
    private static readonly Uri BaseAddress = new("https://localhost");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Backend:Address", "https://localhost:1");
        builder.UseSetting("Management:RequireHost", string.Empty);
    }

    /// <summary>The cookies are Secure-only (__Host- prefix), so tests talk HTTPS like a browser would.</summary>
    public HttpClient CreateBrowserClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = BaseAddress, AllowAutoRedirect = false });

    /// <summary>A browser (cookie jar, no automatic redirects) on <paramref name="host"/> that is not signed in.</summary>
    internal static HttpClient CreateAnonymousBrowser(WebApplicationFactory<Program> host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return host.CreateDefaultClient(BaseAddress, new CookieJarHandler(new CookieContainer()));
    }

    /// <summary>A client app whose AuthService calls go to <paramref name="auth"/> instead of a backend.</summary>
    internal WebApplicationFactory<Program> WithAuthService(FakeAuthServiceClient auth) =>
        WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddTransient<AuthService.AuthServiceClient>(_ => auth)));

    /// <summary>
    /// A browser (cookie jar, no automatic redirects) on <paramref name="host"/>, signed in as a patient through the
    /// app's own <see cref="AccessTokenSignIn"/>: the cookie it issues is put into the jar.
    /// </summary>
    internal static async Task<HttpClient> CreateSignedInBrowserAsync(
        WebApplicationFactory<Program> host, bool emailVerified, string? userId = null)
    {
        ArgumentNullException.ThrowIfNull(host);

        var cookies = new CookieContainer();
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            context.Request.Scheme = BaseAddress.Scheme;
            context.Request.Host = new HostString(BaseAddress.Host);

            var token = new AccessToken
            {
                Token = "test-access-token",
                ExpireTime = Timestamp.FromDateTimeOffset(TimeProvider.System.GetUtcNow().AddHours(1)),
                UserId = userId ?? Guid.NewGuid().ToString(),
                PatientId = Guid.NewGuid().ToString(),
                Roles = { Roles.Patient },
                EmailVerified = emailVerified
            };
            await context.SignInAsync(token, "patient@tests.example", persistent: false);

            foreach (var setCookie in context.Response.Headers.SetCookie)
            {
                cookies.SetCookies(BaseAddress, setCookie!);
            }
        }

        return host.CreateDefaultClient(BaseAddress, new CookieJarHandler(cookies));
    }
}
