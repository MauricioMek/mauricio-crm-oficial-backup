using Foundation.Domain.Primitives;

namespace M2K.Domain.Common;

/// <summary>
/// Base class for child entities (non-aggregate roots) that need to be tenant-aware.
/// Does not include domain events mechanism.
/// </summary>
public abstract class TenantChildEntity : Entity<Guid>, ITenantEntity
{
    protected TenantChildEntity(Guid id) : base(id)
    {
    }

    protected TenantChildEntity() : base(Guid.NewGuid())
    {
    }

    public Guid TenantId { get; set; }
}
