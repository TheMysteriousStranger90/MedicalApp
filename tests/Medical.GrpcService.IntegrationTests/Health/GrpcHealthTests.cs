using Grpc.Health.V1;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using HealthClient = Grpc.Health.V1.Health.HealthClient;

namespace Medical.GrpcService.IntegrationTests.Health;

public sealed class GrpcHealthTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task Check_DatabaseReachable_ReturnsServingWithoutAToken()
    {
        var client = new HealthClient(factory.CreateInvoker());

        var response = await client.CheckAsync(new HealthCheckRequest(), cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(HealthCheckResponse.Types.ServingStatus.Serving, response.Status);
    }
}
