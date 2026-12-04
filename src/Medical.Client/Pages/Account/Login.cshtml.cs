using System.ComponentModel.DataAnnotations;
using Grpc.Core;
using Medical.Client.Authentication;
using Medical.Client.Errors;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using GrpcStatusCode = Grpc.Core.StatusCode;

namespace Medical.Client.Pages.Account;

public sealed class LoginModel(AuthService.AuthServiceClient auth) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true ? LocalRedirect(SafeReturnUrl) : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var response = await auth.LoginAsync(new LoginRequest { Email = Input.Email, Password = Input.Password });
            await HttpContext.SignInAsync(response.AccessToken, Input.Email, Input.RememberMe);
            return LocalRedirect(SafeReturnUrl);
        }
        catch (RpcException exception) when (exception.StatusCode == GrpcStatusCode.Unauthenticated)
        {
            ModelState.AddModelError(string.Empty, "The e-mail or password is incorrect.");
        }
        catch (RpcException exception) when (exception.IsUserCorrectable())
        {
            ModelState.AddRpcErrors(exception);
        }

        return Page();
    }

    /// <summary>Only local addresses: an absolute return URL would make the login page an open redirect.</summary>
    private string SafeReturnUrl => Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : Url.Content("~/");

    public sealed class InputModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Keep me signed in")]
        public bool RememberMe { get; set; }
    }
}
