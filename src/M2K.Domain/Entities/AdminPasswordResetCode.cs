using M2K.Domain.Common;

namespace M2K.Domain.Entities;

/// <summary>A short-lived, single-use challenge owned by a global platform account.</summary>
public sealed class AdminPasswordResetCode : AuditableEntity
{
    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public required string CodeHash { get; set; }
    public required string CodeSalt { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public bool IsUsed { get; private set; }
    public DateTimeOffset? UsedAtUtc { get; private set; }
    public int Attempts { get; private set; }

    public bool IsAvailable(DateTimeOffset now) => !IsUsed && Attempts < 3 && now < ExpiresAtUtc;

    public void RegisterFailedAttempt(DateTimeOffset now)
    {
        if (!IsAvailable(now)) return;
        Attempts++;
        if (Attempts >= 3) Invalidate(now);
    }

    public void Invalidate(DateTimeOffset now)
    {
        IsUsed = true;
        UsedAtUtc = now;
    }
}
