using Foundation.Access.Accounts;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

/// <summary>
/// Represents an authenticated user identity in the system.
/// A user exists independently of tenants and can hold memberships across multiple companies.
/// </summary>
public class Account : AuditableEntity
{
    public Account(Guid id) : base(id) { }
    public Account() : base() { }

    public required string Email { get; set; }
    public required string DisplayName { get; set; }
    public AccountStatus Status { get; set; } = AccountStatus.Active;
    public PlatformAccessRole PlatformRole { get; set; } = PlatformAccessRole.None;

    // Secure credentials (PBKDF2)
    public required string PasswordHash { get; set; }
    public required string PasswordSalt { get; set; }
    public int PasswordIterations { get; set; } = 100_000;

    public DateTime? ActivatedAtUtc { get; set; }
    public DateTime? SuspendedAtUtc { get; set; }
    public string? SecurityStamp { get; set; }

    public bool IsActive => Status == AccountStatus.Active;
    public bool IsPlatformAdmin => PlatformRole == PlatformAccessRole.PlatformAdmin;

    // Navigation properties
    public ICollection<TenantMembership> Memberships { get; set; } = new List<TenantMembership>();
    public ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();
}
