namespace Medical.Client.Security;

internal static class ManagementEndpointExtensions
{
    /// <summary>Keeps probes on the internal management endpoint ("Management:RequireHost"); empty means no restriction (tests).</summary>
    public static TBuilder OnManagementPort<TBuilder>(this TBuilder builder, IConfiguration configuration)
        where TBuilder : IEndpointConventionBuilder
    {
        var hosts = configuration["Management:RequireHost"];
        return string.IsNullOrWhiteSpace(hosts)
            ? builder
            : builder.RequireHost(hosts.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
