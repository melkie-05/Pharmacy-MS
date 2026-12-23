using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Services;
using Pharmacy.Server.Infrastructure.Persistence;
using Pharmacy.Server.Infrastructure.Services;

namespace Pharmacy.Server.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPharmacyServerInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CentralPostgres")
            ?? throw new InvalidOperationException(
                "Connection string 'CentralPostgres' is not configured. Set it via environment variables or user secrets.");

        services.AddSingleton<IDateTimeProvider, ServerUtcDateTimeProvider>();
        services.AddSingleton<IEthiopianCalendarService, EthiopianCalendarService>();
        services.AddSingleton<IPasswordHasher, ServerPbkdf2PasswordHasher>();

        services.AddDbContext<PharmacyServerDbContext>(options =>
        {
            options.UseNpgsql(
                connectionString,
                npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(PharmacyServerDbContext).Assembly.FullName);
                    npgsql.EnableRetryOnFailure(maxRetryCount: 3);
                });
        });

        services.AddScoped<ServerDatabaseSeeder>();

        return services;
    }
}
