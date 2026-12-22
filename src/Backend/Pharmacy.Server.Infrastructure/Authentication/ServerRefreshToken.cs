namespace Pharmacy.Server.Infrastructure.Authentication;

/// <summary>
/// Server-only hashed refresh token record supporting rotation and revocation.
/// Plaintext refresh tokens are never persisted.
/// </summary>
public sealed class ServerRefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string CreatedByIp { get; set; } = string.Empty;
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByTokenHash { get; set; }
    public string? RevocationReason { get; set; }

    public bool IsActive => RevokedAtUtc is null && DateTime.UtcNow < ExpiresAtUtc;
}
