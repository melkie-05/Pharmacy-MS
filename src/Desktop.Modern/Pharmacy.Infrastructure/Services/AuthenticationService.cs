using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Auth;
using Pharmacy.Infrastructure.Persistence;

namespace Pharmacy.Infrastructure.Services;

public sealed class AuthenticationService : IAuthenticationService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly PharmacyDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditService _auditService;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(
        PharmacyDbContext dbContext,
        IPasswordHasher passwordHasher,
        IDateTimeProvider dateTimeProvider,
        IAuditService auditService,
        ILogger<AuthenticationService> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _dateTimeProvider = dateTimeProvider;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<AuthenticationResult> AuthenticateAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return new AuthenticationResult
            {
                Succeeded = false,
                ErrorMessage = "Username and password are required."
            };
        }

        var normalized = username.Trim().ToLowerInvariant();
        var now = _dateTimeProvider.UtcNow;

        var user = await _dbContext.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalized, cancellationToken);

        if (user is null)
        {
            await _auditService.LogAsync("LoginFailed", "User", normalized, reason: "Unknown username", cancellationToken: cancellationToken);
            return new AuthenticationResult
            {
                Succeeded = false,
                ErrorMessage = "Invalid username or password."
            };
        }

        if (!user.IsActive)
        {
            await _auditService.LogAsync("LoginFailed", "User", user.Id.ToString(), reason: "Inactive account", cancellationToken: cancellationToken);
            return new AuthenticationResult
            {
                Succeeded = false,
                ErrorMessage = "This account is deactivated. Contact your administrator."
            };
        }

        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > now)
        {
            var remaining = (int)Math.Ceiling((user.LockoutEndUtc.Value - now).TotalMinutes);
            return new AuthenticationResult
            {
                Succeeded = false,
                IsLockedOut = true,
                LockoutEndUtc = user.LockoutEndUtc,
                ErrorMessage = $"Account is temporarily locked. Try again in {remaining} minute(s)."
            };
        }

        if (!_passwordHasher.VerifyPassword(password, user.PasswordHash))
        {
            user.FailedLoginAttempts += 1;
            var locked = false;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEndUtc = now.Add(LockoutDuration);
                locked = true;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            await _auditService.LogAsync(
                locked ? "AccountLocked" : "LoginFailed",
                "User",
                user.Id.ToString(),
                reason: locked ? $"Locked after {user.FailedLoginAttempts} failed attempts" : "Invalid password",
                cancellationToken: cancellationToken);

            return new AuthenticationResult
            {
                Succeeded = false,
                IsLockedOut = locked,
                LockoutEndUtc = user.LockoutEndUtc,
                ErrorMessage = locked
                    ? "Account locked due to multiple failed login attempts. Try again in 15 minutes."
                    : "Invalid username or password."
            };
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        user.LastLoginAtUtc = now;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var activeRoles = user.UserRoles
            .Where(ur => ur.Role.IsActive)
            .Select(ur => ur.Role)
            .ToList();

        var roleNames = activeRoles
            .Select(r => r.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var permissions = activeRoles
            .SelectMany(r => r.RolePermissions)
            .Select(rp => rp.Permission.Key)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var session = new UserSessionDto
        {
            UserId = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
            MustChangePassword = user.MustChangePassword,
            DefaultBranchId = user.DefaultBranchId,
            Roles = roleNames,
            Permissions = permissions
        };

        await _auditService.LogAsync("LoginSucceeded", "User", user.Id.ToString(), reason: $"User '{user.Username}' signed in.", cancellationToken: cancellationToken);
        _logger.LogInformation("User {Username} authenticated successfully.", user.Username);

        return new AuthenticationResult
        {
            Succeeded = true,
            Session = session
        };
    }

    public async Task<(bool Succeeded, string Error)> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
        {
            return (false, "New password must be at least 8 characters long.");
        }

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
        {
            return (false, "User not found.");
        }

        if (!_passwordHasher.VerifyPassword(currentPassword, user.PasswordHash))
        {
            return (false, "Current password is incorrect.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(newPassword);
        user.MustChangePassword = false;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("PasswordChanged", "User", user.Id.ToString(), reason: "User changed own password", cancellationToken: cancellationToken);
        return (true, string.Empty);
    }

    public async Task<(bool Succeeded, string Error)> ResetPasswordAsync(
        Guid targetUserId,
        string newPassword,
        Guid actorUserId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 8)
        {
            return (false, "New password must be at least 8 characters long.");
        }

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == targetUserId, cancellationToken);
        if (user is null)
        {
            return (false, "User not found.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(newPassword);
        user.MustChangePassword = true;
        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            "PasswordReset",
            "User",
            user.Id.ToString(),
            reason: string.IsNullOrWhiteSpace(reason) ? "Administrator password reset" : reason,
            cancellationToken: cancellationToken);

        return (true, string.Empty);
    }
}
