using System.Net;
using Medical.Client.Tests.Infrastructure;

namespace Medical.Client.Tests.Pages;

public sealed class PageAccessTests(ClientAppFactory factory)
{
    private readonly HttpClient client = factory.CreateBrowserClient();

    [Theory]
    [InlineData("/Appointments")]
    [InlineData("/Doctors")]
    [InlineData("/Schedule")]
    [InlineData("/Patients")]
    [InlineData("/MedicalRecords")]
    public async Task Get_ProtectedPageAsAnonymous_RedirectsToLoginWithReturnUrl(string path)
    {
        var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login", response.Headers.Location?.PathAndQuery, StringComparison.Ordinal);
        Assert.Contains("ReturnUrl=" + Uri.EscapeDataString(path), response.Headers.Location?.Query, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Privacy")]
    [InlineData("/Account/Login")]
    [InlineData("/Account/Register")]
    [InlineData("/Account/AccessDenied")]
    [InlineData("/Account/ConfirmEmail")]
    public async Task Get_PublicPageAsAnonymous_ReturnsOk(string path)
    {
        var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_LoginPage_RendersFormWithAntiforgeryToken()
    {
        var html = await client.GetStringAsync(new Uri("/Account/Login", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Contains("__RequestVerificationToken", html, StringComparison.Ordinal);
        Assert.Contains("name=\"Input.Email\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Get_LoginPageWithAbsoluteReturnUrl_DoesNotRenderItAsRedirectTarget()
    {
        var html = await client.GetStringAsync(
            new Uri("/Account/Login?ReturnUrl=https%3A%2F%2Fevil.example%2F", UriKind.Relative), TestContext.Current.CancellationToken);

        // The value is kept for the form, but only local URLs are ever redirected to (see LoginModel.SafeReturnUrl).
        Assert.DoesNotContain("<a href=\"https://evil.example", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Get_StaticAssetAsAnonymous_IsServedDespiteTheFallbackPolicy()
    {
        var response = await client.GetAsync(new Uri("/lib/font-awesome/css/all.min.css", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_UnknownPageAsAnonymous_AsksToSignInInsteadOfRevealingWhatExists()
    {
        var response = await client.GetAsync(new Uri("/Appointments/DoesNotExist", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login", response.Headers.Location?.PathAndQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Get_StatusCodePage_RendersFriendlyMessage()
    {
        var html = await client.GetStringAsync(new Uri("/StatusCode/404", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Contains("Not found", html, StringComparison.Ordinal);
    }
}
