using Google.Protobuf.WellKnownTypes;
using Google.Rpc;
using Grpc.Core;
using Medical.Client.Errors;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Medical.Client.Tests.Errors;

public sealed class RpcErrorExtensionsTests
{
    [Theory]
    [InlineData("date_of_birth", "Input.DateOfBirth")]
    [InlineData("slot_duration_minutes", "Input.SlotDurationMinutes")]
    [InlineData("lab_results[0].test_name", "Input.LabResults[0].TestName")]
    [InlineData("email", "Input.Email")]
    public void ToModelKey_ProtoFieldPath_BecomesTheInputPropertyPath(string field, string expected)
    {
        var key = RpcErrorExtensions.ToModelKey("Input", field);

        Assert.Equal(expected, key);
    }

    [Fact]
    public void AddRpcErrors_FieldViolations_AreAttachedToTheirFields()
    {
        var modelState = new ModelStateDictionary();
        var exception = InvalidArgument(("gender", "Must be specified."), ("phone", "The phone is required."));

        modelState.AddRpcErrors(exception);

        Assert.Equal("Must be specified.", Assert.Single(modelState["Input.Gender"]!.Errors).ErrorMessage);
        Assert.Equal("The phone is required.", Assert.Single(modelState["Input.Phone"]!.Errors).ErrorMessage);
    }

    [Fact]
    public void AddRpcErrors_RuleViolationWithoutFields_GoesToTheSummary()
    {
        var modelState = new ModelStateDictionary();
        var exception = new RpcException(new Grpc.Core.Status(StatusCode.FailedPrecondition, "The time slot has already started."));

        modelState.AddRpcErrors(exception);

        Assert.Equal("The time slot has already started.", Assert.Single(modelState[string.Empty]!.Errors).ErrorMessage);
    }

    [Theory]
    [InlineData(StatusCode.ResourceExhausted, "Too many attempts")]
    [InlineData(StatusCode.Aborted, "changed this data")]
    [InlineData(StatusCode.Unavailable, "temporarily unavailable")]
    public void UserMessage_TransportConditions_AreExplainedInPlainWords(StatusCode statusCode, string expected)
    {
        var exception = new RpcException(new Grpc.Core.Status(statusCode, "internal detail"));

        var message = exception.UserMessage();

        Assert.Contains(expected, message, StringComparison.Ordinal);
        Assert.DoesNotContain("internal detail", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(StatusCode.InvalidArgument, true)]
    [InlineData(StatusCode.FailedPrecondition, true)]
    [InlineData(StatusCode.AlreadyExists, true)]
    [InlineData(StatusCode.NotFound, false)]
    [InlineData(StatusCode.Internal, false)]
    public void IsUserCorrectable_StatusCode_SeparatesInputErrorsFromFailures(StatusCode statusCode, bool expected)
    {
        var exception = new RpcException(new Grpc.Core.Status(statusCode, string.Empty));

        Assert.Equal(expected, exception.IsUserCorrectable());
    }

    private static RpcException InvalidArgument(params (string Field, string Description)[] violations)
    {
        var badRequest = new BadRequest();
        badRequest.FieldViolations.AddRange(violations.Select(v => new BadRequest.Types.FieldViolation { Field = v.Field, Description = v.Description }));
        return new Google.Rpc.Status
        {
            Code = (int)StatusCode.InvalidArgument,
            Message = "One or more fields are invalid.",
            Details = { Any.Pack(badRequest) }
        }.ToRpcException();
    }
}
