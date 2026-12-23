using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pharmacy.Application.Abstractions;
using Pharmacy.Application.Security;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Server.Infrastructure.Persistence;

public sealed class ServerDatabaseSeeder
{
    private readonly PharmacyServerDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<ServerDatabaseSeeder> _logger;

    public ServerDatabaseSeeder(
        PharmacyServerDbContext db,
        IPasswordHasher passwordHasher,
        ILogger<ServerDatabaseSeeder> logger)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task SeedAsync(string? initialAdminPassword, bool isDevelopment, CancellationToken ct = default)
    {
        // Seed Organization & Default Branch if empty
        Branch? defaultBranch = await _db.Branches.FirstOrDefaultAsync(ct);
        if (defaultBranch is null)
        {
            var org = new Organization
            {
                LegalName = "Merkez Pharmacy PLC",
                TradeName = "Merkez Pharmacy",
                DefaultCurrency = "ETB"
            };
            await _db.Organizations.AddAsync(org, ct);

            defaultBranch = new Branch
            {
                OrganizationId = org.Id,
                Code = "MAIN",
                Name = "Main Pharmacy Branch",
                IsActive = true
            };
            await _db.Branches.AddAsync(defaultBranch, ct);
            await _db.SaveChangesAsync(ct);
        }

        // Seed Permissions
        var allKeys = typeof(PermissionKeys)
            .GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.FlattenHierarchy)
            .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .Distinct()
            .ToList();

        var existingKeys = await _db.Permissions.Select(p => p.Key).ToListAsync(ct);
        var missingKeys = allKeys.Except(existingKeys, StringComparer.OrdinalIgnoreCase).ToList();
        if (missingKeys.Count > 0)
        {
            foreach (var key in missingKeys)
            {
                await _db.Permissions.AddAsync(new Permission
                {
                    Key = key,
                    Name = key,
                    Module = key.Split('.')[0]
                }, ct);
            }
            await _db.SaveChangesAsync(ct);
        }

        // Seed SYS_ADMIN Role
        var sysAdminRole = await _db.Roles
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.Code == "SYS_ADMIN", ct);

        if (sysAdminRole is null)
        {
            var permissions = await _db.Permissions.ToListAsync(ct);
            sysAdminRole = new Role
            {
                Code = "SYS_ADMIN",
                Name = "System Administrator",
                Description = "Full system administration access",
                IsSystemRole = true,
                IsActive = true
            };
            foreach (var perm in permissions)
            {
                sysAdminRole.RolePermissions.Add(new RolePermission { RoleId = sysAdminRole.Id, PermissionId = perm.Id });
            }
            await _db.Roles.AddAsync(sysAdminRole, ct);
            await _db.SaveChangesAsync(ct);
        }

        // Seed initial admin user ONLY if no users exist AND password is provided (or Development default)
        if (!await _db.Users.AnyAsync(ct))
        {
            var password = !string.IsNullOrWhiteSpace(initialAdminPassword)
                ? initialAdminPassword
                : (isDevelopment ? "Admin@1234" : null);

            if (string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("No users exist and Seed:AdminPassword is not set. Skipping automatic admin creation in non-development environment.");
                return;
            }

            var admin = new User
            {
                Username = "admin",
                FullName = "System Administrator",
                Email = "admin@pharmacy.local",
                PasswordHash = _passwordHasher.HashPassword(password),
                DefaultBranchId = defaultBranch.Id,
                IsActive = true,
                MustChangePassword = !isDevelopment
            };
            admin.UserRoles.Add(new UserRole { UserId = admin.Id, RoleId = sysAdminRole.Id });

            await _db.Users.AddAsync(admin, ct);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Seeded initial administrator account ('admin') in PostgreSQL.");
        }
    }
}
