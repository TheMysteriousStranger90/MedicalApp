using System.Text.RegularExpressions;
using Google.Protobuf.WellKnownTypes;
using Google.Rpc;
using Grpc.Core;
using Medical.Application.Common;
using Medical.Domain.Common;

namespace Medical.GrpcService.Grpc;

/// <summary>
/// Turns expected failures into gRPC statuses with the rich error model: <see cref="ErrorInfo"/> carries the stable
/// <c>area.reason</c> code and <see cref="BadRequest"/> lists invalid fields by their proto names.
/// </summary>
internal static partial class ErrorMapping
{
    public const string ErrorDomain = "medical.v1";

    public static T Unwrap<T>(this Result<T> result) => result.IsSuccess ? result.Value : throw result.Error.ToRpcException();

    public static void Unwrap(this Result result)
    {
        if (result.IsFailure)
        {
            throw result.Error.ToRpcException();
        }
    }

    public static RpcException ToRpcException(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        var status = new Google.Rpc.Status
        {
            Code = (int)ToStatusCode(error),
            Message = error.Description,
            Details = { Any.Pack(new ErrorInfo { Reason = error.Code, Domain = ErrorDomain }) }
        };

        if (error is ValidationError validation)
        {
            var badRequest = new BadRequest();
            badRequest.FieldViolations.AddRange(validation.Violations.Select(violation => new BadRequest.Types.FieldViolation
            {
                Field = ToProtoFieldPath(violation.Field),
                Description = violation.Description
            }));
            status.Details.Add(Any.Pack(badRequest));
        }

        return status.ToRpcException();
    }

    public static RpcException InvalidArgument(string field, string description) =>
        new ValidationError([new FieldViolation(field, description)]).ToRpcException();

    private static StatusCode ToStatusCode(Error error) => error.Type switch
    {
        ErrorType.Validation => StatusCode.InvalidArgument,
        ErrorType.NotFound => StatusCode.NotFound,
        ErrorType.Conflict when error == ApplicationErrors.ConcurrencyConflict => StatusCode.Aborted,
        ErrorType.Conflict => StatusCode.AlreadyExists,
        ErrorType.RuleViolation => StatusCode.FailedPrecondition,
        ErrorType.Forbidden => StatusCode.PermissionDenied,
        ErrorType.Unauthorized => StatusCode.Unauthenticated,
        _ => StatusCode.Internal
    };

    /// <summary>"LabResults[0].TestName" becomes "lab_results[0].test_name".</summary>
    private static string ToProtoFieldPath(string path) => UpperCaseBoundary().Replace(path, "$1_$2").ToLowerInvariant();

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex UpperCaseBoundary();
}
