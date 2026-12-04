using Grpc.Core;
using Medical.Client.Errors;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages.Account;

/// <summary>
/// The banner's "send again" button: POST only (antiforgery-protected), for signed-in users. The service sends the
/// e-mail to the caller's own address and does nothing when it is already confirmed.
/// </summary>
public sealed class ResendConfirmationModel(AuthService.AuthServiceClient auth) : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync(string? returnUrl)
    {
        try
        {
            await auth.ResendEmailConfirmationAsync(new ResendEmailConfirmationRequest());
            TempData["StatusMessage"] = "If your address is not confirmed yet, we sent a new confirmation e-mail.";
        }
        catch (RpcException exception) when (exception.IsUserCorrectable())
        {
            TempData["StatusMessage"] = "Error: " + exception.UserMessage();
        }

        // Only local addresses: anything else would make the form an open redirect.
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/"));
    }
}
