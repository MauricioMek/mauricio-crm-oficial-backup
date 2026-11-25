using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Enums;

namespace M2K.Domain.Entities;

public class CrmTask : TenantAuditableEntity
{
    public string Title { get; private set; }
    public string? Description { get; private set; }
    public CrmTaskStatus Status { get; private set; }
    public TaskPriority Priority { get; private set; }
    public DateTimeOffset DueAt { get; private set; }
    public Guid? AssignedToId { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    // Associated CRM Entities
    public Guid? LeadId { get; private set; }
    public Guid? ContactId { get; private set; }
    public Guid? OpportunityId { get; private set; }
    public Guid? OrganizationId { get; private set; }

    #pragma warning disable CS8618
    private CrmTask() { }
    #pragma warning restore CS8618

    public CrmTask(
        string title,
        string? description,
        TaskPriority priority,
        DateTimeOffset dueAt,
        Guid? assignedToId = null,
        Guid? leadId = null,
        Guid? contactId = null,
        Guid? opportunityId = null,
        Guid? organizationId = null) : base(Guid.NewGuid())
    {
        Title = Guard.AgainstNullOrWhiteSpace(title, nameof(title));
        Description = description?.Trim();
        Status = CrmTaskStatus.Pending;
        Priority = priority;
        DueAt = dueAt;
        AssignedToId = assignedToId;
        LeadId = leadId;
        ContactId = contactId;
        OpportunityId = opportunityId;
        OrganizationId = organizationId;
    }

    public void Update(string title, string? description, TaskPriority priority, DateTimeOffset dueAt, Guid? assignedToId)
    {
        Title = Guard.AgainstNullOrWhiteSpace(title, nameof(title));
        Description = description?.Trim();
        Priority = priority;
        DueAt = dueAt;
        AssignedToId = assignedToId;
    }

    public void Complete(DateTimeOffset completedAt)
    {
        Status = CrmTaskStatus.Completed;
        CompletedAt = completedAt;
    }

    public void Reopen()
    {
        Status = CrmTaskStatus.Pending;
        CompletedAt = null;
    }

    public void Cancel()
    {
        Status = CrmTaskStatus.Cancelled;
    }

    public void AssignTo(Guid? assigneeId)
    {
        AssignedToId = assigneeId;
    }
}
