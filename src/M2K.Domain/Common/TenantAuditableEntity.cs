namespace M2K.Domain.Common;

/// <summary>
/// Base class for auditable entities that strictly belong to a specific Tenant.
/// Provides Id, DomainEvents, TenantId, and audit timestamps/users.
/// </summary>
public abstract class TenantAuditableEntity : AuditableEntity, ITenantEntity
{
    protected TenantAuditableEntity(Guid id) : base(id)
    {
    }

    protected TenantAuditableEntity() : base()
    {
    }

    public Guid TenantId { get; set; }
}
