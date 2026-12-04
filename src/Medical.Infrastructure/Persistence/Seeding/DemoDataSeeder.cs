using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;
using Medical.Domain.Schedules;
using Medical.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Medical.Infrastructure.Persistence.Seeding;

/// <summary>
/// Demo accounts for development and tests. The passwords are public on purpose;
/// <see cref="DatabaseOptions.SeedDemoData"/> must stay off in every shared or production environment.
/// </summary>
public sealed partial class DemoDataSeeder(
    MedicalDbContext db,
    UserManager<ApplicationUser> userManager,
    ClinicCalendar calendar,
    ILogger<DemoDataSeeder> logger)
{
    public const string AdministratorEmail = "admin@example.com";
    public const string AdministratorPassword = "Admin123!";
    public const string DoctorPassword = "Doctor123!";
    public const string PatientPassword = "Patient123!";

    private static readonly DoctorProfile[] Doctors =
    [
        new("Dr. John Smith", "Cardiology", "MD12345", "Harvard Medical School", "15 years"),
        new("Dr. Sarah Johnson", "Pediatrics", "MD67890", "Yale School of Medicine", "10 years"),
        new("Dr. Michael Brown", "Orthopedics", "MD54321", "Stanford University School of Medicine", "12 years"),
        new("Dr. Emily Davis", "Dermatology", "MD98765", "Johns Hopkins School of Medicine", "8 years"),
        new("Dr. James Wilson", "Neurology", "MD11223", "Mayo Clinic Alix School of Medicine", "20 years"),
        new("Dr. Linda Martinez", "Oncology", "MD33445", "University of California, San Francisco", "18 years"),
        new("Dr. Robert Taylor", "Psychiatry", "MD55667", "Columbia University Vagelos College of Physicians and Surgeons", "14 years"),
        new("Dr. Patricia Anderson", "Endocrinology", "MD77889", "University of Pennsylvania Perelman School of Medicine", "16 years"),
        new("Dr. William Thomas", "Gastroenterology", "MD99001", "Washington University in St. Louis School of Medicine", "13 years"),
        new("Dr. Elizabeth Jackson", "Rheumatology", "MD22334", "University of Chicago Pritzker School of Medicine", "11 years")
    ];

    private static readonly decimal[] Fees = [150m, 120m, 130m, 110m, 200m, 180m, 160m, 170m, 140m, 125m];

    private static readonly PatientDetails[] Patients =
    [
        new("Alice Brown", new DateOnly(1990, 5, 15), Gender.Female, "123-456-7890", "123 Main St", "Bob Brown: 123-555-0123", "A+"),
        new("Mike Wilson", new DateOnly(1985, 8, 22), Gender.Male, "234-567-8901", "456 Oak Ave", "Jane Wilson: 234-555-0123", "O+"),
        new("Sarah Johnson", new DateOnly(1992, 3, 10), Gender.Female, "345-678-9012", "789 Pine St", "John Johnson: 345-555-0123", "B-"),
        new("David Martinez", new DateOnly(1988, 11, 30), Gender.Male, "456-789-0123", "321 Elm St", "Maria Martinez: 456-555-0123", "AB+"),
        new("Emily Chen", new DateOnly(1995, 7, 4), Gender.Female, "567-890-1234", "654 Maple Ave", "William Chen: 567-555-0123", "O-")
    ];

    public static string DoctorEmail(int number) => $"doctor{number}@example.com";

    public static string PatientEmail(int number) => $"patient{number}@example.com";

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (await db.Doctors.AnyAsync(cancellationToken))
        {
            return;
        }

        await CreateAccountAsync(AdministratorEmail, AdministratorPassword, Roles.Administrator);

        for (var index = 0; index < Doctors.Length; index++)
        {
            var userId = await CreateAccountAsync(DoctorEmail(index + 1), DoctorPassword, Roles.Doctor);
            var fee = Money.Create(Fees[index], calendar.Currency).Value;
            var doctor = Doctor.Create(userId, Doctors[index], fee).Value;
            db.Doctors.Add(doctor);
            AddWeeklySchedule(doctor.Id, DayOfWeek.Monday);
            AddWeeklySchedule(doctor.Id, DayOfWeek.Wednesday);
        }

        for (var index = 0; index < Patients.Length; index++)
        {
            var userId = await CreateAccountAsync(PatientEmail(index + 1), PatientPassword, Roles.Patient);
            db.Patients.Add(Patient.Register(userId, Patients[index], calendar.Today).Value);
        }

        await db.SaveChangesAsync(cancellationToken);
        LogSeeded(logger, Doctors.Length, Patients.Length);
    }

    private void AddWeeklySchedule(DoctorId doctorId, DayOfWeek dayOfWeek)
    {
        var hours = DailyTimeWindow.Create(new TimeOnly(9, 0), new TimeOnly(13, 0)).Value;
        var validity = ValidityPeriod.Create(calendar.Today, null).Value;
        var schedule = Schedule.Create(doctorId, dayOfWeek, hours, 30, validity, notes: null).Value;
        schedule.GenerateSlots(calendar.Now, calendar.SlotHorizonEnd, calendar.TimeZone);
        db.Schedules.Add(schedule);
    }

    private async Task<UserId> CreateAccountAsync(string email, string password, string role)
    {
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, CreatedAt = calendar.Now };
        DatabaseInitializer.EnsureSucceeded(await userManager.CreateAsync(user, password));
        DatabaseInitializer.EnsureSucceeded(await userManager.AddToRoleAsync(user, role));
        return new UserId(user.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Demo data seeded: {DoctorCount} doctors, {PatientCount} patients")]
    private static partial void LogSeeded(ILogger logger, int doctorCount, int patientCount);
}
