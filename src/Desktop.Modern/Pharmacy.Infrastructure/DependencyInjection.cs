using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Services;
using Pharmacy.Infrastructure.Persistence;
using Pharmacy.Infrastructure.Services;

namespace Pharmacy.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPharmacyInfrastructure(
        this IServiceCollection services,
        string? databasePath = null)
    {
        var connectionString = DatabasePathProvider.BuildSqliteConnectionString(databasePath);

        services.AddSingleton<IDateTimeProvider, UtcDateTimeProvider>();
        services.AddSingleton<IEthiopianCalendarService, EthiopianCalendarService>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IUserSession, UserSession>();

        services.AddDbContext<PharmacyDbContext>(options =>
        {
            options.UseSqlite(
                connectionString,
                sqlite => sqlite.MigrationsAssembly(typeof(PharmacyDbContext).Assembly.FullName));
        });

        services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();
        services.AddScoped<ISystemSettingService, SystemSettingService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IPurchasingService, PurchasingService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IPosService, PosService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IPrescriptionService, PrescriptionService>();
        services.AddScoped<ICashService, CashService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IBackupService, BackupService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ISyncService, SyncService>();

        return services;
    }
}
