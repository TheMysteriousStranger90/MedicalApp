using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Medical.Client.Tests.Infrastructure;

/// <summary>Runs the web client in memory. No backend is started: these tests cover what happens before any gRPC call.</summary>
public sealed class ClientAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Backend:Address", "https://localhost:1");
        builder.UseSetting("Management:RequireHost", string.Empty);
    }

    /// <summary>The cookies are Secure-only (__Host- prefix), so tests talk HTTPS like a browser would.</summary>
    public HttpClient CreateBrowserClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
}
