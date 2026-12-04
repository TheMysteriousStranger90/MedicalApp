using System.ComponentModel.DataAnnotations;

namespace Medical.Client.Configuration;

/// <summary>Bound from the "Backend" section: how to reach Medical.GrpcService.</summary>
public sealed class BackendOptions
{
    public const string SectionName = "Backend";

    /// <summary>HTTPS address of the gRPC service, for example https://grpcservice:7084.</summary>
    [Required]
    public Uri? Address { get; set; }

    /// <summary>PEM or DER file of the CA that signed the service certificate, when it is not publicly trusted (Docker).</summary>
    public string? CaCertificatePath { get; set; }

    /// <summary>Deadline of every call that does not set its own.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:02:00")]
    public TimeSpan CallTimeout { get; set; } = TimeSpan.FromSeconds(15);
}
