using Medical.Application.Abstractions.Identity;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Features.Appointments;
using Medical.Application.Features.Doctors;
using Medical.Application.Features.MedicalRecords;
using Medical.Application.Features.Notifications.Appointments;
using Medical.Application.Features.Patients;
using Medical.Application.Features.Schedules;
using Medical.Infrastructure.Identity;
using Medical.Infrastructure.Notifications;
using Medical.Infrastructure.Outbox;
using Medical.Infrastructure.Persistence;
using Medical.Infrastructure.Persistence.Queries;
using Medical.Infrastructure.Persistence.Repositories;
using Medical.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Medical.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddOptions<DatabaseOptions>().BindConfiguration(DatabaseOptions.SectionName);

        // Resolved per context so test hosts can override the connection string.
        services.AddDbContextPool<MedicalDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        });

        services.AddIdentityCore<ApplicationUser>(identity =>
            {
                identity.User.RequireUniqueEmail = true;
                identity.Password.RequiredLength = 8;
                identity.Password.RequireDigit = true;
                identity.Password.RequireLowercase = true;
                identity.Password.RequireUppercase = true;
                identity.Password.RequireNonAlphanumeric = true;
                identity.Lockout.AllowedForNewUsers = true;
                identity.Lockout.MaxFailedAccessAttempts = 5;
                identity.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<MedicalDbContext>()
            .AddDefaultTokenProviders();

        // E-mail confirmation links stay valid for a day.
        services.Configure<DataProtectionTokenProviderOptions>(tokens => tokens.TokenLifespan = TimeSpan.FromHours(24));

        // Identity tokens are protected with these keys. They live in the database, so tokens survive restarts and
        // work on every instance; the fixed application name keeps them readable when the content root changes. The host
        // encrypts them with its certificate when one is configured.
        services.AddDataProtection()
            .SetApplicationName("Medical.GrpcService")
            .PersistKeysToDbContext<MedicalDbContext>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IDoctorRepository, DoctorRepository>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IScheduleRepository, ScheduleRepository>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<IMedicalRecordRepository, MedicalRecordRepository>();

        services.AddScoped<IDoctorQueries, DoctorQueries>();
        services.AddScoped<IPatientQueries, PatientQueries>();
        services.AddScoped<IScheduleQueries, ScheduleQueries>();
        services.AddScoped<IAppointmentQueries, AppointmentQueries>();
        services.AddScoped<IMedicalRecordQueries, MedicalRecordQueries>();
        services.AddScoped<INotificationQueries, NotificationQueries>();

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        services.AddOutbox();
        services.AddEmail();

        services.AddScoped<DatabaseInitializer>();
        services.AddScoped<DemoDataSeeder>();

        return services;
    }
}
