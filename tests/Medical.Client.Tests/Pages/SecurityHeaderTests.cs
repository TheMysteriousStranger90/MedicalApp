using Medical.Client.Tests.Infrastructure;

namespace Medical.Client.Tests.Pages;

public sealed class SecurityHeaderTests(ClientAppFactory factory)
{
    [Fact]
    public async Task Get_AnyPage_SendsStrictSecurityHeaders()
    {
        using var client = factory.CreateBrowserClient();

        var response = await client.GetAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        var csp = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("default-src 'self'", csp, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", csp, StringComparison.Ordinal);
        Assert.DoesNotContain("unsafe-inline", csp, StringComparison.Ordinal);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        Assert.NotEmpty(response.Headers.GetValues("Permissions-Policy"));
    }

    [Fact]
    public async Task Get_LayoutPage_LoadsNoThirdPartyResources()
    {
        using var client = factory.CreateBrowserClient();

        var html = await client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.DoesNotContain("https://", html.Replace("https://localhost", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }
}
