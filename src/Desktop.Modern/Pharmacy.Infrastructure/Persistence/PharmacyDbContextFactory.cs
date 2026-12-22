using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Pharmacy.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by EF Core CLI tools (dotnet ef) for creating and applying migrations.
/// </summary>
public sealed class PharmacyDbContextFactory : IDesignTimeDbContextFactory<PharmacyDbContext>
{
    public PharmacyDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PharmacyDbContext>();
        var connectionString = DatabasePathProvider.BuildSqliteConnectionString();

        optionsBuilder.UseSqlite(
            connectionString,
            sqlite => sqlite.MigrationsAssembly(typeof(PharmacyDbContext).Assembly.FullName));

        return new PharmacyDbContext(optionsBuilder.Options);
    }
}
