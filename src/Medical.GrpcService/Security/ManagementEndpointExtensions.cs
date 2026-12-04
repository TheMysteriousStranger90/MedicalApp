namespace Medical.GrpcService.Security;

internal static class ManagementEndpointExtensions
{
    /// <summary>
    /// Keeps probes and metrics on the internal management endpoint ("Management:RequireHost", for example "*:8080"),
    /// so they are not reachable on the public gRPC port. Empty means no restriction (tests).
    /// </summary>
    public static TBuilder OnManagementPort<TBuilder>(this TBuilder builder, IConfiguration configuration)
        where TBuilder : IEndpointConventionBuilder
    {
        var hosts = configuration["Management:RequireHost"];
        return string.IsNullOrWhiteSpace(hosts)
            ? builder
            : builder.RequireHost(hosts.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
