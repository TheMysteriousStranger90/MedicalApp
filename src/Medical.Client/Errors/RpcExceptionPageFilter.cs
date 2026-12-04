using Grpc.Core;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Medical.Client.Errors;

/// <summary>
/// Handles gRPC failures that no page can fix on its own: an expired session signs out, a forbidden or missing
/// resource becomes 403/404, an unreachable backend becomes 503. Pages handle input errors themselves.
/// </summary>
internal sealed partial class RpcExceptionPageFilter(ILogger<RpcExceptionPageFilter> logger) : IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var executed = await next();
        if (executed.ExceptionHandled || executed.Exception is not RpcException exception)
        {
            return;
        }

        IActionResult? result = exception.StatusCode switch
        {
            StatusCode.Unauthenticated => await SignOutAndRedirectAsync(context.HttpContext),
            StatusCode.PermissionDenied => new ForbidResult(),
            StatusCode.NotFound => new NotFoundResult(),
            StatusCode.Unavailable or StatusCode.DeadlineExceeded or StatusCode.ResourceExhausted
                => new StatusCodeResult(StatusCodes.Status503ServiceUnavailable),
            _ => null
        };

        if (result is null)
        {
            return;
        }

        if (result is StatusCodeResult { StatusCode: StatusCodes.Status503ServiceUnavailable })
        {
            LogBackendUnavailable(logger, exception.StatusCode, context.ActionDescriptor.ViewEnginePath);
        }

        executed.Result = result;
        executed.ExceptionHandled = true;
    }

    private static async Task<IActionResult> SignOutAndRedirectAsync(HttpContext httpContext)
    {
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        var returnUrl = httpContext.Request.Path + httpContext.Request.QueryString;
        return new RedirectToPageResult("/Account/Login", new { returnUrl });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Backend call failed with {StatusCode} on page {Page}")]
    private static partial void LogBackendUnavailable(ILogger logger, StatusCode statusCode, string page);
}
