using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Medical.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Medical.GrpcService.IntegrationTests.Security;

/// <summary>
/// With a server certificate configured (as in Docker), the Data Protection keys stored in the database are encrypted
/// with it. Runs on a catalog of its own: the hosts create keys, which must not mix with the suite's key ring.
/// </summary>
public sealed class DataProtectionKeyEncryptionTests(MedicalApiFactory factory) : IDisposable
{
    private const string DatabaseName = "MedicalDataProtectionTests";
    private const string CertificatePassword = "throwaway-test-password";

    private readonly string certificatePath = Path.Combine(Path.GetTempPath(), $"medical-dp-{Guid.NewGuid():N}.pfx");

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StoredKeys_CertificateConfigured_AreEncryptedAndReadableByAnotherHost()
    {
        WriteSelfSignedCertificate();
        string protectedPayload;
        await using (var first = CreateHost())
        {
            protectedPayload = first.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("tests").Protect("payload");
        }

        await using var second = CreateHost();
        var unprotected = second.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("tests").Unprotect(protectedPayload);

        Assert.Equal("payload", unprotected);
        await using var scope = second.Services.CreateAsyncScope();
        var keys = await scope.ServiceProvider.GetRequiredService<MedicalDbContext>().DataProtectionKeys
            .Select(key => key.Xml)
            .ToListAsync(CancellationToken);
        Assert.NotEmpty(keys);
        Assert.All(keys, xml =>
        {
            Assert.Contains("encryptedSecret", xml, StringComparison.Ordinal);
            Assert.DoesNotContain("<masterKey", xml, StringComparison.Ordinal);
        });
    }

    public void Dispose() => File.Delete(certificatePath);

    private WebApplicationFactory<Program> CreateHost() =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", factory.ConnectionStringFor(DatabaseName));
            builder.UseSetting("Database:MigrateOnStartup", "true");
            builder.UseSetting("Database:SeedDemoData", "false");
            builder.UseSetting("Kestrel:Certificates:Default:Path", certificatePath);
            builder.UseSetting("Kestrel:Certificates:Default:Password", CertificatePassword);
        });

    private void WriteSelfSignedCertificate()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=medical-dp-tests", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        using var certificate = request.CreateSelfSigned(now.AddMinutes(-5), now.AddDays(1));
        File.WriteAllBytes(certificatePath, certificate.Export(X509ContentType.Pkcs12, CertificatePassword));
    }
}
