using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Medical.Infrastructure.Persistence;

/// <summary>Lets <c>dotnet ef migrations</c> build the model without starting the host. It never connects to a database.</summary>
internal sealed class MedicalDbContextDesignTimeFactory : IDesignTimeDbContextFactory<MedicalDbContext>
{
    public MedicalDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<MedicalDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=Medical.DesignTime")
            .Options);
}
