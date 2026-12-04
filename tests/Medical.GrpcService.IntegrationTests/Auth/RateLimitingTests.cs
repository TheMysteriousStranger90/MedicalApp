using Grpc.Core;
using Medical.Contracts.V1;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace Medical.GrpcService.IntegrationTests.Auth;

public sealed class RateLimitingTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task Login_MoreAttemptsThanTheLimit_ReturnsResourceExhaustedWithRetryAfter()
    {
        await using var limitedHost = factory.WithWebHostBuilder(builder => builder.UseSetting("RateLimiting:AuthPermitLimit", "2"));
        var client = new AuthService.AuthServiceClient(MedicalApiFactory.CreateInvoker(limitedHost));
        var request = new LoginRequest { Email = "nobody@tests.example", Password = "Whatever123!" };
        var ct = TestContext.Current.CancellationToken;
        for (var attempt = 0; attempt < 2; attempt++)
        {
            await Assert.ThrowsAsync<RpcException>(() => client.LoginAsync(request, cancellationToken: ct).ResponseAsync);
        }

        var exception = await Assert.ThrowsAsync<RpcException>(() => client.LoginAsync(request, cancellationToken: ct).ResponseAsync);

        Assert.Equal(StatusCode.ResourceExhausted, exception.StatusCode);
        Assert.Equal("rate-limited", exception.GetRpcStatus()?.GetDetail<Google.Rpc.ErrorInfo>()?.Reason);
        Assert.NotNull(exception.Trailers.GetValue("retry-after"));
    }
}
