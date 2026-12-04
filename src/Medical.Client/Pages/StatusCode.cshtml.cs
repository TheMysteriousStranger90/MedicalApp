using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Pages;

[IgnoreAntiforgeryToken]
public sealed class StatusCodeModel : PageModel
{
    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public void OnGet(int code) => (Title, Description) = code switch
    {
        StatusCodes.Status403Forbidden => ("Access denied", "You do not have permission to open this page."),
        StatusCodes.Status404NotFound => ("Not found", "The page or record does not exist, or it is not available to you."),
        StatusCodes.Status503ServiceUnavailable => ("Service unavailable", "The service is temporarily unavailable. Please try again shortly."),
        _ => ("Something went wrong", "The request could not be completed.")
    };
}
