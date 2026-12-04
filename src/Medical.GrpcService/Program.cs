using Medical.Application;
using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.GrpcService.Authentication;
using Medical.GrpcService.Extensions;
using Medical.GrpcService.Grpc;
using Medical.GrpcService.Grpc.Services;
using Medical.Infrastructure;
using Medical.Infrastructure.Persistence;
using Medical.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Server.Kestrel.Core;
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

    builder.Host.UseSerilog((context, services, configuration) =>
        configuration.ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext());

    builder.WebHost.ConfigureKestrel((context, options) =>
    {
        options.Limits.Http2.MaxStreamsPerConnection = 100;

        var certificatePath = context.Configuration["Kestrel:Certificates:Default:Path"];
        var certificatePassword = context.Configuration["Kestrel:Certificates:Default:Password"];

        if (context.HostingEnvironment.IsDevelopment())
        {
            // ListenAnyIP keeps the service reachable from sibling containers in Docker.
            options.ListenAnyIP(7084, listen =>
            {
                listen.Protocols = HttpProtocols.Http2;
                if (!string.IsNullOrEmpty(certificatePath) && File.Exists(certificatePath))
                {
                    listen.UseHttps(certificatePath, certificatePassword);
                }
                else
                {
                    listen.UseHttps();
                }
            });
            options.ListenAnyIP(5006, listen => listen.Protocols = HttpProtocols.Http1);
        }
        else
        {
            if (string.IsNullOrEmpty(certificatePath) || string.IsNullOrEmpty(certificatePassword))
            {
                throw new InvalidOperationException(
                    "Kestrel:Certificates:Default:Path and :Password must be configured outside Development.");
            }

            options.ListenAnyIP(7084, listen =>
            {
                listen.Protocols = HttpProtocols.Http2;
                listen.UseHttps(certificatePath, certificatePassword);
            });

            // Plain HTTP/1.1 for health probes and metrics scraping inside the cluster.
            options.ListenAnyIP(8080, listen => listen.Protocols = HttpProtocols.Http1);
        }
    });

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

    builder.Services.AddHealthChecks().AddDbContextCheck<MedicalDbContext>(tags: ["ready", "db"]);

    builder.Services.AddGrpc(options =>
    {
        options.EnableDetailedErrors = builder.Environment.IsDevelopment();
        options.Interceptors.Add<ExceptionInterceptor>();
    });

    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddGrpcReflection();
    }

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowGrpcWeb", policy =>
        {
            policy.AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader()
                .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding");
        });
    });

    builder.Services.AddOpenTelemetryObservability(builder.Configuration);

    var app = builder.Build();

    await using (var scope = app.Services.CreateAsyncScope())
    {
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(app.Lifetime.ApplicationStopping);
    }

    app.UseRouting();
    app.UseCors("AllowGrpcWeb");
    app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapPrometheusScrapingEndpoint().AllowAnonymous();

    app.MapGrpcService<AuthGrpcService>();
    app.MapGrpcService<DoctorGrpcService>();
    app.MapGrpcService<ScheduleGrpcService>();
    app.MapGrpcService<AppointmentGrpcService>();
    app.MapGrpcService<PatientGrpcService>();
    app.MapGrpcService<MedicalRecordGrpcService>();

    if (app.Environment.IsDevelopment())
    {
        app.MapGrpcReflectionService().AllowAnonymous();
    }

    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
    app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();
    app.MapHealthChecks("/health").AllowAnonymous();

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
