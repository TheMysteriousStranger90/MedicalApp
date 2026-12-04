using Google.Rpc;
using Grpc.Core;

namespace Medical.GrpcService.IntegrationTests.Infrastructure;

internal static class RpcAssert
{
    /// <summary>Asserts the status code and the stable error code carried in google.rpc.ErrorInfo.</summary>
    public static async Task<Google.Rpc.Status> FailsWithAsync(Func<Task> call, StatusCode statusCode, string? errorCode = null)
    {
        var exception = await Assert.ThrowsAsync<RpcException>(call);
        Assert.Equal(statusCode, exception.StatusCode);

        var status = exception.GetRpcStatus();
        if (errorCode is not null)
        {
            Assert.NotNull(status);
            Assert.Equal(errorCode, status.GetDetail<ErrorInfo>()?.Reason);
        }

        return status ?? new Google.Rpc.Status();
    }
}
