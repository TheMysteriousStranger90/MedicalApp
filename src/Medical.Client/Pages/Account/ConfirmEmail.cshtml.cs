using System.Security.Claims;
using Grpc.Core;
using Medical.Client.Authentication;
using Medical.Client.Errors;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc.RazorPages;
using GrpcStatusCode = Grpc.Core.StatusCode;

namespace Medical.Client.Pages.Account;

/// <summary>
/// The target of the link in the confirmation e-mail; works without signing in. Opening the link (GET) only shows a
/// button: mail scanners that prefetch links must not confirm an address nobody owns. Pressing it (POST, antiforgery)
/// confirms. The token is passed on to the service and never logged or put into another link.
/// </summary>
public sealed class ConfirmEmailModel(AuthService.AuthServiceClient auth) : PageModel
{
    public const string InvalidLinkMessage = "This confirmation link is invalid or has expired.";

    public string? UserId { get; private set; }

    public string? Token { get; private set; }

    /// <summary>The link carried a user id and a token: the page offers the confirm button.</summary>
    public bool CanConfirm { get; private set; }

    public bool Confirmed { get; private set; }

    public string? ErrorMessage { get; private set; }

    public void OnGet(string? userId, string? token)
    {
        HideBanner();
        if (!Accept(userId, token))
        {
            ErrorMessage = InvalidLinkMessage;
            return;
        }

        CanConfirm = true;
    }

    public async Task OnPostAsync(string? userId, string? token)
    {
        HideBanner();
        if (!Accept(userId, token))
        {
            ErrorMessage = InvalidLinkMessage;
            return;
        }

        try
        {
            await auth.ConfirmEmailAsync(new ConfirmEmailRequest { UserId = userId, Token = token });
            Confirmed = true;
            if (User.FindFirstValue(ClientClaimTypes.UserId) == userId)
            {
                await HttpContext.MarkEmailVerifiedAsync();
            }
        }
        catch (RpcException exception) when (exception.IsUserCorrectable())
        {
            ErrorMessage = exception.StatusCode == GrpcStatusCode.InvalidArgument ? InvalidLinkMessage : exception.UserMessage();
        }
    }

    private bool Accept(string? userId, string? token)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
        {
            return false;
        }

        UserId = userId;
        Token = token;
        return true;
    }

    // The layout's banner would offer the same action as this page.
    private void HideBanner() => ViewData["HideEmailConfirmationBanner"] = true;
}
