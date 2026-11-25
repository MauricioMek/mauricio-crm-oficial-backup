using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Enums;

namespace M2K.Domain.Entities;

public class Activity : TenantAuditableEntity
{
    public ActivityType Type { get; private set; }
    public string Title { get; private set; }
    public string? Description { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    
    // Links to any related entities
    public Guid? LeadId { get; private set; }
    public Guid? ContactId { get; private set; }
    public Guid? OpportunityId { get; private set; }
    public Guid? OrganizationId { get; private set; }

    #pragma warning disable CS8618
    private Activity() { } // EF Core
    #pragma warning restore CS8618

    public Activity(
        ActivityType type,
        string title,
        string? description,
        DateTimeOffset occurredAt,
        Guid? leadId = null,
        Guid? contactId = null,
        Guid? opportunityId = null,
        Guid? organizationId = null) : base(Guid.NewGuid())
    {
        Type = type;
        Title = Guard.AgainstNullOrWhiteSpace(title, nameof(title));
        Description = description?.Trim();
        OccurredAt = occurredAt;
        
        LeadId = leadId;
        ContactId = contactId;
        OpportunityId = opportunityId;
        OrganizationId = organizationId;
    }
}
