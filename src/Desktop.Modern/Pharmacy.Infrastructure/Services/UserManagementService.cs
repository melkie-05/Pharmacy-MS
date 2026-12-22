using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Auth;
using Pharmacy.Domain.Entities;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class UserManagementService : IUserManagementService
{
    private readonly PharmacyDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditService _auditService;

    public UserManagementService(
        PharmacyDbContext dbContext,
        IPasswordHasher passwordHasher,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _auditService = auditService;
    }

    public async Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u =>
                u.Username.ToLower().Contains(term) ||
                u.FullName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term));
        }

        var users = await query
            .OrderBy(u => u.FullName)
            .ToListAsync(cancellationToken);

        return users.Select(u => new UserSummaryDto
        {
            Id = u.Id,
            Username = u.Username,
            FullName = u.FullName,
            Email = u.Email,
            Phone = u.Phone,
            IsActive = u.IsActive,
            MustChangePassword = u.MustChangePassword,
            FailedLoginAttempts = u.FailedLoginAttempts,
            LockoutEndUtc = u.LockoutEndUtc,
            LastLoginAtUtc = u.LastLoginAtUtc,
            RoleIds = u.UserRoles.Select(ur => ur.RoleId).ToList(),
            RolesDisplay = string.Join(", ", u.UserRoles.Select(ur => ur.Role.Name))
        }).ToList();
    }

    public async Task<(bool Succeeded, string Error, Guid? UserId)> SaveUserAsync(
        SaveUserRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.FullName))
        {
            return (false, "Username and Full Name are required.", null);
        }

        if (request.RoleIds.Count == 0)
        {
            return (false, "At least one role must be assigned.", null);
        }

        var normalizedUsername = request.Username.Trim().ToLowerInvariant();

        if (!request.Id.HasValue)
        {
            if (string.IsNullOrWhiteSpace(request.InitialPassword) || request.InitialPassword.Length < 8)
            {
                return (false, "Initial password must be at least 8 characters.", null);
            }

            var exists = await _dbContext.Users.AnyAsync(u => u.Username.ToLower() == normalizedUsername, cancellationToken);
            if (exists)
            {
                return (false, $"Username '{request.Username}' already exists.", null);
            }

            var user = new User
            {
                Username = request.Username.Trim(),
                FullName = request.FullName.Trim(),
                Email = request.Email.Trim(),
                Phone = request.Phone.Trim(),
                PasswordHash = _passwordHasher.HashPassword(request.InitialPassword),
                IsActive = request.IsActive,
                MustChangePassword = request.MustChangePassword
            };

            foreach (var roleId in request.RoleIds.Distinct())
            {
                user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId });
            }

            await _dbContext.Users.AddAsync(user, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);

            await _auditService.LogAsync(
                "UserCreated",
                "User",
                user.Id.ToString(),
                afterValuesJson: JsonSerializer.Serialize(new { user.Username, user.FullName, user.IsActive, request.RoleIds }),
                cancellationToken: cancellationToken);

            return (true, string.Empty, user.Id);
        }
        else
        {
            var user = await _dbContext.Users
                .Include(u => u.UserRoles)
                .FirstOrDefaultAsync(u => u.Id == request.Id.Value, cancellationToken);

            if (user is null)
            {
                return (false, "User not found.", null);
            }

            var duplicate = await _dbContext.Users
                .AnyAsync(u => u.Id != user.Id && u.Username.ToLower() == normalizedUsername, cancellationToken);
            if (duplicate)
            {
                return (false, $"Username '{request.Username}' is already taken.", null);
            }

            var before = JsonSerializer.Serialize(new
            {
                user.Username,
                user.FullName,
                user.Email,
                user.IsActive,
                RoleIds = user.UserRoles.Select(ur => ur.RoleId).ToList()
            });

            user.Username = request.Username.Trim();
            user.FullName = request.FullName.Trim();
            user.Email = request.Email.Trim();
            user.Phone = request.Phone.Trim();
            user.IsActive = request.IsActive;
            user.MustChangePassword = request.MustChangePassword;

            _dbContext.UserRoles.RemoveRange(user.UserRoles);
            foreach (var roleId in request.RoleIds.Distinct())
            {
                await _dbContext.UserRoles.AddAsync(new UserRole { UserId = user.Id, RoleId = roleId }, cancellationToken);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            var after = JsonSerializer.Serialize(new
            {
                user.Username,
                user.FullName,
                user.Email,
                user.IsActive,
                request.RoleIds
            });

            await _auditService.LogAsync("UserUpdated", "User", user.Id.ToString(), before, after, cancellationToken: cancellationToken);
            return (true, string.Empty, user.Id);
        }
    }

    public async Task<(bool Succeeded, string Error)> SetUserActiveAsync(
        Guid userId,
        bool isActive,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return (false, "User not found.");
        }

        if (string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase) && !isActive)
        {
            return (false, "The primary 'admin' account cannot be deactivated.");
        }

        var before = user.IsActive.ToString();
        user.IsActive = isActive;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            isActive ? "UserActivated" : "UserDeactivated",
            "User",
            user.Id.ToString(),
            beforeValuesJson: before,
            afterValuesJson: isActive.ToString(),
            reason: reason,
            cancellationToken: cancellationToken);

        return (true, string.Empty);
    }

    public async Task<(bool Succeeded, string Error)> UnlockUserAsync(
        Guid userId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return (false, "User not found.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("UserUnlocked", "User", user.Id.ToString(), reason: reason, cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _dbContext.Roles
            .AsNoTracking()
            .Include(r => r.RolePermissions)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        return roles.Select(r => new RoleDto
        {
            Id = r.Id,
            Code = r.Code,
            Name = r.Name,
            Description = r.Description,
            IsSystemRole = r.IsSystemRole,
            IsActive = r.IsActive,
            PermissionIds = r.RolePermissions.Select(rp => rp.PermissionId).ToList()
        }).ToList();
    }

    public async Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Permissions
            .AsNoTracking()
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Key)
            .Select(p => new PermissionDto
            {
                Id = p.Id,
                Key = p.Key,
                Name = p.Name,
                Module = p.Module,
                Description = p.Description
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<(bool Succeeded, string Error)> UpdateRolePermissionsAsync(
        Guid roleId,
        IReadOnlyList<Guid> permissionIds,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var role = await _dbContext.Roles
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken);

        if (role is null)
        {
            return (false, "Role not found.");
        }

        var before = JsonSerializer.Serialize(role.RolePermissions.Select(rp => rp.PermissionId).ToList());
        _dbContext.RolePermissions.RemoveRange(role.RolePermissions);

        foreach (var permissionId in permissionIds.Distinct())
        {
            await _dbContext.RolePermissions.AddAsync(new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permissionId
            }, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var after = JsonSerializer.Serialize(permissionIds.Distinct().ToList());
        await _auditService.LogAsync("RolePermissionsUpdated", "Role", role.Id.ToString(), before, after, reason, cancellationToken: cancellationToken);

        return (true, string.Empty);
    }
}
