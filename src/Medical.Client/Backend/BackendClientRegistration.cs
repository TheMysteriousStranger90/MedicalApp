using System.Security.Cryptography.X509Certificates;
using Grpc.Core;
using Grpc.Health.V1;
using Grpc.Net.Client.Configuration;
using Grpc.Net.ClientFactory;
using Medical.Client.Authentication;
using Medical.Client.Configuration;
using Medical.Contracts.V1;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Medical.Client.Backend;

internal static class BackendClientRegistration
{
    public static IServiceCollection AddBackendClients(this IServiceCollection services)
    {
        services.AddOptions<BackendOptions>().BindConfiguration(BackendOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IValidateOptions<BackendOptions>, BackendOptionsValidator>();
        services.AddTransient<CallDefaultsInterceptor>();

        // Sign-in and registration are anonymous; ResendEmailConfirmation needs the signed-in user's token.
        AddClient<AuthService.AuthServiceClient>(services, sendAccessToken: true);
        AddClient<Health.HealthClient>(services, sendAccessToken: false);
        AddClient<DoctorService.DoctorServiceClient>(services, sendAccessToken: true);
        AddClient<ScheduleService.ScheduleServiceClient>(services, sendAccessToken: true);
        AddClient<AppointmentService.AppointmentServiceClient>(services, sendAccessToken: true);
        AddClient<PatientService.PatientServiceClient>(services, sendAccessToken: true);
        AddClient<MedicalRecordService.MedicalRecordServiceClient>(services, sendAccessToken: true);
        return services;
    }

    private static void AddClient<TClient>(IServiceCollection services, bool sendAccessToken)
        where TClient : class
    {
        var builder = services
            .AddGrpcClient<TClient>((provider, factory) =>
                factory.Address = provider.GetRequiredService<IOptions<BackendOptions>>().Value.Address)
            .ConfigurePrimaryHttpMessageHandler(provider => CreateHandler(provider.GetRequiredService<IOptions<BackendOptions>>().Value))
            .ConfigureChannel(channel => channel.ServiceConfig = RetryReads)
            .AddInterceptor<CallDefaultsInterceptor>(InterceptorScope.Client);

        if (sendAccessToken)
        {
            builder.AddCallCredentials(AttachAccessTokenAsync);
        }
    }

    private static async Task AttachAccessTokenAsync(AuthInterceptorContext context, Metadata metadata, IServiceProvider provider)
    {
        var httpContext = provider.GetRequiredService<IHttpContextAccessor>().HttpContext;
        var token = httpContext is null ? null : await httpContext.GetTokenAsync(ClientClaimTypes.AccessTokenName);
        if (!string.IsNullOrEmpty(token))
        {
            metadata.Add("Authorization", $"Bearer {token}");
        }
    }

    private static SocketsHttpHandler CreateHandler(BackendOptions options)
    {
        var handler = new SocketsHttpHandler
        {
            // Recycle connections so DNS changes (a recreated container) are picked up.
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            ConnectTimeout = TimeSpan.FromSeconds(10),
            KeepAlivePingDelay = TimeSpan.FromSeconds(60),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(30),
            KeepAlivePingPolicy = HttpKeepAlivePingPolicy.WithActiveRequests,
            EnableMultipleHttp2Connections = true
        };

        if (!string.IsNullOrEmpty(options.CaCertificatePath))
        {
            // Trust exactly our CA for the backend (Docker); host name validation still applies.
            handler.SslOptions.CertificateChainPolicy = new X509ChainPolicy
            {
                TrustMode = X509ChainTrustMode.CustomRootTrust,
                CustomTrustStore = { X509CertificateLoader.LoadCertificateFromFile(options.CaCertificatePath) },
                RevocationMode = X509RevocationMode.NoCheck
            };
        }

        return handler;
    }

    /// <summary>Only idempotent reads are retried, and only when the backend was unavailable; throttling stops retry storms.</summary>
    private static readonly ServiceConfig RetryReads = new()
    {
        MethodConfigs =
        {
            new MethodConfig
            {
                Names =
                {
                    Read(DoctorService.Descriptor.FullName, "ListDoctors"),
                    Read(DoctorService.Descriptor.FullName, "GetDoctor"),
                    Read(DoctorService.Descriptor.FullName, "ListAvailableDoctors"),
                    Read(ScheduleService.Descriptor.FullName, "GetSchedule"),
                    Read(ScheduleService.Descriptor.FullName, "ListSchedules"),
                    Read(ScheduleService.Descriptor.FullName, "ListAvailableTimeSlots"),
                    Read(AppointmentService.Descriptor.FullName, "GetAppointment"),
                    Read(AppointmentService.Descriptor.FullName, "ListAppointments"),
                    Read(PatientService.Descriptor.FullName, "GetPatient"),
                    Read(PatientService.Descriptor.FullName, "ListPatients"),
                    Read(MedicalRecordService.Descriptor.FullName, "GetMedicalRecord"),
                    Read(MedicalRecordService.Descriptor.FullName, "ListMedicalRecords"),
                    Read(Health.Descriptor.FullName, "Check")
                },
                RetryPolicy = new RetryPolicy
                {
                    MaxAttempts = 3,
                    InitialBackoff = TimeSpan.FromMilliseconds(200),
                    MaxBackoff = TimeSpan.FromSeconds(2),
                    BackoffMultiplier = 2,
                    RetryableStatusCodes = { StatusCode.Unavailable }
                }
            }
        },
        RetryThrottling = new RetryThrottlingPolicy { MaxTokens = 10, TokenRatio = 0.1 }
    };

    private static MethodName Read(string service, string method) => new() { Service = service, Method = method };
}
