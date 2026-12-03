namespace Medical.GrpcService.IntegrationTests.Infrastructure;

/// <summary>Demo accounts created by SeedDataInitializer on startup.</summary>
internal static class SeedAccounts
{
    public static readonly Account Cardiologist = new("doctor1@example.com", "Doctor123!");

    public static readonly Account Patient = new("patient1@example.com", "Patient123!");
}
