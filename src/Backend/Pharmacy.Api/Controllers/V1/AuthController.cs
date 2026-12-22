using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pharmacy.Api.Authentication;
using Pharmacy.Api.Configuration;
using Pharmacy.Api.Contracts;
using Pharmacy.Application.Abstractions;
using Pharmacy.Contracts.Auth;
using Pharmacy.Domain.Entities;
using Pharmacy.Server.Infrastructure.Authentication;
using Pharmacy.Server.Infrastructure.Persistence;

namespace Pharmacy.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public sealed class AuthController : ControllerBase
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly PharmacyServerDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IDateTimeProvider _clock;
    private readonly IJwtTokenService _jwt;
    private readonly JwtOptions _jwtOptions;

    public AuthController(
        PharmacyServerDbContext db,
        IPasswordHasher passwordHasher,
        IDateTimeProvider clock,
        IJwtTokenService jwt,
        IOptions<JwtOptions> jwtOptions)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _clock = clock;
        _jwt = jwt;
        _jwtOptions = jwtOptions.Value;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<TokenResponse>>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        var normalized = request.Username.Trim().ToLowerInvariant();
        var now = _clock.UtcNow;

        var user = await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalized, ct);

        if (user is null || !user.IsActive)
        {
            return Unauthorized(ApiResponse<TokenResponse>.Fail("Invalid username or password.", traceId: HttpContext.TraceIdentifier));
        }

        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > now)
        {
            return StatusCode(StatusCodes.Status423Locked,
                ApiResponse<TokenResponse>.Fail("Account is temporarily locked due to failed login attempts.", traceId: HttpContext.TraceIdentifier));
        }

        if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts += 1;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEndUtc = now.Add(LockoutDuration);
            }

            await _db.SaveChangesAsync(ct);
            return Unauthorized(ApiResponse<TokenResponse>.Fail("Invalid username or password.", traceId: HttpContext.TraceIdentifier));
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        user.LastLoginAtUtc = now;

        var session = BuildSessionDto(user);
        var (accessToken, expiresAtUtc) = _jwt.CreateAccessToken(session);
        var rawRefresh = _jwt.GenerateRefreshToken();

        _db.ServerRefreshTokens.Add(new ServerRefreshToken
        {
            UserId = user.Id,
            TokenHash = _jwt.HashRefreshToken(rawRefresh),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(_jwtOptions.RefreshTokenDays <= 0 ? 14 : _jwtOptions.RefreshTokenDays),
            CreatedByIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty
        });

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Username = user.Username,
            Action = "ApiLoginSucceeded",
            EntityName = "User",
            EntityId = user.Id.ToString(),
            OccurredAtUtc = now
        });

        await _db.SaveChangesAsync(ct);

        return Ok(ApiResponse<TokenResponse>.Ok(new TokenResponse
        {
            AccessToken = accessToken,
            RefreshToken = rawRefresh,
            ExpiresAtUtc = expiresAtUtc,
            User = session
        }, traceId: HttpContext.TraceIdentifier));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<TokenResponse>>> Refresh(
        [FromBody] RefreshRequest request,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var hash = _jwt.HashRefreshToken(request.RefreshToken);
        var existing = await _db.ServerRefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (existing is null || existing.RevokedAtUtc is not null || existing.ExpiresAtUtc <= now)
        {
            return Unauthorized(ApiResponse<TokenResponse>.Fail("Refresh token is invalid or expired.", traceId: HttpContext.TraceIdentifier));
        }

        var user = await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == existing.UserId && u.IsActive, ct);

        if (user is null)
        {
            return Unauthorized(ApiResponse<TokenResponse>.Fail("User account is inactive.", traceId: HttpContext.TraceIdentifier));
        }

        var newRawRefresh = _jwt.GenerateRefreshToken();
        var newHash = _jwt.HashRefreshToken(newRawRefresh);

        existing.RevokedAtUtc = now;
        existing.ReplacedByTokenHash = newHash;
        existing.RevocationReason = "Rotated";

        _db.ServerRefreshTokens.Add(new ServerRefreshToken
        {
            UserId = user.Id,
            TokenHash = newHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(_jwtOptions.RefreshTokenDays <= 0 ? 14 : _jwtOptions.RefreshTokenDays),
            CreatedByIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty
        });

        var session = BuildSessionDto(user);
        var (accessToken, expiresAtUtc) = _jwt.CreateAccessToken(session);
        await _db.SaveChangesAsync(ct);

        return Ok(ApiResponse<TokenResponse>.Ok(new TokenResponse
        {
            AccessToken = accessToken,
            RefreshToken = newRawRefresh,
            ExpiresAtUtc = expiresAtUtc,
            User = session
        }, traceId: HttpContext.TraceIdentifier));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> Logout([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var hash = _jwt.HashRefreshToken(request.RefreshToken);
        var existing = await _db.ServerRefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (existing is not null && existing.RevokedAtUtc is null)
        {
            existing.RevokedAtUtc = _clock.UtcNow;
            existing.RevocationReason = "UserLogout";
            await _db.SaveChangesAsync(ct);
        }

        return Ok(ApiResponse<object>.Ok(new { LoggedOut = true }, traceId: HttpContext.TraceIdentifier));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserSessionDto>>> Me(CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(sub, out var userId))
        {
            return Unauthorized();
        }

        var user = await _db.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, ct);

        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(ApiResponse<UserSessionDto>.Ok(BuildSessionDto(user), traceId: HttpContext.TraceIdentifier));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> ChangePassword(
        [FromBody] ChangePasswordApiRequest request,
        CancellationToken ct)
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(sub, out var userId))
        {
            return Unauthorized();
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, ct);
        if (user is null || !_passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            return BadRequest(ApiResponse<object>.Fail("Current password is incorrect.", traceId: HttpContext.TraceIdentifier));
        }

        var now = _clock.UtcNow;
        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        user.MustChangePassword = false;

        // Revoke all active refresh tokens for security
        var activeTokens = await _db.ServerRefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAtUtc == null)
            .ToListAsync(ct);

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
            token.RevocationReason = "PasswordChanged";
        }

        await _db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object>.Ok(new { Changed = true }, "Password updated.", HttpContext.TraceIdentifier));
    }

    private static UserSessionDto BuildSessionDto(User user)
    {
        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().OrderBy(x => x).ToList();
        var permissions = user.UserRoles
            .SelectMany(ur => ur.Role.RolePermissions)
            .Select(rp => rp.Permission.Key)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToList();

        return new UserSessionDto
        {
            UserId = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
            MustChangePassword = user.MustChangePassword,
            DefaultBranchId = user.DefaultBranchId,
            Roles = roles,
            Permissions = permissions
        };
    }

    public sealed class LoginRequest
    {
        [Required] public string Username { get; set; } = string.Empty;
        [Required] public string Password { get; set; } = string.Empty;
    }

    public sealed class RefreshRequest
    {
        [Required] public string RefreshToken { get; set; } = string.Empty;
    }

    public sealed class ChangePasswordApiRequest
    {
        [Required] public string CurrentPassword { get; set; } = string.Empty;
        [Required, MinLength(8)] public string NewPassword { get; set; } = string.Empty;
    }

    public sealed class TokenResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAtUtc { get; set; }
        public UserSessionDto User { get; set; } = new();
    }
}
