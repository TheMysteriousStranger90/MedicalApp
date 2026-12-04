using System.Net;
using System.Text.RegularExpressions;
using Grpc.Core;
using Medical.Client.Tests.Infrastructure;

namespace Medical.Client.Tests.Account;

/// <summary>The confirmation page, the banner for unconfirmed addresses and its resend form, against a fake AuthService.</summary>
public sealed partial class ConfirmEmailPageTests(ClientAppFactory factory)
{
    private const string BannerText = "Please confirm your e-mail address";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ConfirmEmail_GetFromLink_ShowsConfirmButtonWithoutCallingBackend()
    {
        var auth = new FakeAuthServiceClient();
        await using var host = factory.WithAuthService(auth);
        using var browser = ClientAppFactory.CreateAnonymousBrowser(host);
        var userId = Guid.NewGuid().ToString();

        var response = await browser.GetAsync(ConfirmLink(userId, "dG9rZW4"), CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync(CancellationToken);
        Assert.Contains("Confirm my e-mail address", html, StringComparison.Ordinal);
        Assert.Contains($"name=\"userId\" value=\"{userId}\"", html, StringComparison.Ordinal);
        Assert.Contains("name=\"token\" value=\"dG9rZW4\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Your e-mail address is confirmed.", html, StringComparison.Ordinal);
        Assert.Empty(auth.ConfirmEmailRequests);
    }

    [Fact]
    public async Task ConfirmEmail_GetWithoutToken_ShowsInvalidLinkMessage()
    {
        await using var host = factory.WithAuthService(new FakeAuthServiceClient());
        using var browser = ClientAppFactory.CreateAnonymousBrowser(host);

        var html = await browser.GetStringAsync(new Uri($"/Account/ConfirmEmail?userId={Guid.NewGuid()}", UriKind.Relative), CancellationToken);

        Assert.Contains("This confirmation link is invalid or has expired.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Confirm my e-mail address", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConfirmEmail_PostAnonymous_ConfirmsAddress()
    {
        var auth = new FakeAuthServiceClient();
        await using var host = factory.WithAuthService(auth);
        using var browser = ClientAppFactory.CreateAnonymousBrowser(host);
        var userId = Guid.NewGuid().ToString();

        var response = await ConfirmAsync(browser, userId, "dG9rZW4");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Your e-mail address is confirmed.", await response.Content.ReadAsStringAsync(CancellationToken), StringComparison.Ordinal);
        var request = Assert.Single(auth.ConfirmEmailRequests);
        Assert.Equal((userId, "dG9rZW4"), (request.UserId, request.Token));
    }

    [Fact]
    public async Task ConfirmEmail_PostWithoutAntiforgeryToken_IsRejected()
    {
        var auth = new FakeAuthServiceClient();
        await using var host = factory.WithAuthService(auth);
        using var browser = ClientAppFactory.CreateAnonymousBrowser(host);

        var response = await browser.PostAsync(
            new Uri("/Account/ConfirmEmail", UriKind.Relative),
            new FormUrlEncodedContent([new("userId", Guid.NewGuid().ToString()), new("token", "dG9rZW4")]),
            CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(auth.ConfirmEmailRequests);
    }

    [Fact]
    public async Task ConfirmEmail_PostInvalidToken_ShowsInvalidLinkMessage()
    {
        var auth = new FakeAuthServiceClient
        {
            ConfirmEmailFailure = new RpcException(new Status(StatusCode.InvalidArgument, "The confirmation link is invalid or has expired."))
        };
        await using var host = factory.WithAuthService(auth);
        using var browser = ClientAppFactory.CreateAnonymousBrowser(host);

        var response = await ConfirmAsync(browser, Guid.NewGuid().ToString(), "d3Jvbmc");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("This confirmation link is invalid or has expired.", await response.Content.ReadAsStringAsync(CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConfirmEmail_PostSignedInAsSameUser_HidesBannerWithoutSigningInAgain()
    {
        await using var host = factory.WithAuthService(new FakeAuthServiceClient());
        var userId = Guid.NewGuid().ToString();
        using var browser = await ClientAppFactory.CreateSignedInBrowserAsync(host, emailVerified: false, userId);

        await ConfirmAsync(browser, userId, "dG9rZW4");

        var html = await browser.GetStringAsync(new Uri("/Privacy", UriKind.Relative), CancellationToken);
        Assert.DoesNotContain(BannerText, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConfirmEmail_PostSignedInAsOtherUser_KeepsBanner()
    {
        await using var host = factory.WithAuthService(new FakeAuthServiceClient());
        using var browser = await ClientAppFactory.CreateSignedInBrowserAsync(host, emailVerified: false);

        await ConfirmAsync(browser, Guid.NewGuid().ToString(), "dG9rZW4");

        var html = await browser.GetStringAsync(new Uri("/Privacy", UriKind.Relative), CancellationToken);
        Assert.Contains(BannerText, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Layout_UnverifiedUser_ShowsConfirmationBanner()
    {
        using var browser = await ClientAppFactory.CreateSignedInBrowserAsync(factory, emailVerified: false);

        var html = await browser.GetStringAsync(new Uri("/Privacy", UriKind.Relative), CancellationToken);

        Assert.Contains(BannerText, html, StringComparison.Ordinal);
        Assert.Contains("action=\"/Account/ResendConfirmation\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Layout_VerifiedUser_HidesBanner()
    {
        using var browser = await ClientAppFactory.CreateSignedInBrowserAsync(factory, emailVerified: true);

        var html = await browser.GetStringAsync(new Uri("/Privacy", UriKind.Relative), CancellationToken);

        Assert.DoesNotContain(BannerText, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ResendConfirmation_Anonymous_RedirectsToLogin()
    {
        using var client = factory.CreateBrowserClient();

        var response = await client.PostAsync(
            new Uri("/Account/ResendConfirmation", UriKind.Relative), new FormUrlEncodedContent([]), CancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login", response.Headers.Location?.PathAndQuery, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ResendConfirmation_SignedIn_RedirectsBackWithStatusMessage()
    {
        var auth = new FakeAuthServiceClient();
        await using var host = factory.WithAuthService(auth);
        using var browser = await ClientAppFactory.CreateSignedInBrowserAsync(host, emailVerified: false);

        var response = await PostResendAsync(browser, returnUrl: "/Privacy");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Privacy", response.Headers.Location?.OriginalString);
        Assert.Equal(1, auth.ResendEmailConfirmationCalls);
        var next = await browser.GetStringAsync(new Uri("/Privacy", UriKind.Relative), CancellationToken);
        Assert.Contains("If your address is not confirmed yet, we sent a new confirmation e-mail.", next, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ResendConfirmation_AbsoluteReturnUrl_RedirectsHome()
    {
        await using var host = factory.WithAuthService(new FakeAuthServiceClient());
        using var browser = await ClientAppFactory.CreateSignedInBrowserAsync(host, emailVerified: false);

        var response = await PostResendAsync(browser, returnUrl: "https://evil.example/");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.Headers.Location?.OriginalString);
    }

    private static Uri ConfirmLink(string userId, string token) =>
        new($"/Account/ConfirmEmail?userId={userId}&token={token}", UriKind.Relative);

    /// <summary>Opens the link from the e-mail and presses the button, like a person (not a link scanner) would.</summary>
    private static async Task<HttpResponseMessage> ConfirmAsync(HttpClient browser, string userId, string token)
    {
        var page = await browser.GetStringAsync(ConfirmLink(userId, token), CancellationToken);
        var antiforgery = AntiforgeryTokenPattern().Match(page).Groups[1].Value;

        return await browser.PostAsync(
            new Uri("/Account/ConfirmEmail", UriKind.Relative),
            new FormUrlEncodedContent([new("__RequestVerificationToken", antiforgery), new("userId", userId), new("token", token)]),
            CancellationToken);
    }

    /// <summary>Submits the banner's form like a browser: antiforgery token from the page, cookie from the jar.</summary>
    private static async Task<HttpResponseMessage> PostResendAsync(HttpClient browser, string returnUrl)
    {
        var page = await browser.GetStringAsync(new Uri("/Privacy", UriKind.Relative), CancellationToken);
        var antiforgery = AntiforgeryTokenPattern().Match(page).Groups[1].Value;

        return await browser.PostAsync(
            new Uri("/Account/ResendConfirmation", UriKind.Relative),
            new FormUrlEncodedContent([new("__RequestVerificationToken", antiforgery), new("returnUrl", returnUrl)]),
            CancellationToken);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();
}
