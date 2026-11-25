using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Enums;

namespace M2K.Domain.Entities;

public class CrmOutboxMessage : TenantAuditableEntity
{
    public string EventType { get; private set; }
    public string Payload { get; private set; }
    public OutboxMessageStatus Status { get; private set; }
    public int RetryCount { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public string? LastError { get; private set; }

    #pragma warning disable CS8618
    private CrmOutboxMessage() { }
    #pragma warning restore CS8618

    public CrmOutboxMessage(
        string eventType,
        string payload) : base(Guid.NewGuid())
    {
        EventType = Guard.AgainstNullOrWhiteSpace(eventType, nameof(eventType)).Trim();
        Payload = Guard.AgainstNullOrWhiteSpace(payload, nameof(payload)).Trim();
        Status = OutboxMessageStatus.Pending;
        RetryCount = 0;
    }

    public void MarkProcessed()
    {
        Status = OutboxMessageStatus.Processed;
        ProcessedAtUtc = DateTimeOffset.UtcNow;
        LastError = null;
    }

    public void RecordFailure(string error)
    {
        RetryCount++;
        LastError = Guard.AgainstNullOrWhiteSpace(error, nameof(error)).Trim();
        if (RetryCount >= 5)
        {
            Status = OutboxMessageStatus.Failed;
        }
    }
}
