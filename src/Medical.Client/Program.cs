using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using Medical.Client.Authentication;
using Medical.Client.Backend;
using Medical.Client.Configuration;
using Medical.Client.Errors;
using Medical.Client.Formatting;
using Medical.Client.Observability;
using Medical.Client.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting Medical.Client");

    var builder = WebApplication.CreateBuilder(args);

    builder.Logging.ClearProviders();
    builder.Services.AddSerilog(
        (services, configuration) => configuration.ReadFrom.Configuration(builder.Configuration).ReadFrom.Services(services),
        preserveStaticLogger: true,
        writeToProviders: true);

    builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(30));
    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddOptions<ClinicOptions>().BindConfiguration(ClinicOptions.SectionName).ValidateOnStart();
    builder.Services.AddSingleton<IValidateOptions<ClinicOptions>, ClinicOptionsValidator>();
    builder.Services.AddSingleton<ClinicClock>();

    builder.Services.AddRazorPages(options =>
        {
            options.Conventions.AuthorizeFolder("/");
            options.Conventions.AllowAnonymousToPage("/Index");
            options.Conventions.AllowAnonymousToPage("/Privacy");
            options.Conventions.AllowAnonymousToPage("/Error");
            options.Conventions.AllowAnonymousToPage("/StatusCode");
            options.Conventions.AllowAnonymousToPage("/Account/Login");
            options.Conventions.AllowAnonymousToPage("/Account/Register");
            options.Conventions.AllowAnonymousToPage("/Account/Logout");
            options.Conventions.AllowAnonymousToPage("/Account/AccessDenied");
            options.Conventions.AllowAnonymousToPage("/Account/ConfirmEmail");
            options.Conventions.AuthorizeFolder("/Schedule", Policies.Doctor);
            options.Conventions.AuthorizeFolder("/Patients", Policies.DoctorOrAdministrator);
            options.Conventions.AuthorizePage("/MedicalRecords/Create", Policies.Doctor);
        })
        .AddMvcOptions(options => options.Filters.Add<RpcExceptionPageFilter>());

    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.Cookie.Name = "__Host-Medical";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";
            // The ticket expires together with the access token it carries (see AccessTokenSignIn).
            options.SlidingExpiration = false;
        });
    builder.Services.AddAuthorizationBuilder()
        .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
        .AddPolicy(Policies.Doctor, policy => policy.RequireRole(Roles.Doctor))
        .AddPolicy(Policies.DoctorOrAdministrator, policy => policy.RequireRole(Roles.Doctor, Roles.Administrator));
    builder.Services.AddAntiforgery(options =>
    {
        options.Cookie.Name = "__Host-Medical-Xsrf";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });

    // Keys protect the session cookie: persist them (a volume in Docker) so a restart does not sign everybody out,
    // and encrypt them at rest with the site's certificate when one is configured.
    var dataProtection = builder.Services.AddDataProtection().SetApplicationName("Medical.Client");
    if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
    {
        dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        if (builder.Configuration["Kestrel:Certificates:Default:Path"] is { Length: > 0 } certificatePath)
        {
            dataProtection.ProtectKeysWithCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                certificatePath, builder.Configuration["Kestrel:Certificates:Default:Password"]));
        }
    }

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddBackendClients();
    builder.Services.AddHealthChecks().AddCheck<BackendHealthCheck>("backend", tags: ["ready"]);
    builder.Services.AddObservability(builder.Configuration, builder.Environment);

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error");
        app.UseHsts();
    }

    var culture = app.Services.GetRequiredService<ClinicClock>().Culture.Name;
    app.UseRequestLocalization(options => options.SetDefaultCulture(culture).AddSupportedCultures(culture).AddSupportedUICultures(culture));
    app.UseStatusCodePagesWithReExecute("/StatusCode/{0}");
    app.UseSecurityHeaders();
    app.UseSerilogRequestLogging(options => options.GetLevel = (context, _, exception) =>
        exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError ? LogEventLevel.Error
        : context.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Verbose
        : LogEventLevel.Information);

    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapStaticAssets().AllowAnonymous();
    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous().OnManagementPort(app.Configuration);
    app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") })
        .AllowAnonymous().OnManagementPort(app.Configuration);
    app.MapRazorPages().WithStaticAssets();

    await app.RunAsync();
    return 0;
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
