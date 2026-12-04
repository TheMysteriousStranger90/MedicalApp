using Medical.Application;
using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.GrpcService.Authentication;
using Medical.GrpcService.Extensions;
using Medical.GrpcService.Grpc;
using Medical.GrpcService.Grpc.Services;
using Medical.GrpcService.Security;
using Medical.Infrastructure;
using Medical.Infrastructure.Persistence;
using Medical.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Authorization;
using Grpc.AspNetCore.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting Medical.GrpcService");

    var builder = WebApplication.CreateBuilder(args);

    // preserveStaticLogger: the static bootstrap logger is never frozen, so tests can start more than one host.
    builder.Services.AddSerilog(
        (services, configuration) => configuration.ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext(),
        preserveStaticLogger: true);

    // Endpoints, protocols, certificates and limits come from the "Kestrel" configuration section.

    builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(30));

    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddOptions<ClinicOptions>().BindConfiguration(ClinicOptions.SectionName).ValidateOnStart();
    builder.Services.AddApplication(builder.Configuration["MediatR:LicenseKey"]);
    builder.Services.AddInfrastructure();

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

    builder.Services.AddOpenTelemetryObservability(builder.Configuration);

    var app = builder.Build();

    await using (var scope = app.Services.CreateAsyncScope())
    {
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(app.Lifetime.ApplicationStopping);
    }

    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();

    app.MapPrometheusScrapingEndpoint().AllowAnonymous().DisableRateLimiting().OnManagementPort(app.Configuration);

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
