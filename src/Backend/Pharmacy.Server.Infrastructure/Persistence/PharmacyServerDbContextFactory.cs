using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Pharmacy.Server.Infrastructure.Persistence;

public sealed class PharmacyServerDbContextFactory : IDesignTimeDbContextFactory<PharmacyServerDbContext>
{
    public PharmacyServerDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("PHARMACY_POSTGRES_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=pharmacy_central_dev;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<PharmacyServerDbContext>();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsAssembly(typeof(PharmacyServerDbContext).Assembly.FullName));

        return new PharmacyServerDbContext(optionsBuilder.Options);
    }
}
