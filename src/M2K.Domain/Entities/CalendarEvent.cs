using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Enums;
using M2K.Domain.Exceptions;

namespace M2K.Domain.Entities;

public class CalendarEvent : TenantAuditableEntity
{
    public string Title { get; private set; }
    public string? Description { get; private set; }
    public CalendarEventType Type { get; private set; }
    public DateTimeOffset StartAt { get; private set; }
    public DateTimeOffset EndAt { get; private set; }
    public Guid? OrganizerId { get; private set; }
    public bool IsCancelled { get; private set; }

    // Associated CRM Entities
    public Guid? LeadId { get; private set; }
    public Guid? ContactId { get; private set; }
    public Guid? OpportunityId { get; private set; }
    public Guid? OrganizationId { get; private set; }

    #pragma warning disable CS8618
    private CalendarEvent() { }
    #pragma warning restore CS8618

    public CalendarEvent(
        string title,
        string? description,
        CalendarEventType type,
        DateTimeOffset startAt,
        DateTimeOffset endAt,
        Guid? organizerId = null,
        Guid? leadId = null,
        Guid? contactId = null,
        Guid? opportunityId = null,
        Guid? organizationId = null) : base(Guid.NewGuid())
    {
        if (endAt <= startAt)
        {
            throw new DomainException("Calendar event end time must be strictly after the start time.");
        }

        Title = Guard.AgainstNullOrWhiteSpace(title, nameof(title));
        Description = description?.Trim();
        Type = type;
        StartAt = startAt;
        EndAt = endAt;
        OrganizerId = organizerId;
        IsCancelled = false;
        LeadId = leadId;
        ContactId = contactId;
        OpportunityId = opportunityId;
        OrganizationId = organizationId;
    }

    public void Update(string title, string? description, CalendarEventType type, DateTimeOffset startAt, DateTimeOffset endAt, Guid? organizerId)
    {
        if (endAt <= startAt)
        {
            throw new DomainException("Calendar event end time must be strictly after the start time.");
        }

        Title = Guard.AgainstNullOrWhiteSpace(title, nameof(title));
        Description = description?.Trim();
        Type = type;
        StartAt = startAt;
        EndAt = endAt;
        OrganizerId = organizerId;
    }

    public void Cancel()
    {
        IsCancelled = true;
    }
}
