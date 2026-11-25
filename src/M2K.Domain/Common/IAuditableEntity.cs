namespace M2K.Domain.Common;

/// <summary>
/// Marks an entity that should have audit fields automatically populated on
/// create/update by the persistence layer (see the auditing interceptor).
/// </summary>
public interface IAuditableEntity
{
    DateTimeOffset CreatedAtUtc { get; set; }
    string? CreatedBy { get; set; }
    DateTimeOffset? UpdatedAtUtc { get; set; }
    string? UpdatedBy { get; set; }
}
