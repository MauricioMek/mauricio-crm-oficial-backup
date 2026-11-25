using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Enums;

namespace M2K.Domain.Entities;

public class CommunicationMessage : TenantAuditableEntity
{
    public CommunicationChannel Channel { get; private set; }
    public MessageDirection Direction { get; private set; }
    public MessageDeliveryStatus Status { get; private set; }
    public string Sender { get; private set; }
    public string Recipient { get; private set; }
    public string? Subject { get; private set; }
    public string Body { get; private set; }
    public Guid? ContactId { get; private set; }
    public Guid? LeadId { get; private set; }
    public Guid? OpportunityId { get; private set; }
    public DateTimeOffset? SentAtUtc { get; private set; }
    public DateTimeOffset? DeliveredAtUtc { get; private set; }
    public DateTimeOffset? ReadAtUtc { get; private set; }

    #pragma warning disable CS8618
    private CommunicationMessage() { }
    #pragma warning restore CS8618

    public CommunicationMessage(
        CommunicationChannel channel,
        MessageDirection direction,
        string sender,
        string recipient,
        string body,
        string? subject = null,
        Guid? contactId = null,
        Guid? leadId = null,
        Guid? opportunityId = null) : base(Guid.NewGuid())
    {
        Channel = channel;
        Direction = direction;
        Sender = Guard.AgainstNullOrWhiteSpace(sender, nameof(sender)).Trim();
        Recipient = Guard.AgainstNullOrWhiteSpace(recipient, nameof(recipient)).Trim();
        Body = Guard.AgainstNullOrWhiteSpace(body, nameof(body)).Trim();
        Subject = subject?.Trim();
        ContactId = contactId;
        LeadId = leadId;
        OpportunityId = opportunityId;
        Status = direction == MessageDirection.Inbound ? MessageDeliveryStatus.Delivered : MessageDeliveryStatus.Pending;
        if (direction == MessageDirection.Inbound)
        {
            DeliveredAtUtc = DateTimeOffset.UtcNow;
        }
    }

    public void MarkSent()
    {
        Status = MessageDeliveryStatus.Sent;
        SentAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkDelivered()
    {
        Status = MessageDeliveryStatus.Delivered;
        DeliveredAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkRead()
    {
        Status = MessageDeliveryStatus.Read;
        ReadAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkFailed()
    {
        Status = MessageDeliveryStatus.Failed;
    }

    /// <summary>Dev-only Meta simulation: stored so the conversation history is complete, never as a real send.</summary>
    public void MarkSimulated()
    {
        Status = MessageDeliveryStatus.Simulated;
        Subject = string.IsNullOrWhiteSpace(Subject) ? "[SIMULAÇÃO]" : Subject;
    }
}
