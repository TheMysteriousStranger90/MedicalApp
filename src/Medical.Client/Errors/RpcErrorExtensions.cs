using System.Text;
using Google.Rpc;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Medical.Client.Errors;

/// <summary>Turns expected gRPC failures into messages the user can act on, next to the right form field.</summary>
public static class RpcErrorExtensions
{
    /// <summary>Failures caused by the input or the current state, which the page shows instead of an error page.</summary>
    public static bool IsUserCorrectable(this RpcException exception) =>
        exception?.StatusCode is StatusCode.InvalidArgument or StatusCode.FailedPrecondition or StatusCode.AlreadyExists
            or StatusCode.Aborted or StatusCode.ResourceExhausted;

    /// <summary>Field violations go to their input field ("date_of_birth" → "Input.DateOfBirth"), anything else to the summary.</summary>
    public static void AddRpcErrors(this ModelStateDictionary modelState, RpcException exception, string prefix = "Input")
    {
        ArgumentNullException.ThrowIfNull(modelState);
        ArgumentNullException.ThrowIfNull(exception);

        var violations = exception.GetRpcStatus()?.GetDetail<BadRequest>()?.FieldViolations;
        if (violations is not { Count: > 0 })
        {
            modelState.AddModelError(string.Empty, exception.UserMessage());
            return;
        }

        foreach (var violation in violations)
        {
            modelState.AddModelError(ToModelKey(prefix, violation.Field), violation.Description);
        }
    }

    /// <summary>
    /// The service puts a user-facing sentence into the status of expected failures; unexpected ones carry a generic text.
    /// </summary>
    public static string UserMessage(this RpcException exception) => exception?.StatusCode switch
    {
        StatusCode.ResourceExhausted => "Too many attempts. Please wait a minute and try again.",
        StatusCode.Aborted => "Someone else changed this data in the meantime. Reload the page and try again.",
        StatusCode.Unavailable or StatusCode.DeadlineExceeded => "The service is temporarily unavailable. Please try again shortly.",
        _ when string.IsNullOrWhiteSpace(exception?.Status.Detail) => "The request could not be completed.",
        _ => exception!.Status.Detail
    };

    /// <summary>"lab_results[0].test_name" with prefix "Input" becomes "Input.LabResults[0].TestName".</summary>
    public static string ToModelKey(string prefix, string protoFieldPath)
    {
        ArgumentNullException.ThrowIfNull(protoFieldPath);

        var key = new StringBuilder(prefix);
        foreach (var segment in protoFieldPath.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (key.Length > 0)
            {
                key.Append('.');
            }

            var upperNext = true;
            foreach (var character in segment)
            {
                if (character == '_')
                {
                    upperNext = true;
                    continue;
                }

                key.Append(upperNext ? char.ToUpperInvariant(character) : character);
                upperNext = false;
            }
        }

        return key.ToString();
    }
}
