namespace M2K.Domain.Common;

/// <summary>
/// Convenience base class for entities that carry audit metadata.
/// Inherits identity and domain event capabilities from BaseEntity.
/// </summary>
public abstract class AuditableEntity : BaseEntity, IAuditableEntity
{
    protected AuditableEntity(Guid id) : base(id)
    {
    }

    protected AuditableEntity() : base()
    {
    }

    public DateTimeOffset CreatedAtUtc { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }
}
