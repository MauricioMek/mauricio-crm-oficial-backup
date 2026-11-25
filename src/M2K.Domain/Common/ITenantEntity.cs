namespace M2K.Domain.Common;

/// <summary>
/// Marks an entity that belongs to a single tenant (company/empresa).
/// A global query filter scopes all reads/writes to the current tenant.
/// </summary>
public interface ITenantEntity
{
    Guid TenantId { get; set; }
}
