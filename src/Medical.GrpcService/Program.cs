using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using Grpc.AspNetCore.HealthChecks;
using Medical.Application;
using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.GrpcService.Authentication;
using Medical.GrpcService.Extensions;
using Medical.GrpcService.Grpc;
using Medical.GrpcService.Grpc.Services;
using Medical.GrpcService.Security;
using Medical.Infrastructure;
using Medical.Infrastructure.Outbox;
using Medical.Infrastructure.Persistence;
using Medical.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting Medical.GrpcService");

    var builder = WebApplication.CreateBuilder(args);

    // Serilog renders the logs and forwards them to the OpenTelemetry logger provider (writeToProviders), which is the
    // only other provider. preserveStaticLogger keeps the bootstrap logger unfrozen, so tests can start several hosts.
    builder.Logging.ClearProviders();
    builder.Services.AddSerilog(
        (services, configuration) => configuration.ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services),
        preserveStaticLogger: true,
        writeToProviders: true);

    // Endpoints, protocols, certificates and limits come from the "Kestrel" configuration section.

    builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(30));

    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddOptions<ClinicOptions>().BindConfiguration(ClinicOptions.SectionName).ValidateOnStart();
    builder.Services.AddOptions<NotificationOptions>().BindConfiguration(NotificationOptions.SectionName).ValidateOnStart();
    builder.Services.AddApplication(builder.Configuration["MediatR:LicenseKey"]);
    builder.Services.AddInfrastructure();

    // Infrastructure keeps the Data Protection keys (they protect e-mail confirmation tokens) in the database. Encrypt
    // them at rest with the server certificate when one is configured (Docker), so backups and exports of the database
    // do not carry usable keys. Without it (local development, tests) they stay in plain text and a warning is logged.
    // Changing the certificate makes older keys unreadable: only confirmation links from the last 24 hours break.
    if (builder.Configuration["Kestrel:Certificates:Default:Path"] is { Length: > 0 } certificatePath)
    {
        builder.Services.AddDataProtection().ProtectKeysWithCertificate(X509CertificateLoader.LoadPkcs12FromFile(
            certificatePath, builder.Configuration["Kestrel:Certificates:Default:Password"]));
    }
    builder.Services.AddOutboxHandlersFrom(typeof(ClinicCalendar).Assembly);

    // Off in tests, which call IOutboxRunner themselves. Several instances may run it side by side (claims are leased).
    if (builder.Configuration.GetValue("Outbox:Enabled", defaultValue: true))
    {
        builder.Services.AddOutboxProcessor();
    }

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
    builder.Services.AddJwtAuthentication();
    builder.Services.AddAuthorizationBuilder()
        .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

    builder.Services.AddMedicalRateLimiting();

    // grpc.health.v1 for gRPC-aware probes and load balancers, plus the HTTP endpoints below.
    builder.Services.AddGrpcHealthChecks().AddDbContextCheck<MedicalDbContext>(tags: ["ready", "db"]);
    builder.Services.Configure<GrpcHealthChecksOptions>(options => options.UseHealthChecksCache = false);

    builder.Services.AddGrpc(options =>
    {
        options.EnableDetailedErrors = builder.Environment.IsDevelopment();
        options.Interceptors.Add<ExceptionInterceptor>();
    });

    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddGrpcReflection();
    }

    builder.Services.AddObservability(builder.Configuration, builder.Environment);

    var app = builder.Build();

    await using (var scope = app.Services.CreateAsyncScope())
    {
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(app.Lifetime.ApplicationStopping);
    }

    app.UseSerilogRequestLogging(options => options.GetLevel = (context, _, exception) =>
        exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError ? LogEventLevel.Error
        : context.Request.Path.StartsWithSegments("/health") || context.Request.Path.StartsWithSegments("/grpc.health.v1.Health") ? LogEventLevel.Verbose
        : LogEventLevel.Information);

    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

    app.MapGrpcService<AuthGrpcService>().RequireRateLimiting(RateLimitPolicies.Auth);
    app.MapGrpcService<DoctorGrpcService>();
    app.MapGrpcService<ScheduleGrpcService>();
    app.MapGrpcService<AppointmentGrpcService>();
    app.MapGrpcService<PatientGrpcService>();
    app.MapGrpcService<MedicalRecordGrpcService>();

    if (app.Environment.IsDevelopment())
    {
        app.MapGrpcReflectionService().AllowAnonymous();
    }

    app.MapGrpcHealthChecksService().AllowAnonymous().DisableRateLimiting();

    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
        .AllowAnonymous().DisableRateLimiting().OnManagementPort(app.Configuration);
    app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") })
        .AllowAnonymous().DisableRateLimiting().OnManagementPort(app.Configuration);
    app.MapHealthChecks("/health")
        .AllowAnonymous().DisableRateLimiting().OnManagementPort(app.Configuration);

    app.MapGet("/", () => "Communication with gRPC endpoints must be made through a gRPC client.").AllowAnonymous();

    await app.RunAsync();
}
catch (Exception exception) when (exception is not OperationCanceledException and not HostAbortedException)
{
    Log.Fatal(exception, "Application terminated unexpectedly");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}

return 0;
