using M2K.Domain.Common;

namespace M2K.Domain.Entities;

/// <summary>One WhatsApp conversation for a tenant. The AI mute and human handoff live here, never on the customer record.</summary>
public class AttendanceSession : TenantAuditableEntity
{
    public const int MinReasonCode = 1;
    public const int MaxReasonCode = 6;
    public static readonly TimeSpan HandoffFuse = TimeSpan.FromMinutes(10);

    public string PhoneKey { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public bool IsAiMuted { get; private set; }
    public DateTime? MutedAt { get; private set; }
    public bool NeedsHumanAttention { get; private set; }
    public int? HumanAttentionReasonCode { get; private set; }
    public DateTime? HumanAttentionRequestedAt { get; private set; }

    private AttendanceSession() { }

    public AttendanceSession(string phoneKey, string phone) : base(Guid.NewGuid())
    {
        PhoneKey = phoneKey;
        Phone = phone;
    }

    /// <returns>False when a handoff is already open inside the fuse window. Nothing is changed then.</returns>
    public bool TryRequestHuman(int reasonCode, DateTime utcNow)
    {
        if (reasonCode is < MinReasonCode or > MaxReasonCode)
            throw new ArgumentOutOfRangeException(nameof(reasonCode));
        if (NeedsHumanAttention && HumanAttentionRequestedAt is { } opened && utcNow - opened < HandoffFuse)
            return false;

        NeedsHumanAttention = true;
        HumanAttentionReasonCode = reasonCode;
        HumanAttentionRequestedAt = utcNow;
        IsAiMuted = true;
        MutedAt = utcNow;
        return true;
    }

    public void SetAiMuted(bool muted, DateTime utcNow)
    {
        IsAiMuted = muted;
        MutedAt = muted ? utcNow : null;
    }
}
