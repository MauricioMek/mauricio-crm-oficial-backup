using Foundation.Core.Utilities;
using M2K.Domain.Common;

namespace M2K.Domain.Entities;

public class WebhookEventLog : TenantAuditableEntity
{
    public Guid IntegrationConnectionId { get; private set; }
    public string EventType { get; private set; }
    public string Payload { get; private set; }
    public bool Processed { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public string? ErrorMessage { get; private set; }

    #pragma warning disable CS8618
    private WebhookEventLog() { }
    #pragma warning restore CS8618

    public WebhookEventLog(
        Guid integrationConnectionId,
        string eventType,
        string payload) : base(Guid.NewGuid())
    {
        if (integrationConnectionId == Guid.Empty)
        {
            throw new ArgumentException("IntegrationConnectionId cannot be empty.", nameof(integrationConnectionId));
        }
        IntegrationConnectionId = integrationConnectionId;
        EventType = Guard.AgainstNullOrWhiteSpace(eventType, nameof(eventType)).Trim();
        Payload = Guard.AgainstNullOrWhiteSpace(payload, nameof(payload)).Trim();
        Processed = false;
    }

    public void MarkProcessed()
    {
        Processed = true;
        ProcessedAtUtc = DateTimeOffset.UtcNow;
        ErrorMessage = null;
    }

    public void MarkFailed(string error)
    {
        Processed = false;
        ProcessedAtUtc = DateTimeOffset.UtcNow;
        ErrorMessage = Guard.AgainstNullOrWhiteSpace(error, nameof(error)).Trim();
    }
}
