using M2K.Domain.Common;

namespace M2K.Domain.Entities;

/// <summary>
/// Tracks active authenticated sessions for revocation, device tracking and security auditing.
/// </summary>
public class UserSession : AuditableEntity
{
    public UserSession(Guid id) : base(id) { }
    public UserSession() : base() { }

    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;

    public Guid? ActiveTenantId { get; set; }
    public Tenant? ActiveTenant { get; set; }

    /// <summary>
    /// SHA-256 hash of the issued JWT token, preventing plaintext storage of tokens in the database.
    /// </summary>
    public required string TokenHash { get; set; }

    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsExpired => DateTime.UtcNow >= ExpiresAtUtc;
    public bool IsValid => !IsRevoked && !IsExpired;

    public void Revoke()
    {
        RevokedAtUtc = DateTime.UtcNow;
    }
}
